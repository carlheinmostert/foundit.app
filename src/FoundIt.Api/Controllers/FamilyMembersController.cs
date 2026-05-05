using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.FamilyMembers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/family-members")]
public sealed class FamilyMembersController : BaseAuthController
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
        var members = await _familyMemberService.GetAllAsync(accountId);
        return Ok(members);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var accountId = GetAccountId();
        var member = await _familyMemberService.GetByIdAsync(accountId, id);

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
        var member = await _familyMemberService.CreateAsync(accountId, request);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFamilyMemberRequest request)
    {
        var accountId = GetAccountId();
        var member = await _familyMemberService.UpdateAsync(accountId, id, request);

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
        var deleted = await _familyMemberService.DeleteAsync(accountId, id);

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
        var reassigned = await _familyMemberService.ReassignItemsAsync(accountId, id, toMemberId);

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
}
