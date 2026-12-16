using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ShopAdmin.Services;

/// <summary>If the API rejected our token (expired), sign out and send the user to the login page.</summary>
public class ApiSessionFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        var http = context.HttpContext;
        if (http.Items.ContainsKey("ApiUnauthorized"))
        {
            await http.SignOutAsync("StaffCookie");
            if (context.Controller is Controller c) c.TempData["Error"] = "Your session expired. Please log in again.";
            executed.Result = new RedirectToActionResult("Login", "Account", null);
        }
    }
}
