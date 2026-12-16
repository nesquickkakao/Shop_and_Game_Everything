using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shop_project.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public int Stock { get; set; }

        /// <summary>Stock level at or below which the product shows up in the low-stock report.</summary>
        public int MinStock { get; set; }

        public int? CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public Category? CategoryRef { get; set; }

        /// <summary>Category name as text (kept so old rows that only had a text category still work).</summary>
        [MaxLength(80)]
        public string? Category { get; set; }

        [MaxLength(20)]
        public string Type { get; set; } = ProductTypes.Physical;

        /// <summary>Only used when Type = GameCurrency.</summary>
        public int CoinAmount { get; set; }

        /// <summary>Only used when Type = GamePoints: how many game points one piece gives.</summary>
        public int GamePointsAmount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = ProductStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Pictures of the product, main picture first (lowest SortOrder).</summary>
        public List<ProductImage> Images { get; set; } = new();

        /// <summary>Optimistic concurrency token: stops two buyers from both taking the last item.</summary>
        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
