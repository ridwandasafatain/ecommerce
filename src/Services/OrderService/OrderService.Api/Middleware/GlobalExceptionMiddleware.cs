using BuildingBlocks.Common;
using OrderService.Api.Exceptions;

namespace OrderService.Api.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (NotFoundException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status404NotFound, ex.Message);
            }
            catch (InvalidOrderException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status400BadRequest, ex.Message);
            }
            catch (InvalidOrderStateException ex)
            {
                _logger.LogWarning(ex, "Invalid order state transition");
                await WriteErrorResponse(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch (OrderConflictException ex)
            {
                _logger.LogWarning(ex, "Order concurrency conflict");
                await WriteErrorResponse(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch (ProductServiceUnavailableException ex)
            {
                _logger.LogError(ex, "Product Service unavailable");
                await WriteErrorResponse(context, StatusCodes.Status503ServiceUnavailable, ex.Message);
            }
            catch (InventoryServiceUnavailableException ex)
            {
                _logger.LogError(ex, "Inventory Service unavailable");
                await WriteErrorResponse(context, StatusCodes.Status503ServiceUnavailable, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception");
                await WriteErrorResponse(context, StatusCodes.Status500InternalServerError, "Terjadi kesalahan pada server.");
            }
        }

        private static async Task WriteErrorResponse(HttpContext context, int statusCode, string message)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;
            var response = ApiResponse<object>.FailureResult(message, context.TraceIdentifier);
            await context.Response.WriteAsJsonAsync(response);
        }
    }
}
