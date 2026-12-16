using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

/// <summary>Inbox of the shop's "Contact us" form.</summary>
public class MessagesController : StaffController
{
    public MessagesController(ShopApi api) : base(api) { }

    public async Task<IActionResult> Index(string filter = "all")
    {
        var res = await Api.Get<List<ContactMessageDto>>("contact");
        if (!res.Ok) Fail(res.Error);
        var all = res.Data ?? new();
        ViewBag.Filter = filter; ViewBag.AllCount = all.Count; ViewBag.Unread = all.Count(m => !m.IsRead);
        IEnumerable<ContactMessageDto> list = all;
        if (filter == "unread") list = list.Where(m => !m.IsRead);
        if (filter == "read") list = list.Where(m => m.IsRead);
        return View(list.ToList());
    }

    [HttpPost]
    public async Task<IActionResult> SetRead(int id, bool isRead, string? returnUrl)
    {
        var res = await Api.Put($"contact/{id}/read", new { isRead });
        if (!res.Ok) Fail(res.Error);
        return BackTo(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var res = await Api.Delete($"contact/{id}");
        if (res.Ok) Ok("Message deleted."); else Fail(res.Error);
        return BackTo(returnUrl);
    }
}
