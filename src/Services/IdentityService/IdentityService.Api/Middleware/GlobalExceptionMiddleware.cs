using BuildingBlocks.Common;
using IdentityService.Api.Exceptions;

namespace IdentityService.Api.Middleware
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
            catch (EmailAlreadyRegisteredException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch (InvalidCredentialsException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status401Unauthorized, ex.Message);
            }
            catch (InvalidRefreshTokenException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status401Unauthorized, ex.Message);
            }
            catch (UserNotFoundException ex)
            {
                await WriteErrorResponse(context, StatusCodes.Status401Unauthorized, ex.Message);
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
