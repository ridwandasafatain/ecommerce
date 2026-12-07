using BuildingBlocks.Common;
using FluentValidation;
using IdentityService.Api.DTOs;
using IdentityService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace IdentityService.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]

    public class AuthController : ControllerBase
    {
        private readonly AuthAppService _authAppService;
        private readonly IValidator<RegisterRequest> _registerValidator;
        private readonly IValidator<LoginRequest> _loginValidator;

        private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

        public AuthController(AuthAppService authAppService, IValidator<RegisterRequest> registerValidator, IValidator<LoginRequest> loginValidator)
        {
            _authAppService = authAppService;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var validation = await _registerValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var result = await _authAppService.RegisterAsync(request);
            return Ok(ApiResponse<AuthResponse>.SuccessResult(result, HttpContext.TraceIdentifier));
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var validation = await _loginValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                return BadRequest(ApiResponse<object>.FailureResult(errors, HttpContext.TraceIdentifier));
            }

            var result = await _authAppService.LoginAsync(request);
            return Ok(ApiResponse<AuthResponse>.SuccessResult(result, HttpContext.TraceIdentifier));
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
        {
            var result = await _authAppService.RefreshAsync(request.RefreshToken);
            return Ok(ApiResponse<AuthResponse>.SuccessResult(result, HttpContext.TraceIdentifier));
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var result = await _authAppService.GetCurrentUserAsync(CurrentUserId);
            return Ok(ApiResponse<UserResponse>.SuccessResult(result, HttpContext.TraceIdentifier));
        }
    }
}
