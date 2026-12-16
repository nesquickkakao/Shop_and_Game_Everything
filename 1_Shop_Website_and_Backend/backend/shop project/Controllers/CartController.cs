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
    public class CartController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IOrderService _orders;

        public CartController(AppDbContext context, IOrderService orders)
        {
            _context = context;
            _orders = orders;
        }

        private async Task<Cart> GetOrCreateCartAsync(int userId)
        {
            var cart = await _context.Carts
                .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p!.Images)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }
            return cart;
        }

        private async Task<CartDto> ToDtoAsync(Cart cart, int userId)
        {
            decimal balance = await _context.Users.Where(u => u.Id == userId)
                .Select(u => u.Balance).FirstOrDefaultAsync();

            return new CartDto
            {
                CartId = cart.Id,
                UserBalance = balance,
                RequiresCard = cart.Items.Any(i => i.Product?.Type == ProductTypes.GamePoints),
                Items = cart.Items.Select(i => new CartItemDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "",
                    UnitPrice = i.Product?.Price ?? 0,
                    Quantity = i.Quantity,
                    AvailableStock = i.Product?.Stock ?? 0,
                    ImageUrl = i.Product == null ? null : i.Product.Images.OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                        .Select(x => ImageStore.UrlPrefix + x.FileName).FirstOrDefault()
                }).ToList()
            };
        }

        [HttpGet]
        public async Task<ActionResult<CartDto>> GetCart()
        {
            var cart = await GetOrCreateCartAsync(CurrentUserId);
            return Ok(await ToDtoAsync(cart, CurrentUserId));
        }

        [HttpPost("items")]
        public async Task<ActionResult<CartDto>> AddItem(AddCartItemDto dto)
        {
            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null || product.Status != ProductStatus.Active)
                return NotFound(new { message = "Product not found." });

            var cart = await GetOrCreateCartAsync(CurrentUserId);
            var existing = cart.Items.FirstOrDefault(i => i.ProductId == product.Id);
            int newQuantity = (existing?.Quantity ?? 0) + dto.Quantity;

            if (newQuantity > product.Stock)
                return BadRequest(new { message = $"Only {product.Stock} of '{product.Name}' in stock." });

            if (existing != null)
                existing.Quantity = newQuantity;
            else
                cart.Items.Add(new CartItem { CartId = cart.Id, ProductId = product.Id, Product = product, Quantity = dto.Quantity });

            await _context.SaveChangesAsync();
            return Ok(await ToDtoAsync(cart, CurrentUserId));
        }

        [HttpPut("items/{productId:int}/quantity")]
        public async Task<ActionResult<CartDto>> UpdateQuantity(int productId, UpdateCartItemDto dto)
        {
            var cart = await GetOrCreateCartAsync(CurrentUserId);
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item == null) return NotFound(new { message = "That product is not in your cart." });

            if (dto.Quantity > (item.Product?.Stock ?? 0))
                return BadRequest(new { message = $"Only {item.Product?.Stock ?? 0} in stock." });

            item.Quantity = dto.Quantity;
            await _context.SaveChangesAsync();
            return Ok(await ToDtoAsync(cart, CurrentUserId));
        }

        [HttpDelete("items/{productId:int}")]
        public async Task<ActionResult<CartDto>> RemoveItem(int productId)
        {
            var cart = await GetOrCreateCartAsync(CurrentUserId);
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item == null) return NotFound(new { message = "That product is not in your cart." });

            _context.CartItems.Remove(item);
            cart.Items.Remove(item);
            await _context.SaveChangesAsync();
            return Ok(await ToDtoAsync(cart, CurrentUserId));
        }

        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            var cart = await GetOrCreateCartAsync(CurrentUserId);
            _context.CartItems.RemoveRange(cart.Items);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Turns the whole cart into an order (stock, balance and points handled by OrderService).</summary>
        [HttpPost("checkout")]
        public async Task<ActionResult<OrderDto>> Checkout(CheckoutDto? dto)
        {
            var cart = await GetOrCreateCartAsync(CurrentUserId);
            if (!cart.Items.Any()) return BadRequest(new { message = "Your cart is empty." });

            var lines = cart.Items.Select(i => new OrderLine(i.ProductId, i.Quantity));
            var result = await _orders.PlaceOrderAsync(CurrentUserId, lines, dto?.ShippingAddress, dto?.RedemptionId, cart,
                new PaymentRequest(dto?.PaymentMethod, dto?.CashGiven));

            if (!result.Success) return FromError(result);
            return CreatedAtAction("GetById", "Orders", new { id = result.Value!.Id }, result.Value);
        }
    }
}
