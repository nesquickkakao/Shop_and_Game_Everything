using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public int MinStock { get; set; }
        public int? CategoryId { get; set; }
        public string? Category { get; set; }
        public string Type { get; set; } = string.Empty;
        public int CoinAmount { get; set; }
        public int GamePointsAmount { get; set; }
        public string Status { get; set; } = string.Empty;

        /// <summary>Main picture (relative address) or null when the product has no picture.</summary>
        public string? ImageUrl { get; set; }

        /// <summary>All pictures, main first. Only filled when one product is requested.</summary>
        public List<ProductImageDto>? Images { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateProductDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Range(0, 1_000_000)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int Stock { get; set; }

        [Range(0, int.MaxValue)]
        public int MinStock { get; set; }

        public int? CategoryId { get; set; }

        [AllowedValues("Physical", "Digital", "GameCurrency", "GamePoints")]
        public string Type { get; set; } = "Physical";

        [Range(0, int.MaxValue)]
        public int CoinAmount { get; set; }

        /// <summary>Only for Type = GamePoints: how many game points one piece gives.</summary>
        [Range(0, 1000000)]
        public int GamePointsAmount { get; set; }

        [AllowedValues("Active", "Inactive")]
        public string Status { get; set; } = "Active";
    }

    public class UpdateProductDto : CreateProductDto
    {
    }

    public class CategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public string? Description { get; set; }
        public string? Image { get; set; }
    }

    public class SaveCategoryDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public int? ParentId { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        [MaxLength(300)]
        public string? Image { get; set; }
    }
}
