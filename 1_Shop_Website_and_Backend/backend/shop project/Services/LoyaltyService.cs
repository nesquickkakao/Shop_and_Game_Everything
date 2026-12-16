using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.Models;

namespace shop_project.Services
{
    public interface ILoyaltyService
    {
        Task<LoyaltyAccount> GetOrCreateAccountAsync(int userId);
        Task EarnForOrderAsync(Order order);
        Task ReverseForOrderAsync(Order order);
    }

    /// <summary>
    /// Loyalty rules from the spec: 1 point per full 5$ paid, every movement is journalled.
    /// These methods only stage changes in the DbContext; the caller calls SaveChanges so the
    /// order and its points are saved in one atomic transaction.
    /// </summary>
    public class LoyaltyService : ILoyaltyService
    {
        private const decimal DollarsPerPoint = 5m;
        private readonly AppDbContext _context;

        public LoyaltyService(AppDbContext context) => _context = context;

        public static int CalculatePoints(decimal totalPaid) =>
            (int)Math.Floor(totalPaid / DollarsPerPoint);

        public async Task<LoyaltyAccount> GetOrCreateAccountAsync(int userId)
        {
            var account = await _context.LoyaltyAccounts.FirstOrDefaultAsync(a => a.UserId == userId);
            if (account == null)
            {
                account = new LoyaltyAccount { UserId = userId };
                _context.LoyaltyAccounts.Add(account);
            }
            return account;
        }

        public async Task EarnForOrderAsync(Order order)
        {
            int points = CalculatePoints(order.TotalAmount);
            order.PointsEarned = points;
            if (points <= 0) return;

            var account = await GetOrCreateAccountAsync(order.UserId);
            account.PointsBalance += points;
            account.TotalEarned += points;
            account.UpdatedAt = DateTime.UtcNow;

            _context.PointTransactions.Add(new PointTransaction
            {
                UserId = order.UserId,
                Order = order,
                Type = PointTypes.Earn,
                Points = points
            });
        }

        public async Task ReverseForOrderAsync(Order order)
        {
            if (order.PointsEarned <= 0) return;

            var account = await GetOrCreateAccountAsync(order.UserId);
            int taken = Math.Min(order.PointsEarned, account.PointsBalance);
            account.PointsBalance -= taken;
            account.UpdatedAt = DateTime.UtcNow;

            _context.PointTransactions.Add(new PointTransaction
            {
                UserId = order.UserId,
                OrderId = order.Id,
                Type = PointTypes.Reversal,
                Points = -taken
            });
        }
    }
}
