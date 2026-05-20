using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.API;
using TaskManager.Infrastructure.Data;

namespace TaskManager.IntegrationTests.Infrastructure
{
    public class TaskManagerFactory : WebApplicationFactory<Startup>
    {
        private readonly string _dbName = $"TaskManagerTest_{Guid.NewGuid():N}";

        public new HttpClient CreateClient() =>
            CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "IntegrationTestSecretKey_Min32Chars_OK!!!!"
                });
            });

            builder.ConfigureTestServices(services =>
            {
                ReplaceDatabase(services);
                ReplaceRedis(services);
                RelaxRateLimiting(services);
            });
        }

        private void ReplaceDatabase(IServiceCollection services)
        {
            var toRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType == typeof(AppDbContext) ||
                    (d.ImplementationType != null &&
                     d.ImplementationType.FullName != null &&
                     d.ImplementationType.FullName.StartsWith("Microsoft.EntityFrameworkCore.Internal.DbContextPool")))
                .ToList();
            foreach (var d in toRemove)
                services.Remove(d);

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(_dbName)
                .Options;
            services.AddSingleton(options);
            services.AddScoped<AppDbContext>();
        }

        private static void ReplaceRedis(IServiceCollection services)
        {
            var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IDistributedCache));
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddDistributedMemoryCache();
        }

        private static void RelaxRateLimiting(IServiceCollection services)
        {
            services.Configure<IpRateLimitOptions>(opt =>
            {
                opt.EnableEndpointRateLimiting = false;
                opt.DisableRateLimitHeaders = true;
                opt.GeneralRules = new List<RateLimitRule>();
            });
        }
    }
}
