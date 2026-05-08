namespace FoundIt.Api;

public sealed class TagConflictException : InvalidOperationException
{
    public TagConflictException(string message) : base(message) { }
}
