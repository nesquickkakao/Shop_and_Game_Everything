using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using shop_project.DTO;
using shop_project.Extensions;
using shop_project.Models;
using shop_project.Services;

namespace shop_project.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    public class OrdersController : ApiControllerBase
    {
        private readonly IOrderService _orders;

        public OrdersController(IOrderService orders) => _orders = orders;

        [HttpPost]
        public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
        {
            var lines = dto.Items.Select(i => new OrderLine(i.ProductId, i.Quantity));
            var result = await _orders.PlaceOrderAsync(CurrentUserId, lines, dto.ShippingAddress, dto.RedemptionId, null,
                new PaymentRequest(dto.PaymentMethod, dto.CashGiven));

            if (!result.Success) return FromError(result);
            return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
        }

        [HttpGet("mine")]
        public async Task<ActionResult<List<OrderDto>>> GetMine() =>
            Ok(await _orders.GetForUserAsync(CurrentUserId));

        [HttpGet]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<List<OrderDto>>> GetAll() =>
            Ok(await _orders.GetAllAsync());

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDto>> GetById(int id)
        {
            var order = await _orders.GetByIdAsync(id);
            if (order == null) return NotFound();
            if (!IsSelfOrStaff(order.UserId)) return NotFound();
            return Ok(order);
        }

        [HttpPut("{id:int}/status")]
        [Authorize(Roles = Roles.Staff)]
        public async Task<ActionResult<OrderDto>> UpdateStatus(int id, UpdateOrderStatusDto dto)
        {
            var result = await _orders.UpdateStatusAsync(id, dto.Status);
            return result.Success ? Ok(result.Value) : FromError(result);
        }
    }
}
