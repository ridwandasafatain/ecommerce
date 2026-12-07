using BuildingBlocks.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ProductService.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly ProductAppService _productAppService;
        private readonly IValidator<ProductRequest> _createValidator;
        private readonly IValidator<UpdateProductRequest> _updateValidator;
        private readonly IValidator<UpdateAverageRatingRequest> _ratingValidator;

        public ProductsController(
            ProductAppService productAppService,
            IValidator<ProductRequest> createValidator,
            IValidator<UpdateProductRequest> updateValidator,
            IValidator<UpdateAverageRatingRequest> ratingValidator)
        {
            _productAppService = productAppService;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _ratingValidator = ratingValidator;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductRequest request)
        {
            var validation = await _createValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var product = await _productAppService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = product.Id },
                ApiResponse<ProductResponse>.SuccessResult(product, HttpContext.TraceIdentifier));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var product = await _productAppService.GetByIdAsync(id);
            return Ok(ApiResponse<ProductResponse>.SuccessResult(product, HttpContext.TraceIdentifier));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? category)
        {
            var products = await _productAppService.GetAllAsync(category);
            return Ok(ApiResponse<List<ProductResponse>>.SuccessResult(products, HttpContext.TraceIdentifier));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request)
        {
            var validation = await _updateValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var product = await _productAppService.UpdateAsync(id, request);
            return Ok(ApiResponse<ProductResponse>.SuccessResult(product, HttpContext.TraceIdentifier));
        }

        [HttpPatch("{id:guid}/rating")]
        public async Task<IActionResult> UpdateRating(Guid id, [FromBody] UpdateAverageRatingRequest request)
        {
            var validation = await _ratingValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var product = await _productAppService.UpdateAverageRatingAsync(id, request.AverageRating);
            return Ok(ApiResponse<ProductResponse>.SuccessResult(product, HttpContext.TraceIdentifier));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _productAppService.DeleteAsync(id);
            return NoContent();
        }
    }
}
