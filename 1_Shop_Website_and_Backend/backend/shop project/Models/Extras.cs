using System.ComponentModel.DataAnnotations;

namespace shop_project.Models
{
    /// <summary>
    /// The card a customer linked to their account. Only brand, last 4 digits, holder and expiry are kept:
    /// the full card number and the CVV are checked once and then thrown away.
    /// </summary>
    public class SavedCard
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        [MaxLength(20)]
        public string Brand { get; set; } = "Card";
        [MaxLength(4)]
        public string Last4 { get; set; } = string.Empty;
        [MaxLength(100)]
        public string HolderName { get; set; } = string.Empty;
        public int ExpMonth { get; set; }
        public int ExpYear { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>Proof that a user bought the game application with coins (once per user).</summary>
    public class GamePurchase
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int CoinsSpent { get; set; }
        public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>A post on the public "Updates" page ("what is new on the web site").</summary>
    public class SiteUpdate
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;
        [Required, MaxLength(4000)]
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        [MaxLength(100)]
        public string? AuthorName { get; set; }
    }

    /// <summary>A message sent through the public "Contact us" form.</summary>
    public class ContactMessage
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        [Required, MaxLength(150)]
        public string Email { get; set; } = string.Empty;
        [Required, MaxLength(150)]
        public string Subject { get; set; } = string.Empty;
        [Required, MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsRead { get; set; }
        /// <summary>Set when the sender was logged in.</summary>
        public int? UserId { get; set; }
    }
}
