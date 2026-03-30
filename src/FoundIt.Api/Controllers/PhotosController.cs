using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/items/{itemId:guid}/photos")]
public sealed class PhotosController : ControllerBase
{
    private readonly IPhotoService _photoService;

    public PhotosController(IPhotoService photoService)
    {
        _photoService = photoService;
    }

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB
    public async Task<IActionResult> Upload(Guid itemId, IFormFile file, CancellationToken ct)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        if (file.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Empty file",
                Detail = "The uploaded file is empty.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var dto = await _photoService.UploadAsync(accountId.Value, itemId, stream, file.FileName, file.ContentType, ct);

            return CreatedAtAction(null, new { itemId, photoId = dto.Id }, dto);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound,
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Photo limit reached",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid image",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpDelete("{photoId:guid}")]
    public async Task<IActionResult> Delete(Guid itemId, Guid photoId, CancellationToken ct)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var deleted = await _photoService.DeleteAsync(accountId.Value, itemId, photoId, ct);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Photo not found",
                Detail = $"No photo with ID '{photoId}' was found for this item.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }

    [HttpPatch("reorder")]
    public async Task<IActionResult> Reorder(Guid itemId, [FromBody] ReorderPhotosRequest request, CancellationToken ct)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var reordered = await _photoService.ReorderAsync(accountId.Value, itemId, request.PhotoIds, ct);

        if (!reordered)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Reorder failed",
                Detail = "Could not reorder photos. Ensure all photo IDs belong to this item.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        return NoContent();
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null) return null;

        return Guid.Parse(userId);
    }
}

public class ReorderPhotosRequest
{
    public List<Guid> PhotoIds { get; set; } = [];
}
