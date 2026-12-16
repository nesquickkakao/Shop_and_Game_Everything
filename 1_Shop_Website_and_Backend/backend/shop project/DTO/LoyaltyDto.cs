using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class LoyaltyBalanceDto
    {
        public int PointsBalance { get; set; }
        public int TotalEarned { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PointTransactionDto
    {
        public int Id { get; set; }
        public int? OrderId { get; set; }
        public string Type { get; set; } = string.Empty;
        public int Points { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RewardDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int PointsCost { get; set; }
        public string RewardType { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public int? ProductId { get; set; }
        public bool IsActive { get; set; }
    }

    public class SaveRewardDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int PointsCost { get; set; }

        [AllowedValues("Discount", "FreeShipping", "Product")]
        public string RewardType { get; set; } = "Discount";

        [Range(0, 1_000_000)]
        public decimal Value { get; set; }

        public int? ProductId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class RedemptionDto
    {
        public int Id { get; set; }
        public int RewardId { get; set; }
        public string RewardName { get; set; } = string.Empty;
        public int PointsSpent { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
