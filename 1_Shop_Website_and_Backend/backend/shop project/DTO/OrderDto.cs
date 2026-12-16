using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class CreateOrderItemDto
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; }
    }

    public class CreateOrderDto
    {
        [Required, MinLength(1)]
        public List<CreateOrderItemDto> Items { get; set; } = new();

        [MaxLength(300)]
        public string? ShippingAddress { get; set; }

        public int? RedemptionId { get; set; }

        /// <summary>Cash, Card or Balance (default Balance, the old behaviour).</summary>
        [AllowedValues(null, "Balance", "Cash", "Card")]
        public string? PaymentMethod { get; set; }

        /// <summary>Cash only: the amount the customer will hand over (must cover the total).</summary>
        [Range(0, 10_000_000)]
        public decimal? CashGiven { get; set; }
    }

    public class UpdateOrderStatusDto
    {
        [Required, AllowedValues("Shipped", "Delivered", "Cancelled")]
        public string Status { get; set; } = string.Empty;
    }

    public class OrderItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => Quantity * UnitPrice;
    }

    public class OrderDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserFullName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PointsEarned { get; set; }
        public int PointsUsed { get; set; }
        public string? ShippingAddress { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal? CashGiven { get; set; }
        public decimal? ChangeDue { get; set; }
        public string? CardBrand { get; set; }
        public string? CardLast4 { get; set; }
        public int CoinsGranted { get; set; }
        public int GamePointsGranted { get; set; }
        /// <summary>True when every line of the order is game points (nothing to ship; the customer just sees "Paid").</summary>
        public bool GamePointsOnly { get; set; }
        public List<OrderItemDto> Items { get; set; } = new();
    }
}
