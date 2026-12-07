using IdentityService.Api.Data;
using IdentityService.Api.Domain;
using IdentityService.Api.DTOs;
using IdentityService.Api.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Services
{
    public class AuthAppService
    {
        private readonly IdentityDbContext _dbContext;
        private readonly JwtTokenGenerator _tokenGenerator;
        private readonly PasswordHasher<User> _passwordHasher = new();
        private readonly ILogger<AuthAppService> _logger;

        public AuthAppService(IdentityDbContext dbContext, JwtTokenGenerator tokenGenerator, ILogger<AuthAppService> logger)
        {
            _dbContext = dbContext;
            _tokenGenerator = tokenGenerator;
            _logger = logger;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            var exists = await _dbContext.Users.AnyAsync(u => u.Email == request.Email);
            if (exists)
            {
                throw new EmailAlreadyRegisteredException($"Email {request.Email} sudah terdaftar.");
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = request.Email,
                Role = "Customer", // Role lain (mis. Admin) untuk PART ini di-set manual lewat database.
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            _dbContext.Users.Add(user);

            var response = IssueTokens(user);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("User {UserId} registered", user.Id);
            return response;
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email)
                ?? throw new InvalidCredentialsException("Email atau password salah.");

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                throw new InvalidCredentialsException("Email atau password salah.");
            }

            var response = IssueTokens(user);
            await _dbContext.SaveChangesAsync();

            return response;
        }

        public async Task<AuthResponse> RefreshAsync(string refreshToken)
        {
            var existingToken = await _dbContext.RefreshTokens
                .Include(rt => rt.User)
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken)
                ?? throw new InvalidRefreshTokenException("Refresh token tidak valid.");

            if (existingToken.RevokedAt is not null || existingToken.ExpiresAt < DateTime.UtcNow)
            {
                throw new InvalidRefreshTokenException("Refresh token sudah tidak berlaku.");
            }

            // Rotasi: token lama langsung dicabut begitu dipakai, tidak bisa dipakai dua kali.
            existingToken.RevokedAt = DateTime.UtcNow;

            var response = IssueTokens(existingToken.User);
            existingToken.ReplacedByToken = response.RefreshToken;

            await _dbContext.SaveChangesAsync();
            return response;
        }

        public async Task<UserResponse> GetCurrentUserAsync(Guid userId)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new UserNotFoundException("Akun untuk token ini sudah tidak ditemukan. Silakan login ulang.");
            return new UserResponse(user.Email, user.Role);
        }

        private AuthResponse IssueTokens(User user)
        {
            var (accessToken, expiresAt) = _tokenGenerator.GenerateAccessToken(user);
            var refreshTokenValue = _tokenGenerator.GenerateRefreshToken();

            _dbContext.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = refreshTokenValue,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow
            });

            return new AuthResponse(accessToken, refreshTokenValue, expiresAt);
        }
    }
}
