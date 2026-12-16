using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ShopAdmin.Models;

/// <summary>Empty answer (204 No Content) of the API.</summary>
public record Unit;

public class AuthResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public decimal Balance { get; set; }
    public string Token { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}

public class LoginForm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
}

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int MinStock { get; set; }
    public int? CategoryId { get; set; }
    public string? Category { get; set; }
    public string Type { get; set; } = "";
    public int CoinAmount { get; set; }
    public int GamePointsAmount { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? ImageUrl { get; set; }
    public List<ProductImageDto>? Images { get; set; }
}

public class ProductImageDto
{
    public int Id { get; set; }
    public string Url { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsMain { get; set; }
}

public class ProductForm
{
    [JsonIgnore] public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
    [Range(0, 1_000_000)] public decimal Price { get; set; }
    [Range(0, int.MaxValue)] public int Stock { get; set; }
    [Range(0, int.MaxValue), Display(Name = "Minimum stock")] public int MinStock { get; set; }
    [Display(Name = "Category")] public int? CategoryId { get; set; }
    public string Type { get; set; } = "Physical";
    [Range(0, int.MaxValue), Display(Name = "Coin amount")] public int CoinAmount { get; set; }
    [Range(0, 1000000), Display(Name = "Game points per piece")] public int GamePointsAmount { get; set; }
    public string Status { get; set; } = "Active";

    public static ProductForm From(ProductDto p) => new()
    {
        Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price, Stock = p.Stock,
        MinStock = p.MinStock, CategoryId = p.CategoryId, Type = p.Type, CoinAmount = p.CoinAmount, GamePointsAmount = p.GamePointsAmount, Status = p.Status
    };
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public string? Description { get; set; }
    public string? Image { get; set; }
}

public class CategoryForm
{
    [JsonIgnore] public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Display(Name = "Parent category")] public int? ParentId { get; set; }
    [StringLength(500)] public string? Description { get; set; }
    [StringLength(300)] public string? Image { get; set; }
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserFullName { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public string Status { get; set; } = "";
    public int PointsEarned { get; set; }
    public int PointsUsed { get; set; }
    public string? ShippingAddress { get; set; }
    public string PaymentMethod { get; set; } = "";
    public decimal? CashGiven { get; set; }
    public decimal? ChangeDue { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public int CoinsGranted { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class UserDto
{
    public string Username { get; set; } = "";
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public decimal Balance { get; set; }
    public int CoinBalance { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateUserForm
{
    [StringLength(20, MinimumLength = 3), RegularExpression(@"^[A-Za-z0-9_]+$", ErrorMessage = "Use only letters, numbers and _."), Display(Name = "User name (optional)")] public string? Username { get; set; }
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "Manager";
}

public class EditUserForm
{
    [JsonIgnore] public int Id { get; set; }
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    public string? Role { get; set; }
}

public class RewardDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int PointsCost { get; set; }
    public string RewardType { get; set; } = "";
    public decimal Value { get; set; }
    public int? ProductId { get; set; }
    public bool IsActive { get; set; }
}

public class RewardForm
{
    [JsonIgnore] public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Points cost")] public int PointsCost { get; set; } = 10;
    [Display(Name = "Type")] public string RewardType { get; set; } = "Discount";
    [Range(0, 1_000_000), Display(Name = "Value ($ off)")] public decimal Value { get; set; }
    [Display(Name = "Product")] public int? ProductId { get; set; }
    [Display(Name = "Active")] public bool IsActive { get; set; } = true;
}

public class SiteUpdateDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? AuthorName { get; set; }
}

public class SiteUpdateForm
{
    [JsonIgnore] public int Id { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(4000)] public string Body { get; set; } = "";
}

public class ContactMessageDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public int? UserId { get; set; }
}

public class DashboardVm
{
    public int UnreadMessages { get; set; }
    public int ActiveProducts { get; set; }
    public int HiddenProducts { get; set; }
    public List<ProductDto> LowStock { get; set; } = new();
    public List<OrderDto> RecentOrders { get; set; } = new();
    public Dictionary<string, int> OrdersByStatus { get; set; } = new();
    public decimal Revenue { get; set; }
    public int? UserCount { get; set; }
    public string? Error { get; set; }
}
