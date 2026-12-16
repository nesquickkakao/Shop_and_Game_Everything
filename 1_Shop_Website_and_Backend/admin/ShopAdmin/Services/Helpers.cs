using Microsoft.AspNetCore.Mvc.Rendering;
using ShopAdmin.Models;

namespace ShopAdmin.Services;

public static class Helpers
{
    /// <summary>Address of the Shop API (without /api). Product pictures are loaded from here by the browser.</summary>
    public static string ApiOrigin { get; set; } = "http://localhost:5007";

    public static string? ImageSrc(string? path) => string.IsNullOrEmpty(path) ? null : ApiOrigin + path;

    /// <summary>"Electronics / Phones" style path for every category, sorted so children follow their parent.</summary>
    public static List<(CategoryDto Category, string Path, int Depth)> Tree(IEnumerable<CategoryDto> all)
    {
        var list = all.ToList();
        var result = new List<(CategoryDto, string, int)>();
        void Walk(int? parent, string prefix, int depth)
        {
            foreach (var c in list.Where(x => x.ParentId == parent).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                string path = prefix == "" ? c.Name : prefix + " / " + c.Name;
                result.Add((c, path, depth));
                Walk(c.Id, path, depth + 1);
            }
        }
        Walk(null, "", 0);
        return result;
    }

    public static List<SelectListItem> CategoryOptions(IEnumerable<CategoryDto> all, string emptyText, int? exclude = null)
    {
        var opts = new List<SelectListItem> { new(emptyText, "") };
        opts.AddRange(Tree(all).Where(t => t.Category.Id != exclude).Select(t => new SelectListItem(t.Path, t.Category.Id.ToString())));
        return opts;
    }

    /// <summary>Ids of a category and everything below it.</summary>
    public static HashSet<int> WithDescendants(IEnumerable<CategoryDto> all, int id)
    {
        var list = all.ToList();
        var ids = new HashSet<int> { id };
        bool added = true;
        while (added)
        {
            added = false;
            foreach (var c in list)
                if (c.ParentId != null && ids.Contains(c.ParentId.Value) && ids.Add(c.Id)) added = true;
        }
        return ids;
    }

    public static string StatusBadge(string status) => status switch
    {
        "Delivered" or "Active" => "success",
        "Shipped" => "info",
        "Cancelled" or "Inactive" => "danger",
        "Paid" => "primary",
        _ => "secondary"
    };

    public static string RoleBadge(string role) => role switch { "Admin" => "danger", "Manager" => "warning", _ => "secondary" };
}
