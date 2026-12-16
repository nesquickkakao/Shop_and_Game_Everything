using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

/// <summary>Employees, admins and customers. Admin only (a Manager cannot open this section).</summary>
[Authorize(Roles = "Admin")]
public class UsersController : StaffController
{
    public UsersController(ShopApi api) : base(api) { }

    private static List<SelectListItem> RoleOptions() => new()
    {
        new("Manager (employee: products, orders, rewards)", "Manager"),
        new("Admin (everything, including users)", "Admin"),
        new("Customer", "Customer")
    };

    public async Task<IActionResult> Index(string role = "all", string? q = null)
    {
        var res = await Api.Get<List<UserDto>>("users");
        if (!res.Ok) Fail(res.Error);
        IEnumerable<UserDto> list = res.Data ?? new();
        ViewBag.All = list.ToList();
        if (role != "all") list = list.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(q))
            list = list.Where(u => u.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) || u.Email.Contains(q, StringComparison.OrdinalIgnoreCase));
        ViewBag.Role = role; ViewBag.Q = q; ViewBag.Me = CurrentUserId;
        return View(list.OrderBy(u => u.Role == "Customer").ThenBy(u => u.FullName).ToList());
    }

    [HttpGet]
    public IActionResult Create(string? role)
    {
        ViewBag.Roles = RoleOptions();
        return View(new CreateUserForm { Role = role is "Admin" or "Manager" or "Customer" ? role : "Manager" });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserForm form)
    {
        if (ModelState.IsValid)
        {
            var res = await Api.Post<UserDto>("users", new
            {
                fullName = form.FullName.Trim(), username = string.IsNullOrWhiteSpace(form.Username) ? null : form.Username.Trim(), email = form.Email.Trim(), password = form.Password, role = form.Role
            });
            if (res.Ok) { Ok($"{form.Role} account for {form.FullName} was created. They can log in to the shop and the game with the e-mail (or user name) and the password you set."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not create the account.");
        }
        ViewBag.Roles = RoleOptions();
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var res = await Api.Get<UserDto>($"users/{id}");
        if (!res.Ok) { Fail(res.Error); return RedirectToAction(nameof(Index)); }
        ViewBag.Roles = RoleOptions();
        ViewBag.IsMe = id == CurrentUserId;
        var u = res.Data!;
        return View(new EditUserForm { Id = u.Id, FullName = u.FullName, Email = u.Email, Role = u.Role });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EditUserForm form)
    {
        form.Id = id;
        bool isMe = id == CurrentUserId;
        if (ModelState.IsValid)
        {
            var res = await Api.Put($"users/{id}", new { fullName = form.FullName.Trim(), email = form.Email.Trim(), role = isMe ? null : form.Role });
            if (res.Ok) { Ok("Account saved."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        ViewBag.Roles = RoleOptions();
        ViewBag.IsMe = isMe;
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await Api.Delete($"users/{id}");
        if (res.Ok) Ok("Account deleted."); else Fail(res.Error);
        return RedirectToAction(nameof(Index));
    }
}
