using FoundIt.Shared.Models.DTOs.Assistant;

namespace FoundIt.Api.Services;

public interface IClaudeClient
{
    IAsyncEnumerable<string> StreamChatAsync(
        List<ChatMessageDto> messages,
        GuidanceContextDto? context,
        CancellationToken cancellationToken = default);
}
