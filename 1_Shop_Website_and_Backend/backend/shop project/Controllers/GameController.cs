using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;

namespace shop_project.Controllers
{
    /// <summary>The game application sold in this shop. It can only be paid with special coins.</summary>
    [Route("api/[controller]")]
    public class GameController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public GameController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        private int PriceCoins => _config.GetValue("Game:PriceCoins", 80);

        private async Task<GameDto> BuildAsync()
        {
            var dto = new GameDto
            {
                Name = _config["Game:Name"] ?? "Our Game",
                Description = _config["Game:Description"] ?? "",
                PriceCoins = PriceCoins,
                CoinsPerTenDollars = _config.GetValue("Game:CoinsPerTenDollars", 5)
            };
            if (User.Identity?.IsAuthenticated == true)
            {
                dto.LoggedIn = true;
                int uid = CurrentUserId;
                dto.CoinBalance = await _context.Users.AsNoTracking().Where(u => u.Id == uid).Select(u => u.CoinBalance).FirstOrDefaultAsync();
                var purchase = await _context.GamePurchases.AsNoTracking().FirstOrDefaultAsync(g => g.UserId == uid);
                dto.Owned = purchase != null;
                dto.PurchasedAt = purchase?.PurchasedAt;
            }
            return dto;
        }

        /// <summary>Public information about the game; if you are logged in it also tells whether you own it and your coins.</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<GameDto>> Get() => Ok(await BuildAsync());

        public class GamePointsDto { public int Points { get; set; } }

        public class AdjustPointsDto
        {
            /// <summary>Positive: points earned in the game (at most 50 at a time). Negative: points spent at the merchant.</summary>
            [System.ComponentModel.DataAnnotations.Range(-1000, 50)]
            public int Delta { get; set; }
        }

        /// <summary>The logged-in player's game points (earned in the game, bought in the shop).</summary>
        [HttpGet("points")]
        [Authorize]
        public async Task<ActionResult<GamePointsDto>> GetPoints()
        {
            int uid = CurrentUserId;
            int points = await _context.Users.AsNoTracking().Where(u => u.Id == uid).Select(u => u.GamePoints).FirstOrDefaultAsync();
            return Ok(new GamePointsDto { Points = points });
        }

        /// <summary>The game adds the points a player earned, or takes the points a player spent. Returns the new total.</summary>
        [HttpPost("points")]
        [Authorize]
        public async Task<ActionResult<GamePointsDto>> AdjustPoints(AdjustPointsDto dto)
        {
            int uid = CurrentUserId;
            var user = await _context.Users.FindAsync(uid);
            if (user == null) return NotFound();
            if (dto.Delta < 0 && user.GamePoints + dto.Delta < 0)
                return BadRequest(new { message = $"You have {user.GamePoints} game points, that is not enough.", code = "NOT_ENOUGH_POINTS" });
            user.GamePoints += dto.Delta;
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Your points changed at the same time. Please try again." }); }
            return Ok(new GamePointsDto { Points = user.GamePoints });
        }

        /// <summary>Buys the game with special coins (once per account).</summary>
        [HttpPost("purchase")]
        [Authorize]
        public async Task<ActionResult<GameDto>> Purchase()
        {
            int uid = CurrentUserId;
            if (await _context.GamePurchases.AnyAsync(g => g.UserId == uid))
                return Conflict(new { message = "You already own the game.", code = "ALREADY_OWNED" });

            var user = await _context.Users.FindAsync(uid);
            if (user == null) return NotFound();

            int price = PriceCoins;
            if (user.CoinBalance < price)
                return BadRequest(new
                {
                    message = $"The game costs {price} coins and you have {user.CoinBalance}. Shop for our products to earn more coins.",
                    code = "NOT_ENOUGH_COINS"
                });

            user.CoinBalance -= price;
            _context.GamePurchases.Add(new GamePurchase { UserId = uid, CoinsSpent = price });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { message = "Your coins changed at the same time. Please try again." });
            }

            return Ok(await BuildAsync());
        }
    }
}

