using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class AddCartItemDto
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemDto
    {
        [Range(1, 1000)]
        public int Quantity { get; set; }
    }

    public class CheckoutDto
    {
        [MaxLength(300)]
        public string? ShippingAddress { get; set; }

        /// <summary>Optional active reward redemption (e.g. a discount) to apply to this order.</summary>
        public int? RedemptionId { get; set; }

        /// <summary>Cash, Card or Balance (default Balance, the old behaviour).</summary>
        [AllowedValues(null, "Balance", "Cash", "Card")]
        public string? PaymentMethod { get; set; }

        /// <summary>Cash only: the amount the customer will hand over (must cover the total).</summary>
        [Range(0, 10_000_000)]
        public decimal? CashGiven { get; set; }
    }

    public class CartItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }
        public string? ImageUrl { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
        public bool InStock => AvailableStock >= Quantity;
    }

    public class CartDto
    {
        public int CartId { get; set; }
        public List<CartItemDto> Items { get; set; } = new();
        public decimal TotalAmount => Items.Sum(i => i.LineTotal);
        public bool AllItemsInStock => Items.All(i => i.InStock);
        public decimal UserBalance { get; set; }
        /// <summary>True when the cart holds game points: those can only be paid by card.</summary>
        public bool RequiresCard { get; set; }
        public bool CanAfford => UserBalance >= TotalAmount;
    }
}
