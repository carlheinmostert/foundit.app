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
        // Find the single cart order for this account
        var cartOrder = await db.Orders
            .Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync();

        Payment payment;

        if (cartOrder is null || cartOrder.OrderItems.Count == 0)
        {
            // Idempotent: if there's a recent INITIATED payment for this account, reuse it
            var existing = await db.Payments
                .Include(p => p.Order)
                .Where(p => p.Order.AccountId == accountId && p.Status == "INITIATED")
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync();

            if (existing is null)
                throw new InvalidOperationException("No cart order to checkout");

            payment = existing;
            logger.LogInformation("Reusing existing INITIATED payment {PaymentId}", payment.Id);
        }
        else
        {
            // Calculate total
            var subtotal = cartOrder.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);
            var vat = Math.Round(subtotal * VatRate, 2);
            var total = subtotal + vat;

            if (total <= 0)
                throw new InvalidOperationException("Order total must be greater than zero");

            // Create payment record
            payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = cartOrder.Id,
                Status = "INITIATED",
                AmountGross = total,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            db.Payments.Add(payment);

            // Transition order to Pending
            cartOrder.Status = OrderStatus.Pending;
            cartOrder.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        // Load account for email
        var account = await db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found");

        // Count items for description
        var itemCount = cartOrder?.OrderItems.Sum(oi => oi.Quantity)
            ?? (await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Pending)
                .Include(o => o.OrderItems).FirstOrDefaultAsync())?.OrderItems.Sum(oi => oi.Quantity) ?? 0;

        // Build PayFast form fields — order matters for signature!
        // PayFast docs: merchant > URLs > buyer > payment > transaction
        var fields = new Dictionary<string, string>
        {
            // 1. Merchant details
            ["merchant_id"] = _config.MerchantId,
            ["merchant_key"] = _config.MerchantKey,
            // 2. URLs
            ["return_url"] = $"{_config.ReturnUrl}?payment_id={payment.Id}",
            ["cancel_url"] = $"{_config.CancelUrl}?payment_id={payment.Id}",
            ["notify_url"] = _config.NotifyUrl,
            // 3. Buyer details
            ["email_address"] = account.Email ?? "",
            // 4. Payment details
            ["m_payment_id"] = payment.Id.ToString(),
            ["amount"] = payment.AmountGross.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
            ["item_name"] = "Foundly Print Order",
            ["item_description"] = $"{itemCount} printed tags",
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

    public async Task<bool> ProcessItnAsync(string rawBody, string remoteIp)
    {
        try
        {
            // Step 1: IP validation (skip in sandbox mode)
            if (!_config.SandboxMode && !IsValidPayFastIp(remoteIp))
            {
                logger.LogWarning("ITN from invalid IP: {Ip}", remoteIp);
                return false;
            }

            // Step 2: Parse raw body preserving field order
            var pairs = rawBody.Split('&')
                .Select(p => p.Split('=', 2))
                .Where(p => p.Length == 2)
                .Select(p => (key: Uri.UnescapeDataString(p[0]), value: Uri.UnescapeDataString(p[1].Replace('+', ' '))))
                .ToList();

            string GetField(string name) => pairs.FirstOrDefault(p => p.key == name).value ?? "";

            var paymentId = GetField("m_payment_id");
            var pfPaymentId = GetField("pf_payment_id");
            var paymentStatus = GetField("payment_status");
            var amountGross = decimal.Parse(GetField("amount_gross"), System.Globalization.CultureInfo.InvariantCulture);
            var amountFee = decimal.TryParse(GetField("amount_fee"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var fee) ? fee : 0m;
            var amountNet = decimal.TryParse(GetField("amount_net"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var net) ? net : 0m;

            if (!Guid.TryParse(paymentId, out var paymentGuid))
            {
                logger.LogWarning("ITN with invalid m_payment_id: {PaymentId}", paymentId);
                return false;
            }

            // Step 3: Signature validation — use raw body in ORIGINAL order, excluding "signature"
            var receivedSignature = GetField("signature");
            var paramString = string.Join("&",
                rawBody.Split('&')
                    .Where(p => !p.StartsWith("signature=")));

            if (!string.IsNullOrEmpty(_config.Passphrase))
                paramString += $"&passphrase={PhpUrlEncode(_config.Passphrase.Trim())}";

            var expectedSignature = GenerateMd5Hash(paramString);
            logger.LogDebug("ITN param string: {ParamString}", paramString);
            logger.LogDebug("ITN expected sig: {Expected}, received: {Received}", expectedSignature, receivedSignature);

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
            payment.RawItnData = rawBody;
            payment.UpdatedAt = DateTime.UtcNow;

            var order = payment.Order;

            if (paymentStatus == "COMPLETE")
            {
                var now = DateTime.UtcNow;
                order.Status = OrderStatus.Paid;
                order.UpdatedAt = now;

                // Reload order items with CreditBundle nav for credit allocation
                var orderItems = await db.OrderItems
                    .Where(oi => oi.OrderId == order.Id)
                    .Include(oi => oi.CreditBundle)
                    .ToListAsync();

                // Allocate credits from CreditBundle purchases
                var totalCredits = orderItems
                    .Where(oi => oi.Type == OrderItemType.CreditBundle && oi.CreditBundle is not null)
                    .Sum(oi => oi.CreditBundle!.Credits * oi.Quantity);

                if (totalCredits > 0)
                {
                    var account = await db.Users.FindAsync(order.AccountId);
                    if (account is not null)
                    {
                        account.PrintCreditsRemaining += totalCredits;
                        account.UpdatedAt = now;
                        logger.LogInformation("Allocated {Credits} credits to account {AccountId}",
                            totalCredits, order.AccountId);
                    }
                }

                // Create PrintOrder records for print items
                var printItems = orderItems
                    .Where(oi => oi.Type == OrderItemType.Print && oi.TagId.HasValue)
                    .ToList();

                foreach (var item in printItems)
                {
                    var printOrder = new PrintOrder
                    {
                        Id = Guid.NewGuid(),
                        OrderItemId = item.Id,
                        TagId = item.TagId!.Value,
                        Format = item.PrintFormat ?? "standard",
                        Status = PrintOrderStatus.Queued,
                        CreatedAt = now,
                        UpdatedAt = now,
                    };
                    db.Set<PrintOrder>().Add(printOrder);
                }

                if (printItems.Count > 0)
                    logger.LogInformation("Created {Count} print orders for payment {PaymentId}",
                        printItems.Count, paymentId);

                await db.SaveChangesAsync();

                await invoiceService.CreateInvoiceAsync(order.Id);

                logger.LogInformation("Payment {PaymentId} completed. Order {OrderId} marked as Paid.",
                    paymentId, order.Id);
            }
            else
            {
                order.Status = OrderStatus.Failed;
                order.UpdatedAt = DateTime.UtcNow;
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

    public async Task<bool> CancelPaymentAsync(Guid paymentId)
    {
        var payment = await db.Payments
            .Include(p => p.Order)
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.Status == "INITIATED");

        if (payment is null) return false;

        payment.Status = "CANCELLED";
        payment.UpdatedAt = DateTime.UtcNow;

        // Reset order back to Draft (cart)
        var order = payment.Order;
        order.Status = OrderStatus.Draft;
        order.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        logger.LogInformation("Payment {PaymentId} cancelled. Order {OrderId} restored to cart.",
            paymentId, order.Id);
        return true;
    }

    public async Task<int> ExpireStalePaymentsAsync(TimeSpan maxAge)
    {
        var cutoff = DateTime.UtcNow - maxAge;
        var stale = await db.Payments
            .Include(p => p.Order)
            .Where(p => p.Status == "INITIATED" && p.CreatedAt < cutoff)
            .ToListAsync();

        if (stale.Count == 0) return 0;

        foreach (var payment in stale)
        {
            payment.Status = "EXPIRED";
            payment.UpdatedAt = DateTime.UtcNow;

            payment.Order.Status = OrderStatus.Draft;
            payment.Order.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Expired {Count} stale payments, reset orders to Draft", stale.Count);
        return stale.Count;
    }

    /// <summary>
    /// PHP-compatible urlencode: spaces as +, uppercase hex (%2F not %2f).
    /// </summary>
    private static string PhpUrlEncode(string value)
    {
        return Uri.EscapeDataString(value).Replace("%20", "+");
    }

    private string GenerateSignature(Dictionary<string, string> fields)
    {
        var paramString = string.Join("&",
            fields.Where(kv => !string.IsNullOrEmpty(kv.Value))
                  .Select(kv => $"{kv.Key}={PhpUrlEncode(kv.Value.Trim())}"));

        if (!string.IsNullOrEmpty(_config.Passphrase))
            paramString += $"&passphrase={PhpUrlEncode(_config.Passphrase.Trim())}";

        logger.LogDebug("PayFast signature input: {ParamString}", paramString);
        return GenerateMd5Hash(paramString);
    }

    private static string GenerateMd5Hash(string input)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(hash);
    }

    private static bool IsValidPayFastIp(string ip)
    {
        var validRanges = new[]
        {
            "197.97.145.", // 197.97.145.144/28
            "41.74.179.",  // 41.74.179.192/27
        };
        return validRanges.Any(range => ip.StartsWith(range));
    }
}
