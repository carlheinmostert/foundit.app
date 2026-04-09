using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Tags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/tags")]
public sealed class TagsController : ControllerBase
{
    private readonly ITagService _tagService;

    public TagsController(ITagService tagService)
    {
        _tagService = tagService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTagRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        try
        {
            var tag = await _tagService.CreateAsync(accountId.Value, request);
            return CreatedAtAction(nameof(GetById), new { id = tag.Id }, tag);
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("CONFLICT:"))
        {
            return Conflict(new ProblemDetails
            {
                Title = "Tag already exists",
                Detail = ex.Message.Replace("CONFLICT:", string.Empty),
                Status = StatusCodes.Status409Conflict,
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("NOCREDITS:"))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "No credits available",
                Detail = ex.Message.Replace("NOCREDITS:", string.Empty),
                Status = StatusCodes.Status400BadRequest,
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Cannot create tag",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var tags = await _tagService.GetByAccountAsync(accountId.Value);
        return Ok(tags);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var tag = await _tagService.GetByIdAsync(accountId.Value, id);

        if (tag is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Tag not found",
                Detail = $"No tag with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(tag);
    }

    [HttpGet("{id:guid}/qr")]
    public async Task<IActionResult> GetQrCode(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var result = await _tagService.GetQrCodeAsync(accountId.Value, id);

        if (result is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Tag not found",
                Detail = $"No tag with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return File(result.ImageData, result.ContentType);
    }

    [HttpGet("{id:guid}/qr/download")]
    public async Task<IActionResult> DownloadQrCode(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var result = await _tagService.GetQrCodeAsync(accountId.Value, id);

        if (result is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Tag not found",
                Detail = $"No tag with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return File(result.ImageData, result.ContentType, result.FileName);
    }

    [HttpPost("{id:guid}/upgrade")]
    public async Task<IActionResult> Upgrade(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        try
        {
            var tag = await _tagService.UpgradeTagAsync(accountId.Value, id);

            if (tag is null)
                return NotFound(new ProblemDetails
                {
                    Title = "Tag not found",
                    Detail = $"No tag with ID '{id}' was found.",
                    Status = StatusCodes.Status404NotFound,
                });

            return Ok(tag);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Cannot upgrade tag",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpPost("{id:guid}/transfer")]
    public async Task<IActionResult> InitiateTransfer(Guid id, [FromBody] InitiateTransferRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        try
        {
            var tag = await _tagService.InitiateTransferAsync(accountId.Value, id, request);

            if (tag is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Tag not found",
                    Detail = $"No tag with ID '{id}' was found.",
                    Status = StatusCodes.Status404NotFound,
                });
            }

            return Ok(tag);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Transfer failed",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpGet("{id:guid}/print/{templateId:guid}")]
    public async Task<IActionResult> GetPrintPdf(Guid id, Guid templateId, [FromServices] PrintAssetService printService)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var pdf = await printService.GeneratePdfAsync(accountId.Value, id, templateId);
        if (pdf is null) return NotFound();

        return File(pdf, "application/pdf", $"FoundIt-Print-{templateId}.pdf");
    }

    [HttpGet("{id:guid}/print/all")]
    public async Task<IActionResult> GetAllPrintPdfs(Guid id, [FromServices] PrintAssetService printService)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var zip = await printService.GenerateAllPdfsZipAsync(accountId.Value, id);
        if (zip is null) return NotFound();

        return File(zip, "application/zip", "FoundIt-Print-Templates.zip");
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null) return null;

        return Guid.Parse(userId);
    }
}
