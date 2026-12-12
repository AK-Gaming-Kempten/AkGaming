using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AkGaming.Gamenight.Frontend;
[AllowAnonymous]
public sealed class AuthenticationController : Controller
{
    [HttpGet("/authentication/login")]
    public IActionResult Login([FromQuery] string? returnUrl)
    {
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        var properties = new AuthenticationProperties { RedirectUri = destination };
        return Challenge(properties, OpenIdConnectDefaults.AuthenticationScheme);
    }
    [HttpGet("/logout")]
    [HttpGet("/authentication/logout")]
    public IActionResult Logout()
    {
        var properties = new AuthenticationProperties { RedirectUri = "/" };
        return SignOut(properties, CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme);
    }
    [HttpGet("/error")]
    public IActionResult Error()
    {
        return Problem("Die Seite konnte nicht geladen werden. Bitte erneut versuchen.");
    }
}
