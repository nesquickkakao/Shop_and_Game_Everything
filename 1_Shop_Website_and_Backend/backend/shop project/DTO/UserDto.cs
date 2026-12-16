using System.ComponentModel.DataAnnotations;

namespace shop_project.DTO
{
    public class UserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public int CoinBalance { get; set; }
        public int GamePoints { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateUserDto
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        /// <summary>Ignored unless the caller is an Admin. Leave null to keep the current role.</summary>
        [AllowedValues(null, "Admin", "Manager", "Customer")]
        public string? Role { get; set; }
    }

    /// <summary>Used by an Admin to create an account with any role (employee, admin or customer).</summary>
    public class CreateUserDto
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        /// <summary>Optional: made from the email address when left empty.</summary>
        [RegularExpression(@"^[A-Za-z0-9_]{3,20}$", ErrorMessage = "The user name must have 3 to 20 characters: letters, numbers or _.")]
        public string? Username { get; set; }

        [Required, AllowedValues("Admin", "Manager", "Customer")]
        public string Role { get; set; } = "Manager";
    }

    public class TopUpBalanceDto
    {
        [Range(0.01, 10000)]
        public decimal Amount { get; set; }
    }
}
