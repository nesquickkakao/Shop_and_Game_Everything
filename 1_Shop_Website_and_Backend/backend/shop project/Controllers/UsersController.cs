using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;
using shop_project.Services;

namespace shop_project.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IOrderService _orders;

        public UsersController(AppDbContext context, IOrderService orders)
        {
            _context = context;
            _orders = orders;
        }

        private static UserDto ToDto(User u) => new()
        {
            Id = u.Id,
            FullName = u.FullName,
            Username = u.Username,
            Email = u.Email,
            Role = u.Role,
            Balance = u.Balance, CoinBalance = u.CoinBalance, GamePoints = u.GamePoints,
            CreatedAt = u.CreatedAt
        };

        [HttpGet]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<List<UserDto>>> GetAll()
        {
            var users = await _context.Users.AsNoTracking()
                .Select(u => new UserDto
                {
                    Id = u.Id, FullName = u.FullName, Username = u.Username, Email = u.Email,
                    Role = u.Role, Balance = u.Balance, CoinBalance = u.CoinBalance, GamePoints = u.GamePoints, CreatedAt = u.CreatedAt
                })
                .ToListAsync();
            return Ok(users);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserDto>> GetById(int id)
        {
            if (!IsSelfOrStaff(id)) return Forbid();

            var user = await _context.Users.FindAsync(id);
            return user == null ? NotFound() : Ok(ToDto(user));
        }

        [HttpGet("{id:int}/orders")]
        public async Task<ActionResult<List<OrderDto>>> GetOrders(int id)
        {
            if (!IsSelfOrStaff(id)) return Forbid();
            return Ok(await _orders.GetForUserAsync(id));
        }

        /// <summary>Admin only: create an account with a chosen role (Admin, Manager or Customer).</summary>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<UserDto>> Create(CreateUserDto dto)
        {
            string email = dto.Email.Trim();
            if (await _context.Users.AnyAsync(u => u.Email == email))
                return Conflict(new { message = "A user with this email already exists." });

            string? wanted = string.IsNullOrWhiteSpace(dto.Username) ? null : dto.Username.Trim();
            if (wanted != null && await _context.Users.AnyAsync(u => u.Username == wanted))
                return Conflict(new { message = "That user name is already taken." });
            string username = wanted ?? await UsernameHelper.MakeUniqueAsync(_context, email);

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Username = username,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                Balance = 0,
                CreatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToDto(user));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateUserDto dto)
        {
            if (!IsSelfOrStaff(id)) return Forbid();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            string email = dto.Email.Trim();
            if (await _context.Users.AnyAsync(u => u.Id != id && u.Email == email))
                return Conflict(new { message = "Another user already uses this email." });

            user.FullName = dto.FullName.Trim();
            user.Email = email;

            if (dto.Role != null && dto.Role != user.Role)
            {
                if (!User.IsInRole(Roles.Admin)) return Forbid();
                if (id == CurrentUserId)
                    return BadRequest(new { message = "You cannot change your own role." });
                user.Role = dto.Role;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            if (id == CurrentUserId)
                return BadRequest(new { message = "You cannot delete your own account." });

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (await _context.Orders.AnyAsync(o => o.UserId == id))
                return Conflict(new { message = "This user has orders and cannot be deleted." });

            _context.PointTransactions.RemoveRange(_context.PointTransactions.Where(t => t.UserId == id));
            _context.RewardRedemptions.RemoveRange(_context.RewardRedemptions.Where(r => r.UserId == id));
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("topup")]
        public async Task<ActionResult<UserDto>> TopUp(TopUpBalanceDto dto)
        {
            var user = await _context.Users.FindAsync(CurrentUserId);
            if (user == null) return NotFound();

            var card = await _context.SavedCards.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == user.Id);
            if (card == null)
                return BadRequest(new { message = "Add a payment card in Settings before you top up your balance.", code = "CARD_REQUIRED" });
            var now = DateTime.UtcNow;
            if (card.ExpYear < now.Year || (card.ExpYear == now.Year && card.ExpMonth < now.Month))
                return BadRequest(new { message = $"Your {card.Brand} card ending {card.Last4} has expired. Please add a new card.", code = "CARD_EXPIRED" });

            user.Balance += dto.Amount;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Your balance changed at the same time. Please retry." });
            }

            return Ok(ToDto(user));
        }
    }
}
