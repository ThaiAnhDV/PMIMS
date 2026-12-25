using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;
using PianoBeauty.Infrastructure.Persistence;

namespace PianoBeauty.Infrastructure.IntegrationTests;

[Collection(MySqlContainerCollection.Name)]
public sealed class ActiveSchemaMigrationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task UpgradePreservesExistingAccountingData()
    {
        var databaseName = "upgrade_" + Guid.NewGuid().ToString("N");
        await using var admin = fixture.CreateContext();
        // Identifier consists exclusively of a fixed prefix and a generated GUID.
#pragma warning disable EF1002
        await admin.Database.ExecuteSqlRawAsync($"CREATE DATABASE `{databaseName}`");
#pragma warning restore EF1002
        var connection = new MySqlConnectionStringBuilder(fixture.ConnectionString) { Database = databaseName };
        var options = new DbContextOptionsBuilder<PianoBeautyDbContext>()
            .UseMySql(connection.ConnectionString, ServerVersion.AutoDetect(connection.ConnectionString)).Options;
        await using var db = new PianoBeautyDbContext(options);
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(3));
        await db.GetService<IMigrator>().MigrateAsync("20261014132104_AddBusinessInventoryAndAccounting");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO MoneySources (Name, Type, IsActive) VALUES ('Preserved account', 'Cash', 1)");
        await db.Database.MigrateAsync();
        (await db.MoneySources.SingleAsync()).Name.Should().Be("Preserved account");
        await db.SalarySettings.CountAsync();
        await db.PayrollEntries.CountAsync();
        await db.CashEntries.CountAsync();
        await db.StocktakeSessions.CountAsync();
        await db.StocktakeLines.CountAsync();
        await db.StockAdjustments.CountAsync();
    }

    [Fact]
    public async Task MigratedDatabaseSupportsEveryActiveAccountingAndInventoryTable()
    {
        Assert.True(fixture.IsDockerAvailable, "This migration regression test requires Docker.");

        await fixture.MigrateAsync();
        await using var db = fixture.CreateContext();
        await db.MoneySources.CountAsync();
        await db.SalarySettings.CountAsync();
        await db.PayrollEntries.CountAsync();
        await db.CashEntries.CountAsync();
        await db.StocktakeSessions.CountAsync();
        await db.StocktakeLines.CountAsync();
        await db.StockAdjustments.CountAsync();

        // A second upgrade must leave the schema usable without pending work.
        await db.Database.MigrateAsync();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }
}
