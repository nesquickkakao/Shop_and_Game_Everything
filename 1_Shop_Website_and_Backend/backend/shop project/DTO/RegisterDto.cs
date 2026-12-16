using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class RegisterDto
    {
        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        /// <summary>Shown in the shop and in the game. 3-20 letters, numbers or _ (unique).</summary>
        [Required, RegularExpression(@"^[A-Za-z0-9_]{3,20}$", ErrorMessage = "The user name must have 3 to 20 characters: letters, numbers or _.")]
        public string Username { get; set; } = string.Empty;

        /// <summary>Optional. Defaults to the user name.</summary>
        [MaxLength(100)]
        public string? FullName { get; set; }

        [Required, MinLength(8), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        /// <summary>Optional. Creates an Admin when it matches Admin:RegistrationCode in configuration.</summary>
        public string? AdminCode { get; set; }
    }

    public class LoginDto
    {
        /// <summary>The email address OR the user name (the shop and the game log in the same way).</summary>
        [Required, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public int CoinBalance { get; set; }
        /// <summary>Points for the fox merchant in the game.</summary>
        public int GamePoints { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}
