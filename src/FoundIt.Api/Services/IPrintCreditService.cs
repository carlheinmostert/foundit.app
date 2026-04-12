using FoundIt.Shared.Models.Entities;

namespace FoundIt.Api.Services;

public interface IPrintCreditService
{
    Task<int> GetBalanceAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<PrintSession?> TryReserveAsync(Guid accountId, Guid tagId, Guid itemId, int stickerCount, CancellationToken cancellationToken = default);
    Task<bool> ConfirmAsync(Guid sessionId, Guid accountId, CancellationToken cancellationToken = default);
    Task<bool> RefundAsync(Guid sessionId, Guid accountId, CancellationToken cancellationToken = default);
    Task GrantAsync(Guid accountId, int credits, CancellationToken cancellationToken = default);
    Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default);
}
