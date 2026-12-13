using System;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManager.Application.DTOs;
using TaskManager.Application.Services;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Interfaces;
using Xunit;

namespace TaskManager.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRefreshTokenRepository> _refreshTokenRepositoryMock;
        private readonly Mock<ILogger<AuthService>> _loggerMock;
        private readonly IConfiguration _configuration;
        private readonly AuthService _service;

        public AuthServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _refreshTokenRepositoryMock = new Mock<IRefreshTokenRepository>();
            _loggerMock = new Mock<ILogger<AuthService>>();

            _refreshTokenRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<RefreshToken>()))
                .ReturnsAsync((RefreshToken t) => t);

            var configData = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestSuperSecretKeyForUnitTests_MustBe32CharsMin!!",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:RefreshTokenInactivityMinutes"] = "15",
                ["Jwt:RefreshTokenAbsoluteExpiryDays"] = "7"
            };

            _configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(configData)
                .Build();

            _service = new AuthService(
                _userRepositoryMock.Object,
                _refreshTokenRepositoryMock.Object,
                _configuration,
                _loggerMock.Object);
        }

        // Login

        [Fact]
        public async Task LoginAsync_WithValidCredentials_ShouldReturnToken()
        {
            const string password = "mypassword";
            var hash = BCrypt.Net.BCrypt.HashPassword(password);
            var user = new User("testuser", hash);

            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("testuser"))
                .ReturnsAsync(user);

            var result = await _service.LoginAsync(new LoginDto
            {
                Username = "testuser",
                Password = password
            });

            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.Token));
            Assert.Equal("testuser", result.Username);
        }

        [Fact]
        public async Task LoginAsync_WithInvalidPassword_ShouldReturnNull()
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("correctpassword");
            var user = new User("testuser", hash);

            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("testuser"))
                .ReturnsAsync(user);

            var result = await _service.LoginAsync(new LoginDto
            {
                Username = "testuser",
                Password = "wrongpassword"
            });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_WithNonExistentUser_ShouldReturnNull()
        {
            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync((User?)null);

            var result = await _service.LoginAsync(new LoginDto
            {
                Username = "nobody",
                Password = "anypass"
            });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_ShouldStoreOnlyTheRefreshTokenHash()
        {
            RefreshToken? stored = null;
            _refreshTokenRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<RefreshToken>()))
                .Callback<RefreshToken>(t => stored = t)
                .ReturnsAsync((RefreshToken t) => t);
            _userRepositoryMock
                .Setup(r => r.GetByUsernameAsync("testuser"))
                .ReturnsAsync(new User("testuser", BCrypt.Net.BCrypt.HashPassword("mypassword")));

            var result = await _service.LoginAsync(new LoginDto { Username = "testuser", Password = "mypassword" });

            var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(result.RefreshToken)));
            Assert.Equal(expected, stored!.TokenHash);
        }

        // Register

        [Fact]
        public async Task RegisterAsync_ShouldCreateUserAndReturnToken()
        {
            _userRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<User>()))
                .ReturnsAsync((User u) => u);

            var result = await _service.RegisterAsync(new RegisterDto
            {
                Username = "newuser",
                Password = "securepassword"
            });

            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.Token));
            Assert.Equal("newuser", result.Username);
            _userRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_ShouldHashPassword()
        {
            User? capturedUser = null;

            _userRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<User>()))
                .Callback<User>(u => capturedUser = u)
                .ReturnsAsync((User u) => u);

            await _service.RegisterAsync(new RegisterDto
            {
                Username = "user",
                Password = "plaintext"
            });

            Assert.NotNull(capturedUser);
            Assert.NotEqual("plaintext", capturedUser!.PasswordHash);
            Assert.True(BCrypt.Net.BCrypt.Verify("plaintext", capturedUser.PasswordHash));
        }
    }
}
