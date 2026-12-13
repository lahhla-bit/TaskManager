using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Application.Services
{
    public class AuthService : IAuthService
    {
        private static readonly string DummyPasswordHash =
            BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;

        private int InactivityMinutes =>
            int.TryParse(_configuration["Jwt:RefreshTokenInactivityMinutes"], out var v) ? v : 15;

        private int AbsoluteExpiryDays =>
            int.TryParse(_configuration["Jwt:RefreshTokenAbsoluteExpiryDays"], out var v) ? v : 7;

        public AuthService(
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IConfiguration configuration,
            ILogger<AuthService> logger)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            _logger.LogInformation("Login attempt for user: {Username}", dto.Username);

            var user = await _userRepository.GetByUsernameAsync(dto.Username);

            var passwordMatches = BCrypt.Net.BCrypt.Verify(dto.Password, user?.PasswordHash ?? DummyPasswordHash);

            if (user is null || !passwordMatches)
            {
                _logger.LogWarning("Failed login attempt for user: {Username}", dto.Username);
                return null;
            }

            var accessToken = GenerateJwtToken(user);
            var refreshToken = await CreateRefreshTokenAsync(user.Id);

            _logger.LogInformation("User logged in successfully: {Username}", dto.Username);

            return new AuthResponseDto
            {
                Token = accessToken,
                RefreshToken = refreshToken,
                Username = user.Username
            };
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            _logger.LogInformation("Registering new user: {Username}", dto.Username);

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var user = new User(dto.Username, passwordHash);
            var created = await _userRepository.CreateAsync(user);

            var accessToken = GenerateJwtToken(created);
            var refreshToken = await CreateRefreshTokenAsync(created.Id);

            _logger.LogInformation("User registered successfully: {Username}", dto.Username);

            return new AuthResponseDto
            {
                Token = accessToken,
                RefreshToken = refreshToken,
                Username = created.Username
            };
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string token)
        {
            var stored = await _refreshTokenRepository.GetByTokenHashAsync(HashToken(token));

            if (stored is null || !stored.IsActive(InactivityMinutes))
            {
                _logger.LogWarning("Invalid or expired refresh token used");
                return null;
            }

            // Rotação: revogar o token antigo e emitir um novo par
            stored.Revoke();
            await _refreshTokenRepository.UpdateAsync(stored);

            var newAccessToken = GenerateJwtToken(stored.User);
            var newRefreshToken = await CreateRefreshTokenAsync(stored.UserId);

            _logger.LogInformation("Refresh token rotated for user: {Username}", stored.User.Username);

            return new AuthResponseDto
            {
                Token = newAccessToken,
                RefreshToken = newRefreshToken,
                Username = stored.User.Username
            };
        }

        public async Task<bool> RevokeTokenAsync(string token)
        {
            var stored = await _refreshTokenRepository.GetByTokenHashAsync(HashToken(token));

            if (stored is null || stored.IsRevoked)
                return false;

            stored.Revoke();
            await _refreshTokenRepository.UpdateAsync(stored);

            _logger.LogInformation("Refresh token revoked for user: {UserId}", stored.UserId);
            return true;
        }

        private async Task<string> CreateRefreshTokenAsync(Guid userId)
        {
            var tokenBytes = new byte[64];
            RandomNumberGenerator.Fill(tokenBytes);
            var token = Convert.ToBase64String(tokenBytes);

            var refreshToken = new RefreshToken(
                HashToken(token),
                userId,
                DateTime.UtcNow.AddDays(AbsoluteExpiryDays));

            await _refreshTokenRepository.CreateAsync(refreshToken);
            return token;
        }

        private static string HashToken(string token) =>
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private string GenerateJwtToken(User user)
        {
            var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT key not configured"));

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Username)
                }),
                Expires = DateTime.UtcNow.AddMinutes(15),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"]
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
