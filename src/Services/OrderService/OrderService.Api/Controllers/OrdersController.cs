using BuildingBlocks.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Api.DTOs;
using OrderService.Api.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace OrderService.Api.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly OrderAppService _orderAppService;
        private readonly IValidator<CreateOrderRequest> _createValidator;

        public OrdersController(OrderAppService orderAppService, IValidator<CreateOrderRequest> createValidator)
        {
            _orderAppService = orderAppService;
            _createValidator = createValidator;
        }

        private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            var validation = await _createValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var order = await _orderAppService.CreateAsync(CurrentUserId, request);
            return CreatedAtAction(nameof(GetById), new { id = order.Id },
                ApiResponse<OrderResponse>.SuccessResult(order, HttpContext.TraceIdentifier));
        }

        [Authorize]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var order = await _orderAppService.GetByIdAsync(id);
            return Ok(ApiResponse<OrderResponse>.SuccessResult(order, HttpContext.TraceIdentifier));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetByUser([FromQuery] Guid userId)
        {
            var orders = await _orderAppService.GetByUserIdAsync(userId);
            return Ok(ApiResponse<List<OrderResponse>>.SuccessResult(orders, HttpContext.TraceIdentifier));
        }

        // Endpoint manual untuk PART ini saja — nanti transisi status sesungguhnya
        // dipicu otomatis oleh Saga (PART 10) setelah stock & payment berhasil,
        // bukan dipanggil langsung oleh client.
        [Authorize(Policy = "CanManageOrderState")]
        [HttpPut("{id:guid}/confirm")]
        public async Task<IActionResult> Confirm(Guid id)
        {
            var order = await _orderAppService.ConfirmAsync(id);
            return Ok(ApiResponse<OrderResponse>.SuccessResult(order, HttpContext.TraceIdentifier));
        }

        [Authorize(Policy = "CanManageOrderState")]
        [HttpPut("{id:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var order = await _orderAppService.CancelAsync(id);
            return Ok(ApiResponse<OrderResponse>.SuccessResult(order, HttpContext.TraceIdentifier));
        }

        [Authorize(Policy = "CanManageOrderState")]
        [HttpPut("{id:guid}/complete")]
        public async Task<IActionResult> Complete(Guid id)
        {
            var order = await _orderAppService.CompleteAsync(id);
            return Ok(ApiResponse<OrderResponse>.SuccessResult(order, HttpContext.TraceIdentifier));
        }
    }
}
