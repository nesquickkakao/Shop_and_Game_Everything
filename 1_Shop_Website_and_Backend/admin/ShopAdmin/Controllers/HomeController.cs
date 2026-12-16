using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopAdmin.Models;
using ShopAdmin.Services;

namespace ShopAdmin.Controllers;

public class HomeController : StaffController
{
    public HomeController(ShopApi api) : base(api) { }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardVm();
        var products = Api.Get<List<ProductDto>>("products?includeInactive=true");
        var low = Api.Get<List<ProductDto>>("products/low-stock");
        var orders = Api.Get<List<OrderDto>>("orders");
        Task<ApiResult<List<UserDto>>>? users = User.IsInRole("Admin") ? Api.Get<List<UserDto>>("users") : null;
        var msgs = Api.Get<List<ContactMessageDto>>("contact");
        await Task.WhenAll(products, low, orders, msgs);
        vm.UnreadMessages = (msgs.Result.Data ?? new()).Count(m => !m.IsRead);

        if (!products.Result.Ok) vm.Error = products.Result.Error;
        else if (!orders.Result.Ok) vm.Error = orders.Result.Error;

        var p = products.Result.Data ?? new();
        vm.ActiveProducts = p.Count(x => x.Status == "Active");
        vm.HiddenProducts = p.Count(x => x.Status != "Active");
        vm.LowStock = (low.Result.Data ?? new()).Take(10).ToList();
        var o = orders.Result.Data ?? new();
        vm.RecentOrders = o.Take(6).ToList();
        vm.OrdersByStatus = o.GroupBy(x => x.Status).ToDictionary(g => g.Key, g => g.Count());
        vm.Revenue = o.Where(x => x.Status != "Cancelled").Sum(x => x.TotalAmount);
        if (users != null) vm.UserCount = (await users).Data?.Count;
        return View(vm);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
