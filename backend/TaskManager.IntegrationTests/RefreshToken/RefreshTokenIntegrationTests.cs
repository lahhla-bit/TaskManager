using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;
using TaskManager.IntegrationTests.Infrastructure;
using Xunit;

namespace TaskManager.IntegrationTests.RefreshToken
{
    [Xunit.Collection("IntegrationTests")]
    public class RefreshTokenIntegrationTests
    {
        private readonly TaskManagerFactory _factory;

        public RefreshTokenIntegrationTests(TaskManagerFactory factory) => _factory = factory;

        [Fact]
        public async Task Refresh_TokenValido_Retorna200ComNovoParDeTokens()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"rf_{Guid.NewGuid():N}");

            var response = await client.PostJsonAsync("/api/auth/refresh", new
            {
                RefreshToken = auth.RefreshToken
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.ReadJsonAsync<AuthResponseDto>();
            Assert.False(string.IsNullOrEmpty(body.Token));
            Assert.False(string.IsNullOrEmpty(body.RefreshToken));
            Assert.NotEqual(auth.RefreshToken, body.RefreshToken);
        }

        [Fact]
        public async Task Refresh_TokenAntigoAposRotacao_Retorna401()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"rot_{Guid.NewGuid():N}");
            var originalRefreshToken = auth.RefreshToken;

            var refreshResponse = await client.PostJsonAsync("/api/auth/refresh", new
            {
                RefreshToken = originalRefreshToken
            });
            refreshResponse.EnsureSuccessStatusCode();

            var replayResponse = await client.PostJsonAsync("/api/auth/refresh", new
            {
                RefreshToken = originalRefreshToken
            });

            Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        }

        [Fact]
        public async Task Refresh_MesmoTokenSimultaneamente_RenovaApenasUmaVez()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"race_{Guid.NewGuid():N}");

            var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
                client.PostJsonAsync("/api/auth/refresh", new { RefreshToken = auth.RefreshToken })));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized));
        }

        [Fact]
        public async Task Revoke_TokenValido_Retorna204_EntaoRefreshRetorna401()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"rvk_{Guid.NewGuid():N}");

            var revokeResponse = await client.PostJsonAsync("/api/auth/revoke", new
            {
                RefreshToken = auth.RefreshToken
            });
            Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

            var refreshResponse = await client.PostJsonAsync("/api/auth/refresh", new
            {
                RefreshToken = auth.RefreshToken
            });
            Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        }

        [Fact]
        public async Task Revoke_TokenInexistente_Retorna400()
        {
            var client = _factory.CreateClient();

            var response = await client.PostJsonAsync("/api/auth/revoke", new
            {
                RefreshToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
