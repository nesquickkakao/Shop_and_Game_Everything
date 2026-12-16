using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly ShopApi _api;
    public AccountController(ShopApi api) => _api = api;

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginForm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(form);

        var res = await _api.Post<AuthResponse>("auth/login", new { email = form.Email.Trim(), password = form.Password });
        if (!res.Ok || res.Data == null)
        {
            ModelState.AddModelError("", res.Error ?? "Login failed.");
            return View(form);
        }

        var user = res.Data;
        if (user.Role != "Admin" && user.Role != "Manager")
        {
            ModelState.AddModelError("", "This area is for shop staff only. Customers use the shop website.");
            return View(form);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "StaffCookie"));
        var props = new AuthenticationProperties { IsPersistent = false, ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(user.ExpiresAt, DateTimeKind.Utc)) };
        props.StoreTokens([new AuthenticationToken { Name = "access_token", Value = user.Token }]);
        await HttpContext.SignInAsync("StaffCookie", principal, props);

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("StaffCookie");
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Denied() => View();
}
