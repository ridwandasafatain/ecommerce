using BuildingBlocks.Common;
using FluentValidation;
using InventoryService.Api.Services;
using Microsoft.AspNetCore.Mvc;
using static InventoryService.Api.DTOs.InventoryItemDTO;

namespace InventoryService.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly InventoryAppService _inventoryAppService;
        private readonly IValidator<CreateInventoryItemRequest> _createValidator;
        private readonly IValidator<ReserveStockRequest> _reserveValidator;
        private readonly IValidator<RestockRequest> _restockValidator;

        public InventoryController(
            InventoryAppService inventoryAppService,
            IValidator<CreateInventoryItemRequest> createValidator,
            IValidator<ReserveStockRequest> reserveValidator,
            IValidator<RestockRequest> restockValidator)
        {
            _inventoryAppService = inventoryAppService;
            _createValidator = createValidator;
            _reserveValidator = reserveValidator;
            _restockValidator = restockValidator;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateInventoryItemRequest request)
        {
            var validation = await _createValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var item = await _inventoryAppService.CreateAsync(request);
            return CreatedAtAction(nameof(GetByProductId), new { productId = item.ProductId },
                ApiResponse<InventoryItemResponse>.SuccessResult(item, HttpContext.TraceIdentifier));
        }

        [HttpGet("{productId:guid}")]
        public async Task<IActionResult> GetByProductId(Guid productId)
        {
            var item = await _inventoryAppService.GetByProductIdAsync(productId);
            return Ok(ApiResponse<InventoryItemResponse>.SuccessResult(item, HttpContext.TraceIdentifier));
        }

        [HttpPut("{productId:guid}/reserve")]
        public async Task<IActionResult> Reserve(Guid productId, [FromBody] ReserveStockRequest request)
        {
            var validation = await _reserveValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var item = await _inventoryAppService.ReserveStockAsync(productId, request.Quantity);
            return Ok(ApiResponse<InventoryItemResponse>.SuccessResult(item, HttpContext.TraceIdentifier));
        }

        [HttpPut("{productId:guid}/restock")]
        public async Task<IActionResult> Restock(Guid productId, [FromBody] RestockRequest request)
        {
            var validation = await _restockValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var item = await _inventoryAppService.RestockAsync(productId, request.Quantity);
            return Ok(ApiResponse<InventoryItemResponse>.SuccessResult(item, HttpContext.TraceIdentifier));
        }
    }
}
