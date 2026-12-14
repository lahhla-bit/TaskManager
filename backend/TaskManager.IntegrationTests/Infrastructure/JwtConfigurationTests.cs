using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

namespace TaskManager.IntegrationTests.Infrastructure
{
    [Collection("IntegrationTests")]
    public class JwtConfigurationTests
    {
        private readonly TaskManagerFactory _factory;

        public JwtConfigurationTests(TaskManagerFactory factory) => _factory = factory;

        [Theory]
        [InlineData("")]
        [InlineData("chave-curta")]
        public void Api_SemChaveJwtValida_NaoInicia(string key)
        {
            using var factory = _factory.WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = key })));

            Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        }
    }
}
