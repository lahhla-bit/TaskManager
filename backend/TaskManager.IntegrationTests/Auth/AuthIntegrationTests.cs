using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;
using TaskManager.IntegrationTests.Infrastructure;
using Xunit;

namespace TaskManager.IntegrationTests.Auth
{
    [Xunit.Collection("IntegrationTests")]
    public class AuthIntegrationTests
    {
        private readonly TaskManagerFactory _factory;

        public AuthIntegrationTests(TaskManagerFactory factory) => _factory = factory;

        [Fact]
        public async Task Register_NovoUsuario_Retorna201ComParDeTokens()
        {
            var client = _factory.CreateClient();
            var username = $"user_{Guid.NewGuid():N}";

            var response = await client.PostJsonAsync("/api/auth/register", new
            {
                Username = username,
                Password = "password123"
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var body = await response.ReadJsonAsync<AuthResponseDto>();
            Assert.Equal(username, body.Username);
            Assert.False(string.IsNullOrEmpty(body.Token));
            Assert.False(string.IsNullOrEmpty(body.RefreshToken));
        }

        [Fact]
        public async Task Register_UsernameJaExistente_Retorna409()
        {
            var client = _factory.CreateClient();
            var username = $"dup_{Guid.NewGuid():N}";

            await TestHelpers.RegisterAsync(client, username);

            var response = await client.PostJsonAsync("/api/auth/register", new
            {
                Username = username,
                Password = "outrasenha123"
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Register_MesmoUsernameSimultaneamente_CriaApenasUm()
        {
            var client = _factory.CreateClient();
            var credentials = new { Username = $"race_{Guid.NewGuid():N}", Password = "password123" };

            var responses = await Task.WhenAll(
                Enumerable.Range(0, 5).Select(_ => client.PostJsonAsync("/api/auth/register", credentials)));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        }

        [Fact]
        public async Task Login_CredenciaisValidas_Retorna200ComParDeTokens()
        {
            var client = _factory.CreateClient();
            var username = $"login_{Guid.NewGuid():N}";
            await TestHelpers.RegisterAsync(client, username, "minhasenha");

            var response = await client.PostJsonAsync("/api/auth/login", new
            {
                Username = username,
                Password = "minhasenha"
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.ReadJsonAsync<AuthResponseDto>();
            Assert.Equal(username, body.Username);
            Assert.False(string.IsNullOrEmpty(body.Token));
            Assert.False(string.IsNullOrEmpty(body.RefreshToken));
        }

        [Fact]
        public async Task Login_SenhaErrada_Retorna401()
        {
            var client = _factory.CreateClient();
            var username = $"wrongpw_{Guid.NewGuid():N}";
            await TestHelpers.RegisterAsync(client, username, "senhaCorreta");

            var response = await client.PostJsonAsync("/api/auth/login", new
            {
                Username = username,
                Password = "senhaErrada"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_UsuarioInexistente_RespondeIgualASenhaErrada()
        {
            var client = _factory.CreateClient();
            var username = $"existe_{Guid.NewGuid():N}";
            await TestHelpers.RegisterAsync(client, username);
            var senhaErrada = await client.PostJsonAsync("/api/auth/login", new { Username = username, Password = "errada" });

            var response = await client.PostJsonAsync("/api/auth/login", new
            {
                Username = $"ghost_{Guid.NewGuid():N}",
                Password = "qualquersenha"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(await senhaErrada.Content.ReadAsStringAsync(), await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task AcessarEndpointProtegido_SemToken_Retorna401()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync("/api/tasks");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task AcessarEndpointProtegido_TokenInvalido_Retorna401()
        {
            var client = _factory.CreateClient();
            client.WithAuth("token.invalido.qualquer");

            var response = await client.GetAsync("/api/tasks");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
