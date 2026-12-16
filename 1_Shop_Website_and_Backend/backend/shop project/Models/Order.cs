using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shop_project.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        /// <summary>Amount actually charged (items total minus any reward discount).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [MaxLength(30)]
        public string Status { get; set; } = OrderStatus.Pending;

        public int PointsEarned { get; set; }
        public int PointsUsed { get; set; }

        [MaxLength(300)]
        public string? ShippingAddress { get; set; }

        [MaxLength(30)]
        public string PaymentMethod { get; set; } = "Balance";

        /// <summary>Cash payments: what the customer said they will hand over, and the change to give back.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? CashGiven { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? ChangeDue { get; set; }

        /// <summary>Card payments: only brand and last 4 digits are ever kept.</summary>
        [MaxLength(4)]
        public string? CardLast4 { get; set; }

        [MaxLength(20)]
        public string? CardBrand { get; set; }

        /// <summary>Special coins credited to the buyer by this order (GameCurrency products).</summary>
        public int CoinsGranted { get; set; }

        /// <summary>Game points credited to the buyer by this order (GamePoints products).</summary>
        public int GamePointsGranted { get; set; }

        public int? RewardRedemptionId { get; set; }

        [ForeignKey(nameof(RewardRedemptionId))]
        public RewardRedemption? RewardRedemption { get; set; }

        public List<OrderItem> Items { get; set; } = new();
    }
}
