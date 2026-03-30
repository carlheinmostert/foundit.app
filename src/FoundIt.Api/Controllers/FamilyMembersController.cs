using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.FamilyMembers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/family-members")]
public sealed class FamilyMembersController : ControllerBase
{
    private readonly IFamilyMemberService _familyMemberService;

    public FamilyMembersController(IFamilyMemberService familyMemberService)
    {
        _familyMemberService = familyMemberService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var members = await _familyMemberService.GetAllAsync(accountId.Value);
        return Ok(members);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var member = await _familyMemberService.GetByIdAsync(accountId.Value, id);

        if (member is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Family member not found",
                Detail = $"No family member with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(member);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFamilyMemberRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var member = await _familyMemberService.CreateAsync(accountId.Value, request);

        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFamilyMemberRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var member = await _familyMemberService.UpdateAsync(accountId.Value, id, request);

        if (member is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Family member not found",
                Detail = $"No family member with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(member);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var deleted = await _familyMemberService.DeleteAsync(accountId.Value, id);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Family member not found",
                Detail = $"No family member with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/reassign/{toMemberId:guid}")]
    public async Task<IActionResult> ReassignItems(Guid id, Guid toMemberId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var reassigned = await _familyMemberService.ReassignItemsAsync(accountId.Value, id, toMemberId);

        if (!reassigned)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Family member not found",
                Detail = "One or both family members were not found.",
                Status = StatusCodes.Status404NotFound,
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
