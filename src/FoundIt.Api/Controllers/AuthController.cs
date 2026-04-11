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
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ITagService _tagService;
    private readonly IWhatsAppService _whatsAppService;
    private readonly IConfiguration _configuration;

    public AuthController(
        UserManager<Account> userManager,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService,
        ITagService tagService,
        IWhatsAppService whatsAppService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _refreshTokenService = refreshTokenService;
        _tagService = tagService;
        _whatsAppService = whatsAppService;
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

        await _userManager.AddToRoleAsync(account, "User");

        var roles = await _userManager.GetRolesAsync(account);
        var response = await CreateAuthResponseAsync(account, roles);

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

        // Self-heal: ensure existing users have the User role
        if (!roles.Contains("User"))
        {
            await _userManager.AddToRoleAsync(account, "User");
            roles = await _userManager.GetRolesAsync(account);
        }

        var response = await CreateAuthResponseAsync(account, roles);

        return Ok(response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var storedToken = await _refreshTokenService.GetByTokenAsync(request.RefreshToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid refresh token",
                Detail = "The refresh token is invalid or has expired.",
                Status = StatusCodes.Status401Unauthorized,
            });
        }

        var account = storedToken.Account;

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

        // Rotate: revoke old token, create new pair
        var refreshDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
        var newRefreshToken = await _refreshTokenService.CreateAsync(account.Id, refreshDays);
        await _refreshTokenService.RevokeAsync(request.RefreshToken, newRefreshToken);

        var expiryMinutes = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "60");

        return Ok(new AuthResponse
        {
            AccessToken = _tokenService.GenerateAccessToken(account, roles),
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Account = MapToDto(account, roles),
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        await _refreshTokenService.RevokeAsync(request.RefreshToken);
        return NoContent();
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

        var roles = await _userManager.GetRolesAsync(account);
        return Ok(MapToDto(account, roles));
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

        if (request.WhatsAppNumber is not null)
        {
            if (request.WhatsAppNumber != account.WhatsAppNumber)
            {
                // Number changed — reset verification
                account.WhatsAppVerified = false;
                account.WhatsAppVerifiedAt = null;
                account.WhatsAppVerifyCode = null;
                account.WhatsAppVerifyCodeExpiresAt = null;
            }
            account.WhatsAppNumber = request.WhatsAppNumber;
        }

        if (request.WhatsAppOptIn.HasValue)
        {
            account.WhatsAppOptIn = request.WhatsAppOptIn.Value;
            if (request.WhatsAppOptIn.Value && account.WhatsAppOptInAt is null)
            {
                account.WhatsAppOptInAt = DateTime.UtcNow;
            }
        }

        account.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(account);

        if (!updateResult.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Update failed",
                Detail = "Could not update account.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        var roles = await _userManager.GetRolesAsync(account);
        return Ok(MapToDto(account, roles));
    }

    [HttpPost("me/whatsapp/send-code")]
    [Authorize]
    public async Task<IActionResult> SendWhatsAppVerification()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (userId is null) return Unauthorized();

        var account = await _userManager.FindByIdAsync(userId);
        if (account is null) return NotFound();

        if (string.IsNullOrWhiteSpace(account.WhatsAppNumber))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "No WhatsApp number",
                Detail = "Please save a WhatsApp number first.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        await _whatsAppService.SendVerificationCodeAsync(account.Id);
        return Ok(new { message = "Verification code sent" });
    }

    [HttpPost("me/whatsapp/verify")]
    [Authorize]
    public async Task<IActionResult> VerifyWhatsApp([FromBody] VerifyWhatsAppRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (userId is null) return Unauthorized();

        var account = await _userManager.FindByIdAsync(userId);
        if (account is null) return NotFound();

        var success = await _whatsAppService.VerifyCodeAsync(account.Id, request.Code);

        if (!success)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Verification failed",
                Detail = "Invalid or expired code. Please request a new one.",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        var roles = await _userManager.GetRolesAsync(account);
        return Ok(MapToDto(account, roles));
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

        // Revoke all refresh tokens and deactivate all tags
        await _refreshTokenService.RevokeAllForAccountAsync(account.Id);
        await _tagService.DeactivateAccountTagsAsync(account.Id);

        return NoContent();
    }

    private static AccountDto MapToDto(Account account, IList<string>? roles = null)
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
            WhatsAppNumber = account.WhatsAppNumber,
            WhatsAppVerified = account.WhatsAppVerified,
            WhatsAppVerifiedAt = account.WhatsAppVerifiedAt,
            WhatsAppOptIn = account.WhatsAppOptIn,
            WhatsAppOptInAt = account.WhatsAppOptInAt,
            CreatedAt = account.CreatedAt,
        };
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(Account account, IList<string> roles)
    {
        var expiryMinutes = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "60");
        var refreshDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");

        var refreshToken = await _refreshTokenService.CreateAsync(account.Id, refreshDays);

        return new AuthResponse
        {
            AccessToken = _tokenService.GenerateAccessToken(account, roles),
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Account = MapToDto(account, roles),
        };
    }
}
