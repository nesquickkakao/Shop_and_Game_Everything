using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shop_project.Models
{
    public class LoyaltyAccount
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int PointsBalance { get; set; }
        public int TotalEarned { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }

    /// <summary>Append-only journal of every point movement (audit trail).</summary>
    public class PointTransaction
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? OrderId { get; set; }

        [ForeignKey(nameof(OrderId))]
        public Order? Order { get; set; }

        [MaxLength(20)]
        public string Type { get; set; } = PointTypes.Earn;

        /// <summary>Signed: positive for Earn, negative for Redeem / Reversal.</summary>
        public int Points { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class Reward
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public int PointsCost { get; set; }

        [MaxLength(20)]
        public string RewardType { get; set; } = RewardTypes.Discount;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Value { get; set; }

        public int? ProductId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class RewardRedemption
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int RewardId { get; set; }

        [ForeignKey(nameof(RewardId))]
        public Reward? Reward { get; set; }

        public int PointsSpent { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = RedemptionStatus.Active;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
