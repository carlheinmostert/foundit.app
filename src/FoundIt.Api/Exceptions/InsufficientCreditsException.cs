namespace FoundIt.Api;

public sealed class InsufficientCreditsException : InvalidOperationException
{
    public InsufficientCreditsException(string message) : base(message) { }
}
