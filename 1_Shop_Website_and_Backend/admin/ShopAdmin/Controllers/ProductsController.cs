using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

public class ProductsController : StaffController
{
    public ProductsController(ShopApi api) : base(api) { }

    private async Task<List<CategoryDto>> CategoriesAsync() => (await Api.Get<List<CategoryDto>>("categories")).Data ?? new();

    private async Task FillFormListsAsync()
    {
        ViewBag.Categories = Helpers.CategoryOptions(await CategoriesAsync(), "(no category)");
        ViewBag.Types = new List<SelectListItem> { new("Physical", "Physical"), new("Digital", "Digital"), new("Game points (bought here, spent in the game)", "GamePoints") };
        ViewBag.Statuses = new List<SelectListItem> { new("Active (visible in the shop)", "Active"), new("Inactive (hidden)", "Inactive") };
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, string status = "all", bool lowStock = false)
    {
        var res = await Api.Get<List<ProductDto>>("products?includeInactive=true");
        if (!res.Ok) Fail(res.Error);
        var cats = await CategoriesAsync();
        IEnumerable<ProductDto> list = res.Data ?? new();

        if (!string.IsNullOrWhiteSpace(search))
            list = list.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                                   || (p.Description ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));
        if (categoryId != null)
        {
            var ids = Helpers.WithDescendants(cats, categoryId.Value);
            list = list.Where(p => p.CategoryId != null && ids.Contains(p.CategoryId.Value));
        }
        if (status == "active") list = list.Where(p => p.Status == "Active");
        if (status == "inactive") list = list.Where(p => p.Status != "Active");
        if (lowStock) list = list.Where(p => p.Stock <= p.MinStock);

        ViewBag.Search = search; ViewBag.CategoryId = categoryId; ViewBag.Status = status; ViewBag.LowStock = lowStock;
        ViewBag.Categories = Helpers.CategoryOptions(cats, "All categories");
        ViewBag.Total = res.Data?.Count ?? 0;
        return View(list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillFormListsAsync();
        return View("Form", new ProductForm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductForm form, List<IFormFile>? images)
    {
        if (ModelState.IsValid)
        {
            var res = await Api.Post<ProductDto>("products", form);
            if (res.Ok)
            {
                var problems = await UploadAllAsync(res.Data!.Id, images);
                Ok($"Product \"{form.Name}\" was added.");
                if (problems.Count > 0) Fail("Some pictures were not added: " + string.Join(" ", problems));
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", res.Error ?? "Could not save the product.");
        }
        await FillFormListsAsync();
        return View("Form", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var res = await Api.Get<ProductDto>($"products/{id}");
        if (!res.Ok) { Fail(res.Error); return RedirectToAction(nameof(Index)); }
        await FillFormListsAsync();
        ViewBag.Product = res.Data;
        return View("Form", ProductForm.From(res.Data!));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ProductForm form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            var res = await Api.Put($"products/{id}", form);
            if (res.Ok) { Ok($"Product \"{form.Name}\" was saved."); return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", res.Error ?? "Could not save the product.");
        }
        await FillFormListsAsync();
        return View("Form", form);
    }

    /// <summary>Sends each chosen picture to the API; returns a message for every picture that was refused.</summary>
    private async Task<List<string>> UploadAllAsync(int productId, IEnumerable<IFormFile>? files)
    {
        var problems = new List<string>();
        foreach (var file in files ?? Enumerable.Empty<IFormFile>())
        {
            if (file.Length == 0) continue;
            var res = await Api.PostFile<ProductImageDto>($"products/{productId}/images", file);
            if (!res.Ok) problems.Add($"{Path.GetFileName(file.FileName)}: {res.Error}");
        }
        return problems;
    }

    [HttpPost]
    [RequestSizeLimit(60_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 60_000_000)]
    public async Task<IActionResult> UploadImages(int id, List<IFormFile> images)
    {
        if (images == null || images.Count == 0 || images.All(f => f.Length == 0)) { Fail("Choose at least one picture first."); return RedirectToAction(nameof(Edit), new { id }); }
        var problems = await UploadAllAsync(id, images);
        int added = images.Count(f => f.Length > 0) - problems.Count;
        if (added > 0) Ok($"{added} picture{(added == 1 ? "" : "s")} added.");
        if (problems.Count > 0) Fail("Not added: " + string.Join(" ", problems));
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        var res = await Api.Delete($"products/{id}/images/{imageId}");
        if (res.Ok) Ok("Picture deleted."); else Fail(res.Error);
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MakeMainImage(int id, int imageId)
    {
        var res = await Api.Put($"products/{id}/images/{imageId}/main", new { });
        if (res.Ok) Ok("That picture is now the main one."); else Fail(res.Error);
        return RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>Quick change from the product list: new stock level and/or show/hide.</summary>
    [HttpPost]
    public async Task<IActionResult> Quick(int id, int? stock, string? status, string? returnUrl)
    {
        var get = await Api.Get<ProductDto>($"products/{id}");
        if (!get.Ok) { Fail(get.Error); return BackTo(returnUrl); }

        var form = ProductForm.From(get.Data!);
        if (stock != null)
        {
            if (stock < 0) { Fail("Stock cannot be negative."); return BackTo(returnUrl); }
            form.Stock = stock.Value;
        }
        if (status is "Active" or "Inactive") form.Status = status;

        var put = await Api.Put($"products/{id}", form);
        if (put.Ok) Ok($"\"{form.Name}\" updated."); else Fail(put.Error);
        return BackTo(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var res = await Api.Delete($"products/{id}");
        if (!res.Ok) { Fail(res.Error); return BackTo(returnUrl); }

        var check = await Api.Get<ProductDto>($"products/{id}");
        Ok(check.Ok
            ? $"\"{check.Data!.Name}\" is part of past orders, so it was hidden (Inactive) instead of deleted."
            : "Product deleted.");
        return BackTo(returnUrl);
    }
}
