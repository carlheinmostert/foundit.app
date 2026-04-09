using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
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

        Payment payment;

        if (orders.Count == 0)
        {
            // Idempotent: if there's a recent INITIATED payment for this account, reuse it
            // (handles the case where PaymentRedirect re-calls checkout after Cart already did)
            var existing = await db.Payments
                .Include(p => p.Order)
                .Where(p => p.Order.AccountId == accountId && p.Status == "INITIATED")
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync();

            if (existing is null)
                throw new InvalidOperationException("No cart orders to checkout");

            payment = existing;
            logger.LogInformation("Reusing existing INITIATED payment {PaymentId}", payment.Id);
        }
        else
        {
            // Calculate total
            var subtotal = orders.SelectMany(o => o.OrderItems).Sum(oi => oi.Quantity * oi.UnitPrice);
            var vat = Math.Round(subtotal * VatRate, 2);
            var total = subtotal + vat;

            if (total <= 0)
                throw new InvalidOperationException("Order total must be greater than zero");

            // Create payment record
            payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = orders[0].Id,
                Status = "INITIATED",
                AmountGross = total,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            db.Payments.Add(payment);

            // Load account shipping address to stamp on orders
            var ownerAccount = await db.Users.FindAsync(accountId);
            var shippingAddress = ownerAccount?.ShippingAddress;

            // Transition orders to Pending and link to payment
            foreach (var order in orders)
            {
                order.Status = OrderStatus.Pending;
                order.IsInCart = false;
                order.PaymentId = payment.Id;
                order.ShippingAddress = shippingAddress;
                order.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }

        // Load account for email
        var account = await db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found");

        // Count items for description
        var pendingOrders = orders.Count > 0
            ? orders
            : await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Pending)
                .Include(o => o.OrderItems).ToListAsync();
        var itemCount = pendingOrders.SelectMany(o => o.OrderItems).Sum(oi => oi.Quantity);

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
            ["item_name"] = "FoundIt Print Order",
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
            // Raw body is URL-encoded form data: key1=val1&key2=val2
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

            // Step 3: Signature validation
            // Build param string from raw body in ORIGINAL order, excluding "signature"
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

            // Update all orders for this account that are Pending
            var accountId = payment.Order.AccountId;
            var pendingOrders = await db.Orders
                .Where(o => o.AccountId == accountId && o.Status == OrderStatus.Pending)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.CreditBundle)
                .ToListAsync();

            if (paymentStatus == "COMPLETE")
            {
                var now = DateTime.UtcNow;
                foreach (var order in pendingOrders)
                {
                    order.Status = OrderStatus.Paid;
                    order.UpdatedAt = now;
                }

                // Allocate credits from CreditBundle purchases
                var allItems = pendingOrders.SelectMany(o => o.OrderItems).ToList();
                var totalCredits = allItems
                    .Where(oi => oi.Type == OrderItemType.CreditBundle && oi.CreditBundle is not null)
                    .Sum(oi => oi.CreditBundle!.Credits * oi.Quantity);

                if (totalCredits > 0)
                {
                    var account = await db.Users.FindAsync(accountId);
                    if (account is not null)
                    {
                        account.FreeCreditsRemaining += totalCredits;
                        account.UpdatedAt = now;
                        logger.LogInformation("Allocated {Credits} credits to account {AccountId}",
                            totalCredits, accountId);
                    }
                }

                // Create PrintOrder records for print items
                var printItems = allItems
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

                // Create one invoice covering all orders in this payment
                await invoiceService.CreateInvoiceForPaymentAsync(pendingOrders.Select(o => o.Id).ToList());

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

    /// <summary>
    /// PHP-compatible urlencode: spaces as +, uppercase hex (%2F not %2f).
    /// Uri.EscapeDataString gives uppercase hex but %20 for spaces, so we swap.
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

    private static string BuildItnParamString(IFormCollection form)
    {
        // ITN: use raw values as received (already decoded by ASP.NET), no URL encoding
        return string.Join("&",
            form.Where(kv => kv.Key != "signature" && !string.IsNullOrEmpty(kv.Value))
                .Select(kv => $"{kv.Key}={kv.Value.ToString().Trim()}"));
    }

    private static string GenerateMd5Hash(string input)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(hash);
    }

    public async Task<bool> CancelPaymentAsync(Guid paymentId)
    {
        var payment = await db.Payments
            .Include(p => p.Order)
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.Status == "INITIATED");

        if (payment is null) return false;

        payment.Status = "CANCELLED";
        payment.UpdatedAt = DateTime.UtcNow;

        // Reset all Pending orders for this account back to cart
        var pendingOrders = await db.Orders
            .Where(o => o.AccountId == payment.Order.AccountId && o.Status == OrderStatus.Pending)
            .ToListAsync();

        foreach (var order in pendingOrders)
        {
            order.Status = OrderStatus.Draft;
            order.IsInCart = true;
            order.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Payment {PaymentId} cancelled. {OrderCount} orders restored to cart.",
            paymentId, pendingOrders.Count);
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
        }

        // Reset associated Pending orders back to Draft/InCart
        var accountIds = stale.Select(p => p.Order.AccountId).Distinct();
        var pendingOrders = await db.Orders
            .Where(o => accountIds.Contains(o.AccountId) && o.Status == OrderStatus.Pending)
            .ToListAsync();

        foreach (var order in pendingOrders)
        {
            order.Status = OrderStatus.Draft;
            order.IsInCart = true;
            order.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Expired {Count} stale payments, reset {OrderCount} orders to Draft",
            stale.Count, pendingOrders.Count);
        return stale.Count;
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
