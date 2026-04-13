using System.Text;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Assistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/guidance")]
[Authorize]
public sealed class GuidanceController : ControllerBase
{
    private readonly IClaudeClient _claude;
    private readonly ILogger<GuidanceController> _logger;

    public GuidanceController(IClaudeClient claude, ILogger<GuidanceController> logger)
    {
        _claude = claude;
        _logger = logger;
    }

    [HttpPost("chat")]
    public async Task Chat([FromBody] ChatRequestDto request, CancellationToken cancellationToken)
    {
        if (request.Messages.Count == 0)
        {
            Response.StatusCode = 400;
            await Response.WriteAsync("No messages provided", cancellationToken);
            return;
        }

        // Cap message history to last 20 turns for safety
        var messages = request.Messages.TakeLast(20).ToList();

        // Strip context if user did not consent
        var context = request.ShareContext ? request.Context : null;

        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        try
        {
            await foreach (var chunk in _claude.StreamChatAsync(messages, context, cancellationToken))
            {
                // Send each chunk as an SSE event
                var line = "data: " + chunk.Replace("\n", "\\n") + "\n\n";
                var bytes = Encoding.UTF8.GetBytes(line);
                await Response.Body.WriteAsync(bytes, cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
            var done = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
            await Response.Body.WriteAsync(done, cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error streaming guidance chat");
        }
    }
}
