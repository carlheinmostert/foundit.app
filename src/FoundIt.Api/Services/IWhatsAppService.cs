namespace FoundIt.Api.Services;

public interface IWhatsAppService
{
    Task<string?> SendScanAlertAsync(Guid notificationId);
    Task<string?> SendReportAlertAsync(Guid notificationId);
    Task<string?> SendLostModeConfirmationAsync(Guid notificationId);
    Task SendVerificationCodeAsync(Guid accountId);
    Task<bool> VerifyCodeAsync(Guid accountId, string code);
}
