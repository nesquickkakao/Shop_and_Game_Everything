using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

public class OrdersController : StaffController
{
    public OrdersController(ShopApi api) : base(api) { }

    public async Task<IActionResult> Index(string status = "all", string? q = null)
    {
        var res = await Api.Get<List<OrderDto>>("orders");
        if (!res.Ok) Fail(res.Error);
        IEnumerable<OrderDto> list = res.Data ?? new();
        ViewBag.AllCount = list.Count();
        if (status != "all") list = list.Where(o => o.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
            list = list.Where(o => o.UserFullName.Contains(q, StringComparison.OrdinalIgnoreCase) || o.Id.ToString() == q.Trim().TrimStart('#'));
        ViewBag.Status = status; ViewBag.Q = q;
        return View(list.ToList());
    }

    public async Task<IActionResult> Details(int id)
    {
        var res = await Api.Get<OrderDto>($"orders/{id}");
        if (!res.Ok) { Fail(res.Error); return RedirectToAction(nameof(Index)); }
        return View(res.Data);
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        var res = await Api.Put($"orders/{id}/status", new { status });
        if (res.Ok) Ok($"Order #{id} is now {status}."); else Fail(res.Error);
        return RedirectToAction(nameof(Details), new { id });
    }
}
