namespace FoundIt.Api.Services;

public interface IImageProcessingService
{
    Task<(Stream fullImage, Stream thumbnail)> ProcessAsync(Stream input, CancellationToken ct = default);
}
