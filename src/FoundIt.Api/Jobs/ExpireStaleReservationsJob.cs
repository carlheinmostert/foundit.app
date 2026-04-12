using FoundIt.Api.Services;

namespace FoundIt.Api.Jobs;

public sealed class ExpireStaleReservationsJob
{
    private readonly IPrintCreditService _printCredits;
    private readonly ILogger<ExpireStaleReservationsJob> _logger;

    public ExpireStaleReservationsJob(IPrintCreditService printCredits, ILogger<ExpireStaleReservationsJob> logger)
    {
        _printCredits = printCredits;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var expired = await _printCredits.ExpireStaleReservationsAsync(cancellationToken);
        if (expired > 0)
            _logger.LogInformation("Expired {Count} stale print reservation(s)", expired);
    }
}
