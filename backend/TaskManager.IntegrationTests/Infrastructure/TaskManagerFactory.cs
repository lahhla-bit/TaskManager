using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.API;
using TaskManager.Infrastructure.Data;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using Xunit;

namespace TaskManager.IntegrationTests.Infrastructure
{
    public class TaskManagerFactory : WebApplicationFactory<Startup>, IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();

        public string PostgresConnectionString => _postgres.GetConnectionString();

        public async Task InitializeAsync()
        {
            await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

            using var scope = Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await DisposeAsync();
            await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
        }

        public new HttpClient CreateClient() =>
            CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });

        public Task ClearCacheAsync() => _redis.ExecAsync(new[] { "redis-cli", "FLUSHALL" });

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = PostgresConnectionString,
                    ["ConnectionStrings:Redis"] = _redis.GetConnectionString(),
                    ["Jwt:Key"] = "IntegrationTestSecretKey_Min32Chars_OK!!!!"
                }));

            builder.ConfigureTestServices(RelaxRateLimiting);
        }

        private static void RelaxRateLimiting(IServiceCollection services) =>
            services.Configure<IpRateLimitOptions>(options =>
            {
                options.EnableEndpointRateLimiting = false;
                options.DisableRateLimitHeaders = true;
                options.GeneralRules = new List<RateLimitRule>();
            });
    }
}
