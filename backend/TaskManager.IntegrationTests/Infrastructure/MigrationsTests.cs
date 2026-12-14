using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Data;
using Xunit;

namespace TaskManager.IntegrationTests.Infrastructure
{
    [Collection("IntegrationTests")]
    public class MigrationsTests
    {
        private readonly TaskManagerFactory _factory;

        public MigrationsTests(TaskManagerFactory factory) => _factory = factory;

        [Fact]
        public void TodasAsMigrations_SaoDescobertasPeloEf()
        {
            using var context = CreateContext();

            var declaradas = typeof(AppDbContext).Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(typeof(Migration)))
                .Select(t => t.Name)
                .OrderBy(n => n);
            var descobertas = context.Database.GetMigrations()
                .Select(id => id.Substring(id.IndexOf('_') + 1))
                .OrderBy(n => n);

            Assert.Equal(declaradas, descobertas);
        }

        [Fact]
        public void Modelo_NaoTemAlteracoesSemMigration()
        {
            using var context = CreateContext();

            Assert.False(context.Database.HasPendingModelChanges());
        }

        [Fact]
        public async Task HashRefreshTokens_PreservaAsSessoesExistentes()
        {
            await using var context = CreateContext($"migration_{Guid.NewGuid():N}");
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("AddCreatedByToTask");

            var user = new User("legado", "hash");
            context.Users.Add(user);
            await context.SaveChangesAsync();
            var tokens = new[] { "token-a", "token-b" };
            foreach (var token in tokens)
            {
                await context.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO refresh_tokens (id, token, user_id, expires_at, last_used_at, is_revoked, created_at)
                    VALUES ({Guid.NewGuid()}, {token}, {user.Id}, now(), now(), false, now())
                    """);
            }

            await migrator.MigrateAsync();

            var hashes = await context.RefreshTokens.Select(t => t.TokenHash).ToListAsync();
            Assert.Equal(tokens.Select(Sha256).Order(), hashes.Order());
        }

        private AppDbContext CreateContext(string? database = null)
        {
            var connection = new NpgsqlConnectionStringBuilder(_factory.PostgresConnectionString);
            if (database != null)
                connection.Database = database;

            return new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection.ConnectionString).Options);
        }

        private static string Sha256(string value) =>
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
