namespace FoundIt.Shared.Models.DTOs.Assistant;

public sealed class ChatRequestDto
{
    public List<ChatMessageDto> Messages { get; set; } = [];
    public bool ShareContext { get; set; }
    public GuidanceContextDto? Context { get; set; }
}
