using FoundIt.Shared.Models.DTOs.Payments;

namespace FoundIt.Api.Services;

public interface IPayFastService
{
    Task<PayFastCheckoutResult> InitiateCheckoutAsync(Guid accountId);
    Task<bool> ProcessItnAsync(IFormCollection formData, string remoteIp);
}
