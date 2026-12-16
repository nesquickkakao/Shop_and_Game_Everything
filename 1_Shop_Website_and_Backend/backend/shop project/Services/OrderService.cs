using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using shop_project.data;
using shop_project.DTO;
using shop_project.Models;

namespace shop_project.Services
{
    public record OrderLine(int ProductId, int Quantity);

    /// <summary>How the customer pays. Method null = Balance (the original behaviour).</summary>
    public record PaymentRequest(string? Method, decimal? CashGiven);

    public interface IOrderService
    {
        Task<ServiceResult<OrderDto>> PlaceOrderAsync(int userId, IEnumerable<OrderLine> lines,
            string? shippingAddress, int? redemptionId, Cart? cartToClear = null, PaymentRequest? payment = null);
        Task<ServiceResult<OrderDto>> UpdateStatusAsync(int orderId, string newStatus);
        Task<OrderDto?> GetByIdAsync(int orderId);
        Task<List<OrderDto>> GetForUserAsync(int userId);
        Task<List<OrderDto>> GetAllAsync();
    }

    /// <summary>
    /// The single place where an order is created or changes state, so the cart checkout and the
    /// direct "POST /api/orders" endpoint behave identically.
    /// </summary>
    public class OrderService : IOrderService
    {
        private const long MaxCoinsPerOrder = 100_000_000;

        private readonly AppDbContext _context;
        private readonly ILoyaltyService _loyalty;
        private readonly int _coinsPerTenDollars;

        public OrderService(AppDbContext context, ILoyaltyService loyalty, IConfiguration config)
        {
            _context = context;
            _loyalty = loyalty;
            _coinsPerTenDollars = Math.Max(0, config.GetValue("Game:CoinsPerTenDollars", 5));
        }

        private static readonly Expression<Func<Order, OrderDto>> ToDto = o => new OrderDto
        {
            Id = o.Id,
            UserId = o.UserId,
            UserFullName = o.User != null ? o.User.FullName : "",
            OrderDate = o.OrderDate,
            TotalAmount = o.TotalAmount,
            DiscountAmount = o.DiscountAmount,
            Status = o.Status,
            PointsEarned = o.PointsEarned,
            PointsUsed = o.PointsUsed,
            ShippingAddress = o.ShippingAddress,
            PaymentMethod = o.PaymentMethod,
            CashGiven = o.CashGiven,
            ChangeDue = o.ChangeDue,
            CardBrand = o.CardBrand,
            CardLast4 = o.CardLast4,
            CoinsGranted = o.CoinsGranted,
            GamePointsGranted = o.GamePointsGranted,
            GamePointsOnly = o.Items.Any() && o.Items.All(i => i.Product != null && i.Product.Type == ProductTypes.GamePoints),
            Items = o.Items.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.Product != null ? i.Product.Name : "",
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        public Task<OrderDto?> GetByIdAsync(int orderId) =>
            _context.Orders.AsNoTracking().Where(o => o.Id == orderId).Select(ToDto).FirstOrDefaultAsync();

        public Task<List<OrderDto>> GetForUserAsync(int userId) =>
            _context.Orders.AsNoTracking().Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate).Select(ToDto).ToListAsync();

        public Task<List<OrderDto>> GetAllAsync() =>
            _context.Orders.AsNoTracking().OrderByDescending(o => o.OrderDate).Select(ToDto).ToListAsync();

        public async Task<ServiceResult<OrderDto>> PlaceOrderAsync(int userId, IEnumerable<OrderLine> lines,
            string? shippingAddress, int? redemptionId, Cart? cartToClear = null, PaymentRequest? payment = null)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return ServiceResult<OrderDto>.Fail(404, "User not found.");

            var merged = lines.GroupBy(l => l.ProductId)
                .Select(g => new OrderLine(g.Key, g.Sum(x => x.Quantity))).ToList();
            if (merged.Count == 0) return ServiceResult<OrderDto>.Fail(400, "Your order is empty.");

            var ids = merged.Select(l => l.ProductId).ToList();
            var products = await _context.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

            var problems = new List<string>();
            foreach (var line in merged)
            {
                if (!products.TryGetValue(line.ProductId, out var p) || p.Status != ProductStatus.Active)
                    problems.Add($"Product #{line.ProductId} is not available.");
                else if (p.Type == ProductTypes.GameCurrency)
                    problems.Add($"'{p.Name}' cannot be bought on its own. Coins are a bonus you earn when you buy our other products.");
                else if (p.Stock < line.Quantity)
                    problems.Add($"'{p.Name}' only has {p.Stock} left, but {line.Quantity} requested.");
            }
            if (problems.Count > 0)
                return ServiceResult<OrderDto>.Fail(400, "Some items are unavailable.", problems);

            decimal itemsTotal = merged.Sum(l => products[l.ProductId].Price * l.Quantity);

            RewardRedemption? redemption = null;
            decimal discount = 0;
            if (redemptionId != null)
            {
                redemption = await _context.RewardRedemptions.Include(r => r.Reward)
                    .FirstOrDefaultAsync(r => r.Id == redemptionId && r.UserId == userId
                                              && r.Status == RedemptionStatus.Active);
                if (redemption == null)
                    return ServiceResult<OrderDto>.Fail(400, "That reward is not available to you.");
                if (redemption.Reward!.RewardType == RewardTypes.Discount)
                    discount = Math.Min(redemption.Reward.Value, itemsTotal);
            }

            decimal payable = itemsTotal - discount;

            long coins = (long)Math.Floor(payable / 10m) * _coinsPerTenDollars;

            long gamePoints = merged.Sum(l => products[l.ProductId].Type == ProductTypes.GamePoints ? (long)products[l.ProductId].GamePointsAmount * l.Quantity : 0L);
            if (gamePoints > MaxCoinsPerOrder || user.GamePoints + gamePoints > int.MaxValue)
                return ServiceResult<OrderDto>.Fail(400, "That is too many game points for one order.");
            if (coins > MaxCoinsPerOrder || user.CoinBalance + coins > int.MaxValue)
                return ServiceResult<OrderDto>.Fail(400, "That is too many coins for one order.");

            string method = payment?.Method ?? PaymentMethods.Balance;

            if (gamePoints > 0 && method != PaymentMethods.Card)
                return ServiceResult<OrderDto>.Fail(400, "Game points can only be bought by card. Choose card at checkout.", code: "CARD_ONLY");
            decimal? cashGiven = null, changeDue = null;
            string? cardBrand = null, cardLast4 = null;
            switch (method)
            {
                case PaymentMethods.Balance:
                    if (user.Balance < payable)
                        return ServiceResult<OrderDto>.Fail(400,
                            $"Insufficient balance. Order total is {payable:0.00}, your balance is {user.Balance:0.00}.");
                    break;

                case PaymentMethods.Cash:
                    if (payment?.CashGiven == null)
                        return ServiceResult<OrderDto>.Fail(400, "Enter how much cash you will pay with.", code: "CASH_REQUIRED");
                    cashGiven = Math.Round(payment.CashGiven.Value, 2);
                    if (cashGiven < payable)
                        return ServiceResult<OrderDto>.Fail(400,
                            $"The cash amount ({cashGiven:0.00}) is less than the total ({payable:0.00}).", code: "CASH_TOO_LOW");
                    changeDue = cashGiven - payable;
                    break;

                case PaymentMethods.Card:
                    var card = await _context.SavedCards.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId);
                    if (card == null)
                        return ServiceResult<OrderDto>.Fail(400,
                            "You need to add a card to your account before you can pay by card.", code: "CARD_REQUIRED");
                    var now = DateTime.UtcNow;
                    if (card.ExpYear < now.Year || (card.ExpYear == now.Year && card.ExpMonth < now.Month))
                        return ServiceResult<OrderDto>.Fail(400,
                            $"Your {card.Brand} card ending {card.Last4} has expired. Please add a new card.", code: "CARD_EXPIRED");
                    cardBrand = card.Brand;
                    cardLast4 = card.Last4;
                    if (user.Balance < payable)
                        return ServiceResult<OrderDto>.Fail(400,
                            $"Your balance is {user.Balance:0.00} but the order is {payable:0.00}. Top up your balance to pay by card.", code: "BALANCE_TOO_LOW");
                    break;

                default:
                    return ServiceResult<OrderDto>.Fail(400, "Unknown payment method.");
            }

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                Status = merged.All(l => products[l.ProductId].Type == ProductTypes.GamePoints) ? OrderStatus.Delivered : OrderStatus.Paid,
                TotalAmount = payable,
                DiscountAmount = discount,
                ShippingAddress = shippingAddress,
                PaymentMethod = method,
                CashGiven = cashGiven,
                ChangeDue = changeDue,
                CardBrand = cardBrand,
                CardLast4 = cardLast4,
                CoinsGranted = (int)coins,
                GamePointsGranted = (int)gamePoints
            };

            foreach (var line in merged)
            {
                var p = products[line.ProductId];
                p.Stock -= line.Quantity;
                order.Items.Add(new OrderItem { ProductId = p.Id, Quantity = line.Quantity, UnitPrice = p.Price });
            }

            if (method == PaymentMethods.Balance || method == PaymentMethods.Card) user.Balance -= payable;
            if (coins > 0) user.CoinBalance += (int)coins;
            if (gamePoints > 0) user.GamePoints += (int)gamePoints;

            if (redemption != null)
            {
                redemption.Status = RedemptionStatus.Used;
                order.RewardRedemption = redemption;
                order.PointsUsed = redemption.PointsSpent;
            }

            await _loyalty.EarnForOrderAsync(order);

            _context.Orders.Add(order);
            if (cartToClear != null) _context.CartItems.RemoveRange(cartToClear.Items);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<OrderDto>.Fail(409,
                    "Stock or balance changed while placing the order. Please try again.");
            }

            return ServiceResult<OrderDto>.Ok((await GetByIdAsync(order.Id))!);
        }

        public async Task<ServiceResult<OrderDto>> UpdateStatusAsync(int orderId, string newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.Items).Include(o => o.User).Include(o => o.RewardRedemption)
                .FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null) return ServiceResult<OrderDto>.Fail(404, "Order not found.");

            bool allowed = (order.Status, newStatus) switch
            {
                (OrderStatus.Paid, OrderStatus.Shipped) => true,
                (OrderStatus.Shipped, OrderStatus.Delivered) => true,
                (OrderStatus.Pending, OrderStatus.Cancelled) => true,
                (OrderStatus.Paid, OrderStatus.Cancelled) => true,
                _ => false
            };
            if (!allowed)
                return ServiceResult<OrderDto>.Fail(400, $"An order that is {order.Status} cannot become {newStatus}.");

            if (newStatus == OrderStatus.Cancelled)
            {
                var productIds = order.Items.Select(i => i.ProductId).ToList();
                var products = await _context.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
                foreach (var item in order.Items)
                    products.First(p => p.Id == item.ProductId).Stock += item.Quantity;

                if (order.Status == OrderStatus.Paid && order.User != null && (order.PaymentMethod == PaymentMethods.Balance || order.PaymentMethod == PaymentMethods.Card))
                    order.User.Balance += order.TotalAmount;

                if (order.CoinsGranted > 0 && order.User != null)
                    order.User.CoinBalance -= Math.Min(order.CoinsGranted, order.User.CoinBalance);

                if (order.GamePointsGranted > 0 && order.User != null)
                    order.User.GamePoints -= Math.Min(order.GamePointsGranted, order.User.GamePoints);

                await _loyalty.ReverseForOrderAsync(order);

                if (order.RewardRedemption != null)
                    order.RewardRedemption.Status = RedemptionStatus.Active;
            }

            order.Status = newStatus;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult<OrderDto>.Fail(409, "The order was changed by someone else. Please retry.");
            }

            return ServiceResult<OrderDto>.Ok((await GetByIdAsync(order.Id))!);
        }
    }
}
