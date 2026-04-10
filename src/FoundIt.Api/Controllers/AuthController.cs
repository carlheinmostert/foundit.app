using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Auth;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<Account> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ITagService _tagService;
    private readonly IConfiguration _configuration;

    public AuthController(
        UserManager<Account> userManager,
        ITokenService tokenService,
        ITagService tagService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _tagService = tagService;
        _configuration = configuration;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!request.AcceptTerms)
        {
            return ValidationProblem(
                new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    { nameof(request.AcceptTerms), ["You must accept the terms of service."] }
                }));
        }

        if (!request.AcceptPrivacy)
        {
            return ValidationProblem(
                new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    { nameof(request.AcceptPrivacy), ["You must accept the privacy policy."] }
                }));
        }

        var now = DateTime.UtcNow;

        var account = new Account
        {
            Email = request.Email,
            UserName = request.Email,
            DisplayName = request.DisplayName,
            Status = AccountStatus.Active,
            TermsAcceptedAt = now,
            PrivacyAcceptedAt = now,
            PrintCreditsRemaining = 5,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var result = await _userManager.CreateAsync(account, request.Password);

        if (!result.Succeeded)
        {
            var errors = new Dictionary<string, string[]>();
            foreach (var error in result.Errors)
            {
                errors[error.Code] = [error.Description];
            }

            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var roles = await _userManager.GetRolesAsync(account);
        var response = CreateAuthResponse(account, roles);

        return CreatedAtAction(nameof(Me), response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var account = await _userManager.FindByEmailAsync(request.Email);

        if (account is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid credentials",
                Detail = "The email or password is incorrect.",
                Status = StatusCodes.Status401Unauthorized,
            });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(account, request.Password);

        if (!passwordValid)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid credentials",
                Detail = "The email or password is incorrect.",
                Status = StatusCodes.Status401Unauthorized,
            });
        }

        if (account.Status == AccountStatus.Deleted)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Account deleted",
                Detail = "This account has been deleted.",
                Status = StatusCodes.Status401Unauthorized,
            });
        }

        var roles = await _userManager.GetRolesAsync(account);
        var response = CreateAuthResponse(account, roles);

        return Ok(response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public IActionResult Refresh([FromBody] RefreshTokenRequest request)
    {
        return StatusCode(StatusCodes.Status501NotImplemented, new ProblemDetails
        {
            Title = "Not implemented",
            Detail = "Token refresh will be implemented with persistent refresh token storage.",
            Status = StatusCodes.Status501NotImplemented,
        });
    }

    [HttpPost("social-login")]
    [AllowAnonymous]
    public IActionResult SocialLogin([FromBody] SocialLoginRequest request)
    {
        return StatusCode(StatusCodes.Status501NotImplemented, new ProblemDetails
        {
            Title = "Not implemented",
            Detail = "Social login will be implemented with OAuth provider configuration.",
            Status = StatusCodes.Status501NotImplemented,
        });
    }

    [HttpPost("link-provider")]
    [Authorize]
    public IActionResult LinkProvider([FromBody] LinkProviderRequest request)
    {
        return StatusCode(StatusCodes.Status501NotImplemented, new ProblemDetails
        {
            Title = "Not implemented",
            Detail = "Provider linking will be implemented with OAuth provider configuration.",
            Status = StatusCodes.Status501NotImplemented,
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null)
        {
            return Unauthorized();
        }

        var account = await _userManager.FindByIdAsync(userId);

        if (account is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Account not found",
                Detail = "The authenticated account could not be found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(MapToDto(account));
    }

    [HttpPatch("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateAccountRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null)
        {
            return Unauthorized();
        }

        var account = await _userManager.FindByIdAsync(userId);

        if (account is null)
        {
            return NotFound();
        }

        if (request.DisplayName is not null)
            account.DisplayName = request.DisplayName;
        if (request.PhoneNumber is not null)
            account.PhoneNumber = request.PhoneNumber;
        if (request.ShippingAddress is not null)
            account.ShippingAddress = request.ShippingAddress;

        account.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(account);

        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Update failed",
                Detail = "Could not update account.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        return Ok(MapToDto(account));
    }

    [HttpDelete("me")]
    [Authorize]
    public async Task<IActionResult> DeleteMe()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null)
        {
            return Unauthorized();
        }

        var account = await _userManager.FindByIdAsync(userId);

        if (account is null)
        {
            return NotFound();
        }

        account.Status = AccountStatus.Deleted;
        account.DeletedAt = DateTime.UtcNow;
        account.UpdatedAt = DateTime.UtcNow;

        await _userManager.UpdateAsync(account);

        // Deactivate all tags for this account
        await _tagService.DeactivateAccountTagsAsync(account.Id);

        return NoContent();
    }

    private static AccountDto MapToDto(Account account)
    {
        return new AccountDto
        {
            Id = account.Id,
            Email = account.Email ?? string.Empty,
            DisplayName = account.DisplayName,
            Status = account.Status.ToString(),
            PhoneNumber = account.PhoneNumber,
            ShippingAddress = account.ShippingAddress,
            PrintCreditsRemaining = account.PrintCreditsRemaining,
            CreatedAt = account.CreatedAt,
        };
    }

    private AuthResponse CreateAuthResponse(Account account, IList<string> roles)
    {
        var expiryMinutes = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "60");

        return new AuthResponse
        {
            AccessToken = _tokenService.GenerateAccessToken(account, roles),
            RefreshToken = _tokenService.GenerateRefreshToken(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Account = MapToDto(account),
        };
    }
}
