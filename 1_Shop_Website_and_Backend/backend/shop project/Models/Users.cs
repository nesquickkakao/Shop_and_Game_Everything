using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shop_project.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        /// <summary>The name shown in the game and on the web site. Unique; shop and game share the same accounts.</summary>
        [Required, MaxLength(30)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(30)]
        public string Role { get; set; } = Roles.Customer;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; } = 0;

        /// <summary>Special coins (bought as GameCurrency products); spent on the game application.</summary>
        public int CoinBalance { get; set; }

        /// <summary>Points for the fox merchant in the game: earned in the game and bought in the shop (GamePoints products).</summary>
        public int GamePoints { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
