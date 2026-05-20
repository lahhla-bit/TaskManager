using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;

namespace TaskManager.IntegrationTests.Infrastructure
{
    internal static class TestHelpers
    {
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Registr um novo usuário e retorna o auth response (tokens + username).
        /// Lança uma exceção se o registro falhar.
        /// </summary>
        public static async Task<AuthResponseDto> RegisterAsync(
            HttpClient client,
            string username,
            string password = "password123")
        {
            var response = await client.PostJsonAsync("/api/auth/register", new { Username = username, Password = password });
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(
                    $"RegisterAsync failed: HTTP {(int)response.StatusCode} {response.StatusCode} — {body}");
            }
            return await response.ReadJsonAsync<AuthResponseDto>();
        }

        /// <summary>
        /// Seta o Bearer token ao client default requisitado pelo header.
        /// </summary>
        public static HttpClient WithAuth(this HttpClient client, string token)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        /// <summary>
        /// Serializa <paramref name="body"/> em JSON e POSTs para <paramref name="url"/>.
        /// </summary>
        public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body)
        {
            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return client.PostAsync(url, content);
        }

        /// <summary>
        /// Serializa <paramref name="body"/> em JSON e PUTs para <paramref name="url"/>.
        /// </summary>
        public static Task<HttpResponseMessage> PutJsonAsync(this HttpClient client, string url, object body)
        {
            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return client.PutAsync(url, content);
        }

        /// <summary>
        /// Serializa <paramref name="body"/> em JSON e PATCHes para <paramref name="url"/>.
        /// </summary>
        public static Task<HttpResponseMessage> PatchJsonAsync(this HttpClient client, string url, object body)
        {
            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return client.PatchAsync(url, content);
        }

        /// <summary>
        /// Deserializa o response body para <typeparamref name="T"/>.
        /// </summary>
        public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response)
        {
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json, JsonOpts)!;
        }
    }
}
