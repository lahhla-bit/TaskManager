using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using TaskManager.Infrastructure.Data;
using Xunit;

namespace TaskManager.IntegrationTests.Infrastructure
{
    public class MigrationsTests
    {
        [Fact]
        public void TodasAsMigrations_SaoDescobertasPeloEf()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql("Host=nao-conecta")
                .Options;
            using var context = new AppDbContext(options);

            var declaradas = typeof(AppDbContext).Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(typeof(Migration)))
                .Select(t => t.Name)
                .OrderBy(n => n);
            var descobertas = context.Database.GetMigrations()
                .Select(id => id.Substring(id.IndexOf('_') + 1))
                .OrderBy(n => n);

            Assert.Equal(declaradas, descobertas);
        }
    }
}
