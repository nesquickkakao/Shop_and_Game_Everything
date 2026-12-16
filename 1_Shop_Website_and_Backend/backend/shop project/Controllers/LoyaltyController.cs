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
    [Authorize]
    public class LoyaltyController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILoyaltyService _loyalty;

        public LoyaltyController(AppDbContext context, ILoyaltyService loyalty)
        {
            _context = context;
            _loyalty = loyalty;
        }

        private static RewardDto ToDto(Reward r) => new()
        {
            Id = r.Id, Name = r.Name, Description = r.Description, PointsCost = r.PointsCost,
            RewardType = r.RewardType, Value = r.Value, ProductId = r.ProductId, IsActive = r.IsActive
        };

        [HttpGet("api/loyalty/balance")]
        public async Task<ActionResult<LoyaltyBalanceDto>> GetBalance()
        {
            var a = await _context.LoyaltyAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
            return Ok(new LoyaltyBalanceDto
            {
                PointsBalance = a?.PointsBalance ?? 0,
                TotalEarned = a?.TotalEarned ?? 0,
                UpdatedAt = a?.UpdatedAt ?? DateTime.UtcNow
            });
        }

        [HttpGet("api/loyalty/transactions")]
        public async Task<ActionResult<List<PointTransactionDto>>> GetTransactions() =>
            Ok(await _context.PointTransactions.AsNoTracking()
                .Where(t => t.UserId == CurrentUserId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new PointTransactionDto
                {
                    Id = t.Id, OrderId = t.OrderId, Type = t.Type, Points = t.Points, CreatedAt = t.CreatedAt
                }).ToListAsync());

        [HttpGet("api/rewards")]
        public async Task<ActionResult<List<RewardDto>>> GetRewards()
        {
            var query = _context.Rewards.AsNoTracking().AsQueryable();
            if (!IsStaff) query = query.Where(r => r.IsActive);
            var list = await query.OrderBy(r => r.PointsCost).ToListAsync();
            return Ok(list.Select(ToDto).ToList());
        }

        [HttpPost("api/rewards")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<RewardDto>> CreateReward(SaveRewardDto dto)
        {
            var reward = new Reward();
            if (!await ApplyAsync(reward, dto)) return BadRequest(new { message = "Reward product does not exist." });

            _context.Rewards.Add(reward);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetRewards), null, ToDto(reward));
        }

        [HttpPut("api/rewards/{id:int}")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<IActionResult> UpdateReward(int id, SaveRewardDto dto)
        {
            var reward = await _context.Rewards.FindAsync(id);
            if (reward == null) return NotFound();
            if (!await ApplyAsync(reward, dto)) return BadRequest(new { message = "Reward product does not exist." });

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Spend points on a reward. The result is an Active redemption to use at checkout.</summary>
        [HttpPost("api/rewards/{id:int}/redeem")]
        public async Task<ActionResult<RedemptionDto>> Redeem(int id)
        {
            var reward = await _context.Rewards.FindAsync(id);
            if (reward == null || !reward.IsActive) return NotFound(new { message = "Reward not available." });

            var account = await _loyalty.GetOrCreateAccountAsync(CurrentUserId);
            if (account.PointsBalance < reward.PointsCost)
                return BadRequest(new { message = $"You need {reward.PointsCost} points, you have {account.PointsBalance}." });

            account.PointsBalance -= reward.PointsCost;
            account.UpdatedAt = DateTime.UtcNow;

            var redemption = new RewardRedemption
            {
                UserId = CurrentUserId, RewardId = reward.Id, PointsSpent = reward.PointsCost
            };
            _context.RewardRedemptions.Add(redemption);
            _context.PointTransactions.Add(new PointTransaction
            {
                UserId = CurrentUserId, Type = PointTypes.Redeem, Points = -reward.PointsCost
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Your points changed at the same time. Please retry." });
            }

            return Ok(new RedemptionDto
            {
                Id = redemption.Id, RewardId = reward.Id, RewardName = reward.Name,
                PointsSpent = redemption.PointsSpent, Status = redemption.Status, CreatedAt = redemption.CreatedAt
            });
        }

        [HttpGet("api/rewards/mine")]
        public async Task<ActionResult<List<RedemptionDto>>> MyRedemptions() =>
            Ok(await _context.RewardRedemptions.AsNoTracking()
                .Where(r => r.UserId == CurrentUserId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new RedemptionDto
                {
                    Id = r.Id, RewardId = r.RewardId, RewardName = r.Reward!.Name,
                    PointsSpent = r.PointsSpent, Status = r.Status, CreatedAt = r.CreatedAt
                }).ToListAsync());

        private async Task<bool> ApplyAsync(Reward reward, SaveRewardDto dto)
        {
            if (dto.ProductId != null && !await _context.Products.AnyAsync(p => p.Id == dto.ProductId))
                return false;

            reward.Name = dto.Name.Trim();
            reward.Description = dto.Description;
            reward.PointsCost = dto.PointsCost;
            reward.RewardType = dto.RewardType;
            reward.Value = dto.Value;
            reward.ProductId = dto.ProductId;
            reward.IsActive = dto.IsActive;
            return true;
        }
    }
}
