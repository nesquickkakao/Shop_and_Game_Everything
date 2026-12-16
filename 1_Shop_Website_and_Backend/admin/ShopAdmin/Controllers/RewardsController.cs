using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

public class RewardsController : StaffController
{
    public RewardsController(ShopApi api) : base(api) { }

    private async Task FillAsync()
    {
        ViewBag.Types = new List<SelectListItem> { new("Discount", "Discount"), new("Free shipping", "FreeShipping"), new("Product", "Product") };
        var products = (await Api.Get<List<ProductDto>>("products?includeInactive=true")).Data ?? new();
        var opts = new List<SelectListItem> { new("(none)", "") };
        opts.AddRange(products.OrderBy(p => p.Name).Select(p => new SelectListItem(p.Name, p.Id.ToString())));
        ViewBag.Products = opts;
    }

    public async Task<IActionResult> Index()
    {
        var res = await Api.Get<List<RewardDto>>("rewards");
        if (!res.Ok) Fail(res.Error);
        return View(res.Data ?? new());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillAsync();
        return View("Form", new RewardForm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(RewardForm form)
    {
        if (ModelState.IsValid)
        {
            var res = await Api.Post<RewardDto>("rewards", form);
            if (res.Ok) { Ok($"Reward \"{form.Name}\" was created."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        await FillAsync();
        return View("Form", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var list = await Api.Get<List<RewardDto>>("rewards");
        var r = list.Data?.FirstOrDefault(x => x.Id == id);
        if (r == null) { Fail(list.Error ?? "Reward not found."); return RedirectToAction(nameof(Index)); }
        await FillAsync();
        return View("Form", new RewardForm
        {
            Id = r.Id, Name = r.Name, Description = r.Description, PointsCost = r.PointsCost,
            RewardType = r.RewardType, Value = r.Value, ProductId = r.ProductId, IsActive = r.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, RewardForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            var res = await Api.Put($"rewards/{id}", form);
            if (res.Ok) { Ok($"Reward \"{form.Name}\" was saved."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        await FillAsync();
        return View("Form", form);
    }

    /// <summary>Switch a reward on or off without opening the form.</summary>
    [HttpPost]
    public async Task<IActionResult> Toggle(int id)
    {
        var list = await Api.Get<List<RewardDto>>("rewards");
        var r = list.Data?.FirstOrDefault(x => x.Id == id);
        if (r == null) { Fail(list.Error ?? "Reward not found."); return RedirectToAction(nameof(Index)); }
        var form = new RewardForm
        {
            Name = r.Name, Description = r.Description, PointsCost = r.PointsCost, RewardType = r.RewardType,
            Value = r.Value, ProductId = r.ProductId, IsActive = !r.IsActive
        };
        var res = await Api.Put($"rewards/{id}", form);
        if (res.Ok) Ok($"\"{r.Name}\" is now {(form.IsActive ? "active" : "switched off")}."); else Fail(res.Error);
        return RedirectToAction(nameof(Index));
    }
}
