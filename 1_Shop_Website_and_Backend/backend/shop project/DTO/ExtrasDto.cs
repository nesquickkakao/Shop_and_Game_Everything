using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class ProductImageDto
    {
        public int Id { get; set; }
        /// <summary>Relative address, for example /uploads/products/abc.jpg (put the API address in front of it).</summary>
        public string Url { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsMain { get; set; }
    }

    public class CardDto
    {
        public bool HasCard { get; set; }
        public string? Brand { get; set; }
        public string? Last4 { get; set; }
        public string? HolderName { get; set; }
        public int? ExpMonth { get; set; }
        public int? ExpYear { get; set; }
        public bool Expired { get; set; }
    }

    public class SaveCardDto
    {
        /// <summary>Digits only (spaces and dashes are ignored). Checked, then only the last 4 digits are kept.</summary>
        [Required, MaxLength(30)]
        public string CardNumber { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string HolderName { get; set; } = string.Empty;

        [Range(1, 12)]
        public int ExpMonth { get; set; }

        /// <summary>Four digits, e.g. 2028.</summary>
        [Range(2000, 2100)]
        public int ExpYear { get; set; }

        /// <summary>Checked (3 digits, 4 for American Express) and never stored.</summary>
        [Required, RegularExpression(@"^\d{3,4}$")]
        public string Cvv { get; set; } = string.Empty;
    }

    public class GameDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int PriceCoins { get; set; }
        /// <summary>How many coins every full $10 paid in an order earns.</summary>
        public int CoinsPerTenDollars { get; set; }
        public bool LoggedIn { get; set; }
        public bool Owned { get; set; }
        public int CoinBalance { get; set; }
        public DateTime? PurchasedAt { get; set; }
    }

    public class SiteUpdateDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? AuthorName { get; set; }
    }

    public class SaveSiteUpdateDto
    {
        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(4000)]
        public string Body { get; set; } = string.Empty;
    }

    public class SendContactDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Subject { get; set; } = string.Empty;

        [Required, MinLength(10), MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
    }

    public class ContactMessageDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public int? UserId { get; set; }
    }

    public class SetReadDto
    {
        public bool IsRead { get; set; }
    }
}
