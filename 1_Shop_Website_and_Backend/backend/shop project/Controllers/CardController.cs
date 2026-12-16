using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;

namespace shop_project.Controllers
{
    /// <summary>
    /// The card linked to the logged-in user's account (one card per user).
    /// The full number and the CVV are validated and thrown away; only brand, last 4, holder and expiry are stored.
    /// </summary>
    [Route("api/[controller]")]
    [Authorize]
    public class CardController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        public CardController(AppDbContext context) => _context = context;

        private static CardDto ToDto(SavedCard? c)
        {
            if (c == null) return new CardDto { HasCard = false };
            var now = DateTime.UtcNow;
            return new CardDto
            {
                HasCard = true, Brand = c.Brand, Last4 = c.Last4, HolderName = c.HolderName,
                ExpMonth = c.ExpMonth, ExpYear = c.ExpYear,
                Expired = c.ExpYear < now.Year || (c.ExpYear == now.Year && c.ExpMonth < now.Month)
            };
        }

        [HttpGet]
        public async Task<ActionResult<CardDto>> Get() =>
            Ok(ToDto(await _context.SavedCards.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == CurrentUserId)));

        /// <summary>Adds the card, or replaces the one already linked.</summary>
        [HttpPut]
        public async Task<ActionResult<CardDto>> Save(SaveCardDto dto)
        {
            string number = new string(dto.CardNumber.Where(char.IsDigit).ToArray());
            string stripped = dto.CardNumber.Replace(" ", "").Replace("-", "");
            if (number.Length != stripped.Length || number.Length < 13 || number.Length > 19)
                return BadRequest(new { message = "The card number must have 13 to 19 digits." });
            if (!PassesLuhn(number))
                return BadRequest(new { message = "That card number is not valid. Please check the digits." });

            string brand = DetectBrand(number);
            int cvvLength = brand == "American Express" ? 4 : 3;
            if (dto.Cvv.Length != cvvLength)
                return BadRequest(new { message = $"The security code (CVV) of a {brand} card has {cvvLength} digits." });

            var now = DateTime.UtcNow;
            if (dto.ExpYear < now.Year || (dto.ExpYear == now.Year && dto.ExpMonth < now.Month))
                return BadRequest(new { message = "That card has expired." });
            if (dto.ExpYear > now.Year + 20)
                return BadRequest(new { message = "The expiry year is too far in the future." });

            var card = await _context.SavedCards.FirstOrDefaultAsync(c => c.UserId == CurrentUserId);
            if (card == null)
            {
                card = new SavedCard { UserId = CurrentUserId };
                _context.SavedCards.Add(card);
            }
            card.Brand = brand;
            card.Last4 = number[^4..];
            card.HolderName = dto.HolderName.Trim();
            card.ExpMonth = dto.ExpMonth;
            card.ExpYear = dto.ExpYear;
            card.CreatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(ToDto(card));
        }

        [HttpDelete]
        public async Task<IActionResult> Remove()
        {
            var card = await _context.SavedCards.FirstOrDefaultAsync(c => c.UserId == CurrentUserId);
            if (card != null)
            {
                _context.SavedCards.Remove(card);
                await _context.SaveChangesAsync();
            }
            return NoContent();
        }

        /// <summary>Luhn checksum used by all card numbers (catches typing mistakes).</summary>
        public static bool PassesLuhn(string digits)
        {
            int sum = 0; bool alt = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int d = digits[i] - '0';
                if (alt) { d *= 2; if (d > 9) d -= 9; }
                sum += d; alt = !alt;
            }
            return sum % 10 == 0;
        }

        public static string DetectBrand(string n)
        {
            if (n.StartsWith('4')) return "Visa";
            if (n.Length >= 2 && int.TryParse(n[..2], out var p2))
            {
                if (p2 >= 51 && p2 <= 55) return "Mastercard";
                if (p2 == 34 || p2 == 37) return "American Express";
                if (p2 == 65) return "Discover";
            }
            if (n.Length >= 4 && int.TryParse(n[..4], out var p4))
            {
                if (p4 >= 2221 && p4 <= 2720) return "Mastercard";
                if (p4 == 6011) return "Discover";
            }
            return "Card";
        }
    }
}
