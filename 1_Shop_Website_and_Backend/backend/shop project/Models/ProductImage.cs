using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shop_project.Models
{
    /// <summary>
    /// A picture of a product, uploaded by staff. The file itself lives in the uploads folder; this row remembers
    /// its (generated) name and the order. The image with the lowest SortOrder is the product's main picture.
    /// </summary>
    public class ProductImage
    {
        [Key]
        public int Id { get; set; }

        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public Product? Product { get; set; }

        /// <summary>Random name made by the server (never the name the uploader chose).</summary>
        [Required, MaxLength(100)]
        public string FileName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ContentType { get; set; } = string.Empty;

        public int SizeBytes { get; set; }

        public int SortOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
