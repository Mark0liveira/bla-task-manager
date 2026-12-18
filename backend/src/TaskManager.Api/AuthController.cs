using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application;

namespace TaskManager.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AccountService accounts, IAntiforgery antiforgery, IWebHostEnvironment environment)
    : ControllerBase
{
    [HttpGet("csrf")]
    public IActionResult GetCsrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = !environment.IsDevelopment() || Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
        return NoContent();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(Credentials input, CancellationToken cancellationToken)
    {
        var created = await accounts.Register(input.Email, input.Password, cancellationToken);
        if (!created)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "This email is already registered.");
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(Credentials input, CancellationToken cancellationToken)
    {
        var account = await accounts.SignIn(input.Email, input.Password, cancellationToken);
        if (account is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()), new Claim(ClaimTypes.Email, account.Email)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return NoContent();
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Me() => Ok(new
    {
        Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        Email = User.FindFirstValue(ClaimTypes.Email)
    });

    public sealed record Credentials(string? Email, string? Password);
}
