using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SiteDocs.Application.Auth;

namespace SiteDocs.Api.Controllers;

/// <summary>Cookie sign-in for the one demo user. The credential check lives in the Application layer.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(ICredentialValidator credentials) : ControllerBase
{
    public const string LoginRateLimit = "login";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimit)]
    [ProducesResponseType<SessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!credentials.IsValid(request.Username, request.Password))
            return Problem(title: "Wrong username or password.", statusCode: StatusCodes.Status401Unauthorized);

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, request.Username)], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return Ok(new SessionDto(request.Username));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>200 with the user when the cookie is valid, else 401. The SPA calls this on load.</summary>
    [HttpGet("session")]
    [Authorize]
    public ActionResult<SessionDto> Session() => Ok(new SessionDto(User.Identity!.Name!));
}
