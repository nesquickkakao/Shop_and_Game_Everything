using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

/// <summary>Base class of every admin page: only logged-in Admins and Managers get in.</summary>
[Authorize(Roles = "Admin,Manager")]
public abstract class StaffController : Controller
{
    protected ShopApi Api { get; }
    protected StaffController(ShopApi api) => Api = api;

    protected int CurrentUserId =>
        int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");

    protected void Ok(string message) => TempData["Success"] = message;
    protected void Fail(string? message) => TempData["Error"] = message ?? "Something went wrong.";

    /// <summary>Redirect to a local address (used to come back to a filtered list), otherwise to the given action.</summary>
    protected IActionResult BackTo(string? returnUrl, string action = "Index") =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(action);
}
