using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using shop_project.Models;
using shop_project.Services;

namespace shop_project.Extensions
{
    /// <summary>Shared helpers for controllers: who is calling, and how to report service errors.</summary>
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

        protected bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Manager);

        /// <summary>True when the caller is the given user, or is an Admin/Manager.</summary>
        protected bool IsSelfOrStaff(int userId) => IsStaff || CurrentUserId == userId;

        protected ObjectResult FromError(ServiceResult result) =>
            StatusCode(result.StatusCode, new { message = result.Error, details = result.Details, code = result.Code });
    }
}
