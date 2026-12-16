using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

/// <summary>The posts shown on the shop's public "Updates" page.</summary>
public class UpdatesController : StaffController
{
    public UpdatesController(ShopApi api) : base(api) { }

    public async Task<IActionResult> Index()
    {
        var res = await Api.Get<List<SiteUpdateDto>>("updates");
        if (!res.Ok) Fail(res.Error);
        return View(res.Data ?? new());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new SiteUpdateForm());

    [HttpPost]
    public async Task<IActionResult> Create(SiteUpdateForm form)
    {
        if (ModelState.IsValid)
        {
            var res = await Api.Post<SiteUpdateDto>("updates", form);
            if (res.Ok) { Ok("The update is now live on the shop's Updates page."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        return View("Form", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var res = await Api.Get<SiteUpdateDto>($"updates/{id}");
        if (!res.Ok) { Fail(res.Error); return RedirectToAction(nameof(Index)); }
        return View("Form", new SiteUpdateForm { Id = id, Title = res.Data!.Title, Body = res.Data.Body });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, SiteUpdateForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            var res = await Api.Put($"updates/{id}", form);
            if (res.Ok) { Ok("Update saved."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        return View("Form", form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await Api.Delete($"updates/{id}");
        if (res.Ok) Ok("Update deleted."); else Fail(res.Error);
        return RedirectToAction(nameof(Index));
    }
}
