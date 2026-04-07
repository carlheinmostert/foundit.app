using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Api.Options;
using FoundIt.Shared.Models.DTOs.Payments;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoundIt.Api.Services;

public sealed class PayFastService(
    AppDbContext db,
    IOptions<PayFastOptions> options,
    IInvoiceService invoiceService,
    ILogger<PayFastService> logger) : IPayFastService
{
    private readonly PayFastOptions _config = options.Value;
    private const decimal VatRate = 0.15m;

    public async Task<PayFastCheckoutResult> InitiateCheckoutAsync(Guid accountId)
    {
        // Find all cart orders for this account
        var orders = await db.Orders
            .Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft && o.IsInCart)
            .Include(o => o.OrderItems)
            .ToListAsync();

        if (orders.Count == 0)
            throw new InvalidOperationException("No cart orders to checkout");

        // Calculate total
        var subtotal = orders.SelectMany(o => o.OrderItems).Sum(oi => oi.Quantity * oi.UnitPrice);
        var vat = Math.Round(subtotal * VatRate, 2);
        var total = subtotal + vat;

        if (total <= 0)
            throw new InvalidOperationException("Order total must be greater than zero");

        // Load account email
        var account = await db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found");

        // Transition orders to Pending
        foreach (var order in orders)
        {
            order.Status = OrderStatus.Pending;
            order.IsInCart = false;
            order.UpdatedAt = DateTime.UtcNow;
        }

        // Create payment record
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orders[0].Id, // Primary order reference
            Status = "INITIATED",
            AmountGross = total,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        // Build PayFast form fields
        var fields = new Dictionary<string, string>
        {
            ["merchant_id"] = _config.MerchantId,
            ["merchant_key"] = _config.MerchantKey,
            ["return_url"] = $"{_config.ReturnUrl}?payment_id={payment.Id}",
            ["cancel_url"] = $"{_config.CancelUrl}?payment_id={payment.Id}",
            ["notify_url"] = _config.NotifyUrl,
            ["m_payment_id"] = payment.Id.ToString(),
            ["amount"] = total.ToString("F2"),
            ["item_name"] = $"FoundIt Print Order",
            ["item_description"] = $"{orders.SelectMany(o => o.OrderItems).Sum(oi => oi.Quantity)} printed tags",
            ["email_address"] = account.Email ?? "",
        };

        // Generate signature
        fields["signature"] = GenerateSignature(fields);

        return new PayFastCheckoutResult
        {
            RedirectUrl = $"{_config.BaseUrl}/eng/process",
            FormFields = fields,
            PaymentId = payment.Id,
        };
    }

    public async Task<bool> ProcessItnAsync(IFormCollection formData, string remoteIp)
    {
        try
        {
            // Step 1: IP validation (skip in sandbox mode)
            if (!_config.SandboxMode && !IsValidPayFastIp(remoteIp))
            {
                logger.LogWarning("ITN from invalid IP: {Ip}", remoteIp);
                return false;
            }

            // Step 2: Parse fields
            var paymentId = formData["m_payment_id"].ToString();
            var pfPaymentId = formData["pf_payment_id"].ToString();
            var paymentStatus = formData["payment_status"].ToString();
            var amountGross = decimal.Parse(formData["amount_gross"].ToString());
            var amountFee = decimal.TryParse(formData["amount_fee"].ToString(), out var fee) ? fee : 0m;
            var amountNet = decimal.TryParse(formData["amount_net"].ToString(), out var net) ? net : 0m;

            if (!Guid.TryParse(paymentId, out var paymentGuid))
            {
                logger.LogWarning("ITN with invalid m_payment_id: {PaymentId}", paymentId);
                return false;
            }

            // Step 3: Signature validation
            var receivedSignature = formData["signature"].ToString();
            var paramString = BuildItnParamString(formData);
            var expectedSignature = GenerateMd5Hash(paramString + $"&passphrase={Uri.EscapeDataString(_config.Passphrase)}");

            if (!string.Equals(receivedSignature, expectedSignature, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("ITN signature mismatch for payment {PaymentId}", paymentId);
                return false;
            }

            // Step 4: Load payment and verify amount
            var payment = await db.Payments
                .Include(p => p.Order)
                .FirstOrDefaultAsync(p => p.Id == paymentGuid);

            if (payment is null)
            {
                logger.LogWarning("ITN for unknown payment {PaymentId}", paymentId);
                return false;
            }

            // Idempotency: already processed
            if (payment.Status == "COMPLETE")
            {
                logger.LogInformation("ITN duplicate for already-completed payment {PaymentId}", paymentId);
                return true;
            }

            // Step 5: Amount match (within R0.01)
            if (Math.Abs(amountGross - payment.AmountGross) > 0.01m)
            {
                logger.LogWarning("ITN amount mismatch for {PaymentId}: expected {Expected}, got {Got}",
                    paymentId, payment.AmountGross, amountGross);
                return false;
            }

            // Step 6: Update records
            payment.PayFastPaymentId = pfPaymentId;
            payment.Status = paymentStatus;
            payment.AmountGross = amountGross;
            payment.AmountFee = amountFee;
            payment.AmountNet = amountNet;
            payment.RawItnData = JsonSerializer.Serialize(formData.ToDictionary(k => k.Key, v => v.Value.ToString()));
            payment.UpdatedAt = DateTime.UtcNow;

            // Update all orders for this account that are Pending
            var pendingOrders = await db.Orders
                .Where(o => o.AccountId == payment.Order.AccountId && o.Status == OrderStatus.Pending)
                .ToListAsync();

            if (paymentStatus == "COMPLETE")
            {
                foreach (var order in pendingOrders)
                {
                    order.Status = OrderStatus.Paid;
                    order.UpdatedAt = DateTime.UtcNow;
                }

                await db.SaveChangesAsync();

                // Create invoice
                foreach (var order in pendingOrders)
                {
                    await invoiceService.CreateInvoiceAsync(order.Id);
                }

                logger.LogInformation("Payment {PaymentId} completed. {OrderCount} orders marked as Paid.",
                    paymentId, pendingOrders.Count);
            }
            else
            {
                foreach (var order in pendingOrders)
                {
                    order.Status = OrderStatus.Failed;
                    order.UpdatedAt = DateTime.UtcNow;
                }
                await db.SaveChangesAsync();

                logger.LogInformation("Payment {PaymentId} status: {Status}", paymentId, paymentStatus);
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ITN processing failed");
            return false;
        }
    }

    private string GenerateSignature(Dictionary<string, string> fields)
    {
        var paramString = string.Join("&",
            fields.Where(kv => !string.IsNullOrEmpty(kv.Value))
                  .Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value)}"));

        if (!string.IsNullOrEmpty(_config.Passphrase))
            paramString += $"&passphrase={Uri.EscapeDataString(_config.Passphrase)}";

        return GenerateMd5Hash(paramString);
    }

    private static string BuildItnParamString(IFormCollection form)
    {
        return string.Join("&",
            form.Where(kv => kv.Key != "signature" && !string.IsNullOrEmpty(kv.Value))
                .Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!)}"));
    }

    private static string GenerateMd5Hash(string input)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(hash);
    }

    private static bool IsValidPayFastIp(string ip)
    {
        // PayFast ITN source IP ranges
        var validRanges = new[]
        {
            "197.97.145.", // 197.97.145.144/28
            "41.74.179.",  // 41.74.179.192/27
        };
        return validRanges.Any(range => ip.StartsWith(range));
    }
}
