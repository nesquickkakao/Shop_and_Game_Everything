using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Models;
using shop_project.Services;

namespace shop_project.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext context, ITokenService tokenService, IConfiguration config)
        {
            _context = context;
            _tokenService = tokenService;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            string email = dto.Email.Trim();

            string username = dto.Username.Trim();
            if (await _context.Users.AnyAsync(u => u.Email == email))
                return Conflict(new { message = "A user with this email already exists." });
            if (await _context.Users.AnyAsync(u => u.Username == username))
                return Conflict(new { message = "That user name is already taken." });

            string? adminCode = _config["Admin:RegistrationCode"];
            bool wantsAdmin = !string.IsNullOrWhiteSpace(adminCode)
                              && string.Equals(dto.AdminCode?.Trim(), adminCode, StringComparison.Ordinal);

            var user = new User
            {
                FullName = string.IsNullOrWhiteSpace(dto.FullName) ? username : dto.FullName.Trim(),
                Username = username,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = wantsAdmin ? Roles.Admin : Roles.Customer,
                Balance = 0,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetById", "Users", new { id = user.Id }, BuildResponse(user));
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            string who = dto.Email.Trim();
            User? user = await _context.Users.FirstOrDefaultAsync(u => u.Email == who || u.Username == who);

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return Unauthorized(new { message = "Invalid email, user name or password." });

            return Ok(BuildResponse(user));
        }

        private AuthResponseDto BuildResponse(User user)
        {
            var (token, expiresAt) = _tokenService.GenerateToken(user);
            return new AuthResponseDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                Balance = user.Balance,
                CoinBalance = user.CoinBalance,
                GamePoints = user.GamePoints,
                Token = token,
                ExpiresAt = expiresAt
            };
        }
    }
}
