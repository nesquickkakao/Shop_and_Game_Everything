using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

public class CategoriesController : StaffController
{
    public CategoriesController(ShopApi api) : base(api) { }

    public async Task<IActionResult> Index()
    {
        var cats = await Api.Get<List<CategoryDto>>("categories");
        var prods = await Api.Get<List<ProductDto>>("products?includeInactive=true");
        if (!cats.Ok) Fail(cats.Error);
        ViewBag.Counts = (prods.Data ?? new()).Where(p => p.CategoryId != null)
            .GroupBy(p => p.CategoryId!.Value).ToDictionary(g => g.Key, g => g.Count());
        return View(Helpers.Tree(cats.Data ?? new()));
    }

    private async Task FillAsync(int? exclude = null)
    {
        var cats = (await Api.Get<List<CategoryDto>>("categories")).Data ?? new();
        ViewBag.Parents = Helpers.CategoryOptions(cats, "(top level)", exclude);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? parentId)
    {
        await FillAsync();
        return View("Form", new CategoryForm { ParentId = parentId });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CategoryForm form)
    {
        if (ModelState.IsValid)
        {
            var res = await Api.Post<CategoryDto>("categories", form);
            if (res.Ok) { Ok($"Category \"{form.Name}\" was added."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        await FillAsync();
        return View("Form", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var res = await Api.Get<CategoryDto>($"categories/{id}");
        if (!res.Ok) { Fail(res.Error); return RedirectToAction(nameof(Index)); }
        await FillAsync(id);
        var c = res.Data!;
        return View("Form", new CategoryForm { Id = c.Id, Name = c.Name, ParentId = c.ParentId, Description = c.Description, Image = c.Image });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            var res = await Api.Put($"categories/{id}", form);
            if (res.Ok) { Ok($"Category \"{form.Name}\" was saved."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save.");
        }
        await FillAsync(id);
        return View("Form", form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await Api.Delete($"categories/{id}");
        if (res.Ok) Ok("Category deleted."); else Fail(res.Error);
        return RedirectToAction(nameof(Index));
    }
}
