using System.Security.Claims;
using Backend.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService, IConfiguration config) : ControllerBase
{
    [HttpGet("google/login")]
    public IActionResult GoogleLogin()
    {
        var redirectUri = Url.Action(nameof(GoogleComplete), "Auth", null, Request.Scheme);
        var props = new AuthenticationProperties { RedirectUri = redirectUri };
        return Challenge(props, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet("google/complete")]
    public async Task<IActionResult> GoogleComplete()
    {
        // trim any trailing slash so we don't build "//auth/callback".
        var frontendBaseUrl = config["Frontend:BaseUrl"]?.TrimEnd('/') ?? string.Empty;
        
        var result = await HttpContext.AuthenticateAsync("ExternalLogin");
        if (!result.Succeeded)
            return Redirect($"{frontendBaseUrl}/auth/error");

        var token = await authService.HandleGoogleCallbackAsync(result.Principal!);
        await HttpContext.SignOutAsync("ExternalLogin");

        return Redirect($"{frontendBaseUrl}/auth/callback?token={token}");
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await authService.GetCurrentUserAsync(userId);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout() => Ok();
}
