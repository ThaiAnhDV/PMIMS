using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PianoBeauty.Domain.Entities;
using PianoBeauty.Infrastructure.Persistence;
using PianoBeauty.Infrastructure.Persistence.Repositories;

namespace PianoBeauty.Infrastructure.IntegrationTests;

/// <summary>
/// Integration tests for <see cref="RepairOrderRepository.UpdateAndRecalculateCostAsync"/>
/// (KAN-32 §4). These tests MUST run against a real MySQL container because
/// the repository uses <c>Database.CreateExecutionStrategy()</c> + explicit
/// transactions, which InMemory does not support.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
public sealed class RepairOrderRepositoryTests
{
    private readonly MySqlContainerFixture _fixture;

    public RepairOrderRepositoryTests(MySqlContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task UpdateAndRecalculate_AddsPurchasePricePlusCompletedPartsCost()
    {
        if (!_fixture.IsDockerAvailable)
        {
            // Docker Desktop not running — skip rather than fail.
            return;
        }

        await _fixture.MigrateAsync();
        await using var context = _fixture.CreateContext();
        await SeedScenarioAsync(context);

        var order = await context.RepairOrders
            .Include(o => o.Instrument)
            .SingleAsync(o => o.Status == "COMPLETED");

        var repository = new RepairOrderRepository(context);

        // Recalculate and persist.
        order.Notes = "Updated after recalc test";
        await repository.UpdateAndRecalculateCostAsync(order, CancellationToken.None);

        // Read back from a fresh context to ensure the transaction really committed.
        await using var verifyContext = _fixture.CreateContext();
        var instrument = await verifyContext.Instruments
            .AsNoTracking()
            .SingleAsync(i => i.InstrumentId == order.InstrumentId);

        // PurchasePrice was seeded at 10_000_000. One COMPLETED order with parts 500,000.
        instrument.CurrentCostPrice.Should().Be(10_500_000m);
    }

    [Fact]
    public async Task UpdateAndRecalculate_IgnoresPartsFromPendingOrders()
    {
        if (!_fixture.IsDockerAvailable)
        {
            return;
        }

        await _fixture.MigrateAsync();
        await using var context = _fixture.CreateContext();
        await SeedScenarioAsync(context);

        var pendingOrder = await context.RepairOrders
            .SingleAsync(o => o.Status == "PENDING");

        var repository = new RepairOrderRepository(context);
        await repository.UpdateAndRecalculateCostAsync(pendingOrder, CancellationToken.None);

        await using var verifyContext = _fixture.CreateContext();
        var instrument = await verifyContext.Instruments
            .AsNoTracking()
            .SingleAsync(i => i.InstrumentId == pendingOrder.InstrumentId);

        // The completed order contributes 500,000; the pending order must not add another 500,000.
        instrument.CurrentCostPrice.Should().Be(10_500_000m);
    }

    // ---------- helpers ----------

    private static async Task SeedScenarioAsync(PianoBeautyDbContext context)
    {
        // Idempotent: clear the test scenario so the test is repeatable.
        await context.Database.ExecuteSqlRawAsync("DELETE FROM RepairParts");
        await context.Database.ExecuteSqlRawAsync("DELETE FROM RepairDetails");
        await context.Database.ExecuteSqlRawAsync("DELETE FROM RepairOrders");
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Instruments");

        if (!await context.InstrumentModels.AnyAsync(model => model.ModelId == 1))
        {
            context.InstrumentModels.Add(new InstrumentModel
            {
                ModelId = 1,
                ModelName = "Repair test piano",
                Brand = new Brand { BrandId = 1, BrandName = "Repair test brand", IsActive = true },
                InstrumentType = new InstrumentType { InstrumentTypeId = 1, TypeName = "Repair test type", IsActive = true },
                IsActive = true
            });
        }
        if (!await context.Users.AnyAsync(user => user.UserId == 1))
        {
            context.Users.Add(new User
            {
                UserId = 1,
                Username = "repair-test-technician",
                FullName = "Repair test technician",
                PasswordHash = "unused-test-password",
                IsActive = true,
                Role = new Role { RoleCode = "REPAIR_TECHNICIAN", RoleName = "Repair test technician" }
            });
        }
        foreach (var entry in context.ChangeTracker.Entries().Where(entry => entry.State == EntityState.Added))
        {
            foreach (var property in entry.Properties.Where(property => property.Metadata.ClrType == typeof(DateTime)))
            {
                if (property.CurrentValue is DateTime value && value == default)
                    property.CurrentValue = DateTime.UtcNow;
            }
        }
        await context.SaveChangesAsync();

        var instrument = new Instrument
        {
            InventoryNumber = "INV-TEST-001",
            InstrumentTypeId = 1,
            ModelId = 1,
            Condition = "USED",
            PurchasePrice = 10_000_000m,
            CurrentCostPrice = 10_000_000m,
            Status = "AVAILABLE"
        };
        await context.Instruments.AddAsync(instrument);
        await context.SaveChangesAsync();

        var completedOrder = new RepairOrder
        {
            InstrumentId = instrument.InstrumentId,
            TechnicianId = 1,
            Status = "COMPLETED",
            StartDate = DateTime.UtcNow.AddDays(-1),
            CompletionDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var pendingOrder = new RepairOrder
        {
            InstrumentId = instrument.InstrumentId,
            TechnicianId = 1,
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await context.RepairOrders.AddRangeAsync(completedOrder, pendingOrder);
        await context.SaveChangesAsync();

        var completedDetail = new RepairDetail
        {
            RepairOrderId = completedOrder.RepairOrderId,
            Description = "Replace hammer felt",
            Status = "COMPLETED",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var pendingDetail = new RepairDetail
        {
            RepairOrderId = pendingOrder.RepairOrderId,
            Description = "Inspect pedal mechanism",
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await context.RepairDetails.AddRangeAsync(completedDetail, pendingDetail);
        await context.SaveChangesAsync();

        await context.RepairParts.AddRangeAsync(
            new RepairPart
            {
                RepairDetailId = completedDetail.RepairDetailId,
                PartName = "Hammer felt set",
                Quantity = 1m,
                UnitCost = 500_000m,
                TotalCost = 500_000m,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new RepairPart
            {
                RepairDetailId = pendingDetail.RepairDetailId,
                PartName = "Pedal spring",
                Quantity = 1m,
                UnitCost = 500_000m,
                TotalCost = 500_000m,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
    }
}
