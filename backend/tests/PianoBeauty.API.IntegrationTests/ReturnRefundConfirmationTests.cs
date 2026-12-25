using PianoBeauty.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PianoBeauty.API.Services;
using PianoBeauty.API.Controllers;
using PianoBeauty.Domain.Entities;

namespace PianoBeauty.API.IntegrationTests;

public partial class BusinessOperationsTests
{
    private static void AddRefundReceipt(PianoBeautyDbContext db, DispatchOrder dispatch)
    {
        dispatch.ReturnReceivingRecord = new ReceivingRecord
        {
            ReceivingCode = "REFUND-TEST",
            Status = "Completed",
            CreatedBy = 1
        };
        foreach (var item in dispatch.OutboundOrder.Items
            .Where(item => item.Notes?.Contains("[CUSTOMER_RETURN_RECEIVED]") == true))
        {
            db.CustomerReturns.Add(new CustomerReturn
            {
                Item = item,
                RequestKey = "refund-return-" + item.InstrumentId,
                Status = "Inspected",
                ReceivedAt = DateTime.UtcNow,
                CreatedBy = 1
            });
        }
    }

    private static async Task<IActionResult> ConfirmRefund(
        PianoBeautyDbContext db, long id, string role = "SALE_STAFF")
    {
        var dispatch = await db.DispatchOrders
            .Include(order => order.OutboundOrder).ThenInclude(order => order.Items)
            .SingleAsync(order => order.DispatchOrderId == id);
        var ids = dispatch.OutboundOrder.Items.Select(item => item.InstrumentId).ToArray();
        return await As(DispatchControllerFactory.Create(db, new Actor(1)), role)
            .ConfirmRefundItems(id, new(dispatch.Revision, ids), default);
    }

    [Theory]
    [InlineData("InspectionAssigned")]
    [InlineData("ArrivedAtWarehouse")]
    [InlineData("ReturnRequested")]
    [InlineData("Rejected")]
    public async Task SaleCannotConfirmRefundBeforeReturnInspectionIsComplete(string returnStatus)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned");
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.WorkflowData = $"[DIRECT_RETURN:{{\"status\":\"{returnStatus}\"}}:DIRECT_RETURN]";
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<ConflictObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Paid");
    }

    [Fact]
    public async Task SaleConfirmsRefundAfterInspectionWithServerRecordedActorAndTime()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned");
        var dispatch = await db.DispatchOrders.Include(row => row.OutboundOrder)
            .ThenInclude(row => row.Items).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.Items.Single().Notes = "[CUSTOMER_RETURN_RECEIVED]";
        dispatch.OutboundOrder.WorkflowData = "[DIRECT_RETURN:{\"status\":\"Completed\",\"notes\":\"Stored in warehouse\"}:DIRECT_RETURN]";
        AddRefundReceipt(db, dispatch);
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<OkObjectResult>();
        var saved = await db.DispatchOrders.AsNoTracking().Include(row => row.OutboundOrder).SingleAsync();
        saved.PaymentStatus.Should().Be("Refunded");
        var directReturn = DispatchOrderCompletionPolicy.ReadSection(saved.OutboundOrder.WorkflowData, "DIRECT_RETURN")!;
        directReturn["status"]!.ToString().Should().Be("Completed");
        directReturn["notes"]!.ToString().Should().Be("Stored in warehouse");
        var confirmation = DispatchOrderCompletionPolicy.ReadSection(saved.OutboundOrder.WorkflowData, "REFUND_CONFIRMATION")!;
        var item = confirmation["items"]!.AsArray().Single()!;
        item["refundConfirmedByUserId"]!.GetValue<long>().Should().Be(1);
        item["refundConfirmedBy"]!.ToString().Should().Be("Tech");
        var timestamp = item["refundConfirmedAt"]!.ToString();
        timestamp.Should().NotBeNullOrWhiteSpace();
        (await ConfirmRefund(db, id)).Should().BeOfType<ConflictObjectResult>();
        var repeated = await db.OutboundOrders.AsNoTracking().SingleAsync();
        DispatchOrderCompletionPolicy.ReadSection(repeated.WorkflowData, "REFUND_CONFIRMATION")!["items"]![0]!["refundConfirmedAt"]!
            .ToString().Should().Be(timestamp);
    }

    [Fact]
    public async Task TechnicianCannotConfirmRefundForCustomer()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned");
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.WorkflowData = "[DIRECT_RETURN:{\"status\":\"Completed\"}:DIRECT_RETURN]";
        await Save(db);

        (await ConfirmRefund(db, id, "REPAIR_TECHNICIAN")).Should().BeOfType<ForbidResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Paid");
    }

    [Fact]
    public async Task PartialReturnCannotBeMarkedAsFullyRefunded()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned", "New", "New");
        var dispatch = await db.DispatchOrders
            .Include(d => d.OutboundOrder)
            .ThenInclude(o => o.Items)
            .SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.Items.First().Notes = "[CUSTOMER_RETURN_RECEIVED]";
        dispatch.OutboundOrder.WorkflowData = "[DIRECT_RETURN:{\"status\":\"Completed\",\"isPartial\":true}:DIRECT_RETURN]";
        AddRefundReceipt(db, dispatch);
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<ConflictObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Paid");
    }

    [Theory]
    [InlineData("New", "Paid", false)]
    [InlineData("Repaired", "Paid", false)]
    [InlineData("Used", "Deposit", false)]
    [InlineData("Used", "Paid", true)]
    [InlineData("Repaired", "Deposit", true)]
    public async Task SaleRefundSupportsAllEligibleOriginalConditionsAndOnsiteReturns(string condition, string payment, bool onsite)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned", condition);
        var dispatch = await db.DispatchOrders
            .Include(d => d.OutboundOrder)
            .ThenInclude(o => o.Items)
            .ThenInclude(i => i.Instrument)
            .SingleAsync();
        dispatch.PaymentStatus = payment;
        dispatch.OutboundOrder.Items.Single().Notes = "[CUSTOMER_RETURN_RECEIVED]";
        // All these pianos can end up in liquidation after being sold as New/Used/Repaired.
        dispatch.OutboundOrder.Items.Single().Instrument.Condition = "Unrepairable";
        dispatch.OutboundOrder.WorkflowData = onsite
            ? "[DIRECT_RETURN:{\"status\":\"Cancelled\"}:DIRECT_RETURN]\n[ON_SITE_REPAIR:{\"status\":\"Approved\",\"repairResult\":\"Unrepairable\"}:ON_SITE_REPAIR]"
            : "[DIRECT_RETURN:{\"status\":\"Completed\"}:DIRECT_RETURN]";
        AddRefundReceipt(db, dispatch);
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<OkObjectResult>();
        var saved = await db.OutboundOrders.AsNoTracking().SingleAsync();
        var confirmation = DispatchOrderCompletionPolicy.ReadSection(saved.WorkflowData, "REFUND_CONFIRMATION");
        confirmation.Should().NotBeNull();
        confirmation!["items"]![0]!["refundConfirmedByUserId"]!.GetValue<long>().Should().Be(1);
    }

    [Theory]
    [InlineData("New", false)]
    [InlineData("Unrepairable", true)]
    public async Task SaleRefundRejectsMissingReceiptAndOriginallyLiquidatedPianos(string condition, bool receipt)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned", condition);
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.WorkflowData = "[DIRECT_RETURN:{\"status\":\"Completed\"}:DIRECT_RETURN]";
        if (receipt)
            AddRefundReceipt(db, dispatch);
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<ConflictObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Paid");
    }

    [Theory]
    [InlineData("New", "Resale")]
    [InlineData("New", "Liquidation")]
    [InlineData("Used", "Liquidation")]
    [InlineData("Repaired", "Liquidation")]
    public async Task RefundAfterInspectionPreservesTheRecordedStorageDecision(string condition, string decision)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned", condition);
        var dispatch = await db.DispatchOrders.Include(row => row.OutboundOrder)
            .ThenInclude(row => row.Items).ThenInclude(item => item.Instrument).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        var item = dispatch.OutboundOrder.Items.Single();
        item.Notes = "[CUSTOMER_RETURN_RECEIVED]";
        var storedCondition = decision == "Liquidation" ? "Unrepairable" : "Used";
        var storedStatus = decision == "Liquidation" ? "PendingDisposal" : "Available";
        item.Instrument.Condition = storedCondition;
        item.Instrument.Status = storedStatus;
        item.Instrument.LocationId = 1;
        AddRefundReceipt(db, dispatch);
        await Save(db);

        (await ConfirmRefund(db, id)).Should().BeOfType<OkObjectResult>();
        var saved = await db.Instruments.AsNoTracking().SingleAsync();
        saved.Condition.Should().Be(storedCondition);
        saved.Status.Should().Be(storedStatus);
        saved.LocationId.Should().Be(1);
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Refunded");
        (await db.CustomerReturns.SingleAsync()).ReceivedAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData("New", false)]
    [InlineData("Used", false)]
    [InlineData("Repaired", false)]
    [InlineData("New", true)]
    [InlineData("Used", true)]
    [InlineData("Repaired", true)]
    public async Task OnsiteReturnRefundUsesItsReceiptAndRejectsDuplicateConfirmation(string condition, bool ownerAlreadyRefunded)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Returned", condition);
        var dispatch = await db.DispatchOrders.Include(row => row.OutboundOrder)
            .ThenInclude(row => row.Items).ThenInclude(item => item.Instrument).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        var item = dispatch.OutboundOrder.Items.Single();
        item.Notes = "[CUSTOMER_RETURN_RECEIVED]";
        item.Instrument.Condition = "Unrepairable";
        item.Instrument.Status = "PendingDisposal";
        dispatch.OutboundOrder.WorkflowData = "[ON_SITE_REPAIR:{\"status\":\"Approved\",\"repairResult\":\"Unrepairable\"}:ON_SITE_REPAIR]";
        AddRefundReceipt(db, dispatch);
        await Save(db);

        if (ownerAlreadyRefunded)
            (await ConfirmRefund(db, id, "BUSINESS_OWNER")).Should().BeOfType<OkObjectResult>();
        var result = await ConfirmRefund(db, id);
        if (ownerAlreadyRefunded)
            result.Should().BeOfType<ConflictObjectResult>();
        else
            result.Should().BeOfType<OkObjectResult>();
        var saved = await db.DispatchOrders.AsNoTracking().Include(row => row.OutboundOrder).SingleAsync();
        saved.PaymentStatus.Should().Be("Refunded");
        var confirmation = DispatchOrderCompletionPolicy.ReadSection(saved.OutboundOrder.WorkflowData, "REFUND_CONFIRMATION")!;
        confirmation["items"]!.AsArray().Should().ContainSingle();
        (await db.ReceivingRecords.CountAsync()).Should().Be(1);
        (await db.CustomerReturns.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task AssignedTechnicianStoresUnrepairableOnsitePianoWithoutOwnerAssignment()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Delivering", "New");
        var dispatch = await db.DispatchOrders
            .Include(d => d.OutboundOrder)
            .ThenInclude(o => o.Items)
            .SingleAsync();
        var instrumentId = dispatch.OutboundOrder.Items.Single().InstrumentId;
        db.WarehouseLocations.Add(new WarehouseLocation { LocationId = 2, LocationCode = "TL-02", Zone = "Thanh lý", LocationName = "Khu thanh lý", LocationType = "INSTRUMENT", IsActive = true });
        dispatch.OutboundOrder.WorkflowData = $"[DELIVERY_INFO:{{\"customerReceivedAt\":\"{DateTime.UtcNow.AddHours(-1):O}\"}}:DELIVERY_INFO]\n"
            + $"[ON_SITE_REPAIR:{{\"status\":\"MaterialsIssued\",\"staffId\":1,\"instrumentIds\":[{instrumentId}],\"issuedParts\":[],\"stockIssued\":true,\"noPartsNeeded\":true}}:ON_SITE_REPAIR]";
        await Save(db);

        var report = $"{{\"status\":\"Approved\",\"staffId\":1,\"instrumentIds\":[{instrumentId}],"
            + $"\"repairResult\":\"Unrepairable\",\"reportNotes\":\"Cannot repair\",\"parts\":[],"
            + $"\"instrumentReports\":[{{\"instrumentId\":{instrumentId},\"repairResult\":\"Unrepairable\",\"reportNotes\":\"Cannot repair\",\"parts\":[]}}]}}";
        var technician = As(DispatchControllerFactory.Create(db, new Actor(1)), "REPAIR_TECHNICIAN");

        (await technician.Update(id, new(dispatch.Revision, OnSiteRepair: report), default)).Should().BeOfType<OkObjectResult>();
        var revision = (await db.DispatchOrders.AsNoTracking().SingleAsync()).Revision;
        (await db.ReceivingRecords.CountAsync()).Should().Be(0);
        (await technician.StoreOnSiteFailure(id, new(revision, 999), default)).Should().BeOfType<BadRequestObjectResult>();
        (await technician.StoreOnSiteFailure(id, new(revision, 2), default)).Should().BeOfType<OkResult>();
        (await technician.StoreOnSiteFailure(id, new(revision, 2), default)).Should().BeOfType<ConflictObjectResult>();

        var saved = await db.DispatchOrders
            .AsNoTracking()
            .Include(d => d.OutboundOrder)
            .ThenInclude(o => o.Items)
            .ThenInclude(i => i.Instrument)
            .SingleAsync();
        saved.Status.Should().Be("Delivering");
        saved.OutboundOrder.Items.Single().Instrument.Condition.Should().Be("Unrepairable");
        saved.OutboundOrder.Items.Single().Instrument.Status.Should().Be("PendingDisposal");
        saved.OutboundOrder.Items.Single().Instrument.LocationId.Should().Be(2);
        saved.ReturnReceivingRecordId.Should().BeNull();
        var receipt = await db.ReceivingRecords.Include(record => record.Instruments).SingleAsync();
        receipt.Instruments.Single().MaterialisedInstrumentId.Should().Be(instrumentId);
        var storedRepair = DispatchOrderCompletionPolicy.ReadSection(saved.OutboundOrder.WorkflowData, "ON_SITE_REPAIR")!;
        storedRepair["liquidationStoredAt"].Should().NotBeNull();
        storedRepair["liquidationStoredByUserId"]!.GetValue<long>().Should().Be(1);
        (await db.CustomerReturns.CountAsync()).Should().Be(1);
        (await db.InventoryTransactions.SingleAsync()).PerformedBy.Should().Be(1);
    }
}
