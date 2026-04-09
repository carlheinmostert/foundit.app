using FoundIt.Shared.Models.DTOs.Payments;

namespace FoundIt.Api.Services;

public interface IPayFastService
{
    Task<PayFastCheckoutResult> InitiateCheckoutAsync(Guid accountId);
    Task<bool> ProcessItnAsync(string rawBody, string remoteIp);
    Task<bool> CancelPaymentAsync(Guid paymentId);
    Task<int> ExpireStalePaymentsAsync(TimeSpan maxAge);
}
