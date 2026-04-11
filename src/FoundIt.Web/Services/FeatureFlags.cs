namespace FoundIt.Web.Services;

public class FeatureFlags
{
    public bool EnableUserPhotos { get; set; }

    /// <summary>
    /// Master switch for the self-print hero flow. Always on in dev and
    /// production today; exists so it can be cut off quickly if a print-path
    /// regression ships. Hides the Print button and /items/{id}/print route
    /// when false.
    /// </summary>
    public bool SelfPrintEnabled { get; set; } = true;

    /// <summary>
    /// Gates the user-facing pre-print RETAIL purchase flow — the "buy a pack
    /// of pre-print stickers" CTA that only makes sense once a physical retail
    /// partner is chosen and fulfilment is wired. Default false until launch.
    /// Never gates admin minting, the claim flow, or the data model — those
    /// must stay live so in-house promotional batches and QA work.
    /// </summary>
    public bool PrePrintRetailEnabled { get; set; }

    /// <summary>
    /// Gates the user-facing custom-print purchase flow (the 5-step Order
    /// Prints wizard, cart, PayFast checkout, Fulfillment admin). On by
    /// default because custom already ships; exists so it can be paused if
    /// the fulfilment queue is blocked.
    /// </summary>
    public bool CustomFulfilmentEnabled { get; set; } = true;
}
