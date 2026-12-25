using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PianoBeauty.API.Controllers;
using PianoBeauty.Application.Features.Inventory.Commands;
using PianoBeauty.Application.Features.Inventory.DTOs;
using PianoBeauty.Domain.Entities;
using PianoBeauty.Infrastructure.Persistence;
using PianoBeauty.Infrastructure.Persistence.Repositories;

namespace PianoBeauty.API.IntegrationTests;

public partial class BusinessOperationsTests
{
    private static async Task<long> SeedDispatch(
        PianoBeautyDbContext db,
        string status = "PendingDispatch",
        params string[] conditions)
    {
        await Seed(db);
        var order = new OutboundOrder { WorkflowData = "[DELIVERY_INFO:{\"recipientName\":\"Customer\"}:DELIVERY_INFO]", OrderCode = "DISPATCH-FLOW", Status = status == "PendingDispatch" ? "PendingDispatch" : "Dispatched", CreatedBy = 1 };
        foreach (var condition in conditions.Length == 0 ? new[] { "New" } : conditions)
        {
            var number = order.Items.Count + 1;
            order.Items.Add(new OutboundOrderItem
            {
                FromLocationId = 1,
                WasIssued = true,
                IssuedCondition = condition,
                Status = "pass",
                SalePrice = 500,
                CostPrice = 100,
                Instrument = new Instrument
                {
                    ModelId = 1,
                    InstrumentTypeId = 1,
                    InventoryNumber = $"FLOW-{number}",
                    SerialNumber = $"SER-{number}",
                    Condition = condition,
                    Status = "Dispatching",
                    PurchasePrice = 100,
                    CurrentCostPrice = 100
                }
            });
        }
        var dispatch = new DispatchOrder { OutboundOrder = order, Status = status };
        db.DispatchOrders.Add(dispatch);
        await Save(db);
        return dispatch.DispatchOrderId;
    }

    private static async Task<IActionResult> UpdateDispatch(
        PianoBeautyDbContext db,
        long id,
        string? status = null,
        string? payment = null,
            decimal? deposit = null,
            long? location = null,
            string role = "BUSINESS_OWNER")
    {
        var current = await db.DispatchOrders.AsNoTracking().SingleAsync(d => d.DispatchOrderId == id);
        return await As(DispatchControllerFactory.Create(db, new Actor(1)), role)
            .Update(id, new(current.Revision, status, payment, deposit, location), default);
    }

    [Fact]
    public async Task ApprovalCreatesExactlyOneDispatchOrderAndCannotBeApprovedOrCancelledAgain()
    {
        await using var db = Database();
        await Seed(db);
        var order = new OutboundOrder { OrderCode = "APPROVAL-DISPATCH", Status = "Inspected", CreatedBy = 1 };
        foreach (var status in new[] { "pass", "damaged", "missing" })
            order.Items.Add(new OutboundOrderItem
            {
                FromLocationId = 1,
                Status = status,
                Instrument = new Instrument { ModelId = 1, InstrumentTypeId = 1, InventoryNumber = $"APPROVAL-{status}", Condition = "New", Status = "Reserved", LocationId = 1 }
            });
        db.OutboundOrders.Add(order);
        await Save(db);
        var handler = new UpdateOutboundOrderCommandHandler(new UnitOfWork(db), new Actor(1));
        var input = new UpdateOutboundOrderDto { OrderCode = order.OrderCode, OutboundDate = DateTime.UtcNow, Status = "Completed" };

        (await handler.Handle(new(order.OutboundOrderId, input), default)).IsSuccess.Should().BeTrue();
        order.Status.Should().Be("PendingDispatch");
        var dispatch = await db.DispatchOrders.SingleAsync();
        dispatch.OutboundOrderId.Should().Be(order.OutboundOrderId);
        dispatch.Status.Should().Be("PendingDispatch");
        dispatch.PaymentStatus.Should().Be("Unpaid");
        dispatch.DepositAmount.Should().Be(0);
        order.Items.Single(i => i.Status == "pass").Instrument.Status.Should().Be("Dispatching");
        order.Items.Single(i => i.Status == "damaged").Instrument.Status.Should().Be("Out-for-repair");
        order.Items.Single(i => i.Status == "missing").Instrument.Status.Should().Be("Lost");
        (await handler.Handle(new(order.OutboundOrderId, input), default)).StatusCode.Should().Be(409);
        input.Status = "Cancelled";
        input.Notes = "Cannot cancel an already approved order";
        (await handler.Handle(new(order.OutboundOrderId, input), default)).StatusCode.Should().Be(409);
        (await db.DispatchOrders.CountAsync()).Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeliveryRequiresCustomerReceiptAndPreservesPaymentStatus(bool paidBeforeDelivery)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "PendingDispatch", "New", "Unrepairable");
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).SingleAsync();
        dispatch.PaymentStatus = paidBeforeDelivery ? "Paid" : "Unpaid";
        await Save(db);
        (await UpdateDispatch(db, id, status: "Delivering")).Should().BeOfType<OkObjectResult>();
        (await db.OutboundOrders.AsNoTracking().SingleAsync()).Status.Should().Be("Dispatched");
        (await UpdateDispatch(db, id, status: "Delivered")).Should().BeOfType<ConflictObjectResult>();
        dispatch = await db.DispatchOrders.AsNoTracking().SingleAsync();
        var controller = As(DispatchControllerFactory.Create(db, new Actor(1)), "BUSINESS_OWNER");
        (await controller.Update(id, new(dispatch.Revision, DeliveryInfo: $"{{\"recipientName\":\"Customer\",\"customerReceivedAt\":\"{DateTime.UtcNow.AddMinutes(-1):O}\"}}"), default))
            .Should().BeOfType<OkObjectResult>();
        (await UpdateDispatch(db, id, status: "Delivered")).Should().BeOfType<OkObjectResult>();
        var completed = await db.DispatchOrders.AsNoTracking().Include(d => d.OutboundOrder).SingleAsync();
        completed.OutboundOrder.Status.Should().Be("Completed");
        completed.PaymentStatus.Should().Be(paidBeforeDelivery ? "Paid" : "Unpaid");
        completed.DeliveredAt.Should().NotBeNull();
        (await db.Instruments.AsNoTracking().SingleAsync(i => i.Condition == "New")).Status.Should().Be("Sold");
        (await db.Instruments.AsNoTracking().SingleAsync(i => i.Condition == "Unrepairable")).Status.Should().Be("Scrapped");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]
    public async Task DepositRequiresAPositiveAmountWithAtMostTwoDecimalPlaces(decimal deposit)
    {
        await using var db = Database();
        var id = await SeedDispatch(db);
        (await UpdateDispatch(db, id, payment: "Deposit", deposit: deposit)).Should().BeOfType<BadRequestObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Unpaid");
    }

    [Theory]
    [InlineData("PendingDispatch", "Delivered")]
    [InlineData("PendingDispatch", "Returned")]
    [InlineData("Delivering", "PendingDispatch")]
    [InlineData("Delivered", "Returned")]
    [InlineData("Returned", "Delivering")]
    public async Task DispatchRejectsSkippingOrReversingDeliverySteps(string original, string next)
    {
        await using var db = Database();
        var id = await SeedDispatch(db, original);
        (await UpdateDispatch(db, id, status: next)).Should().BeOfType<ConflictObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).Status.Should().Be(original);
    }

    [Fact]
    public async Task ReturnRequestDoesNotRestockSerialsBeforeWarehouseArrival()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Delivering", "New", "Used", "Unrepairable");
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).SingleAsync();
        dispatch.OutboundOrder.WorkflowData = $"[DELIVERY_INFO:{{\"customerReceivedAt\":\"{DateTime.UtcNow.AddHours(-1):O}\"}}:DELIVERY_INFO]";
        await Save(db);
        var controller = As(DispatchControllerFactory.Create(db, new Actor(1)), "SALE_STAFF");
        (await controller.Update(id, new(0, Status: "Returning", DirectReturn: "{\"status\":\"ReturnRequested\",\"reason\":\"Customer requested return\"}"), default))
            .Should().BeOfType<OkObjectResult>();
        var saved = await db.DispatchOrders.AsNoTracking().Include(d => d.OutboundOrder).SingleAsync();
        saved.Status.Should().Be("Returning");
        var requested = DispatchOrderCompletionPolicy.ReadSection(saved.OutboundOrder.WorkflowData, "DIRECT_RETURN")!;
        requested["instrumentIds"]!.AsArray().Should().HaveCount(2);
        saved.PaymentStatus.Should().Be("Unpaid");
        saved.ReturnReceivingRecordId.Should().BeNull();
        (await db.ReceivingRecords.CountAsync()).Should().Be(0);
        (await db.CustomerReturns.CountAsync()).Should().Be(0);
        (await db.InventoryTransactions.CountAsync()).Should().Be(0);
        (await db.Instruments.AsNoTracking().ToListAsync()).Should().HaveCount(3).And.OnlyContain(i => i.Status == "Dispatching");
        (await controller.Update(id, new(0, Status: "Returning"), default)).Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task LiquidationOnlyDeliveryCannotBeReturned()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Delivering", "Unrepairable");
        (await UpdateDispatch(db, id, status: "Returned")).Should().BeOfType<ConflictObjectResult>();
        (await db.ReceivingRecords.CountAsync()).Should().Be(0);
        (await db.Instruments.AsNoTracking().SingleAsync()).Status.Should().Be("Dispatching");
    }

    [Fact]
    public async Task ReturnWithInvalidLocationDoesNotChangeInventoryOrCreateReceipt()
    {
        await using var db = Database();
        var id = await SeedAfterSales(db);
        var sale = As(DispatchControllerFactory.Create(db, new Actor(3)), "SALE_STAFF");
        (await sale.ConfirmReturnArrival(id, new(0), default)).Should().BeOfType<OkObjectResult>();
        var controller = As(DispatchControllerFactory.Create(db, new Actor(1)), "BUSINESS_OWNER");
        var plan = (await db.OutboundOrderItems.OrderBy(i => i.InstrumentId).ToListAsync())
            .Select((item, index) => new DispatchReturnInspectionDto(item.InstrumentId, "Store", 999 + index)).ToList();
        (await controller.AssignReturnedRepair(id, new(1, 1, 999, plan, WarehouseStaffId: 2), default))
            .Should().BeOfType<BadRequestObjectResult>();
        (await db.ReceivingRecords.CountAsync()).Should().Be(0);
        (await db.CustomerReturns.CountAsync()).Should().Be(0);
        (await db.RepairOrders.CountAsync()).Should().Be(0);
        (await db.Instruments.AsNoTracking().ToListAsync()).Should().OnlyContain(i => i.Status == "Dispatching");
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).Status.Should().Be("Returning");
    }

    [Fact]
    public async Task WarehouseStaffCanUpdateDeliveryButCannotChangePayment()
    {
        await using var db = Database();
        var id = await SeedDispatch(db);
        (await UpdateDispatch(db, id, payment: "Paid", role: "WAREHOUSE_STAFF")).Should().BeOfType<ForbidResult>();
        (await UpdateDispatch(db, id, status: "Delivering", role: "WAREHOUSE_STAFF")).Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task RefundRequiresReturnedOrderAndPreviouslyCollectedPayment()
    {
        await using var db = Database();
        var id = await SeedDispatch(db, "Delivering");
        var dispatch = await db.DispatchOrders.Include(d => d.OutboundOrder).ThenInclude(o => o.Items).SingleAsync();
        dispatch.PaymentStatus = "Paid";
        dispatch.OutboundOrder.Items.Single().Notes = "[CUSTOMER_RETURN_RECEIVED]";
        AddRefundReceipt(db, dispatch);
        await Save(db);
        (await ConfirmRefund(db, id, "BUSINESS_OWNER")).Should().BeOfType<ConflictObjectResult>();
        dispatch = await db.DispatchOrders.SingleAsync();
        dispatch.Status = "Returned";
        dispatch.PaymentStatus = "Unpaid";
        await Save(db);
        (await ConfirmRefund(db, id, "BUSINESS_OWNER")).Should().BeOfType<ConflictObjectResult>();
        (await db.DispatchOrders.AsNoTracking().SingleAsync()).PaymentStatus.Should().Be("Unpaid");
        (await db.ReceivingRecords.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task LegacyAccountingDeliveryCannotBypassDispatchWorkflow()
    {
        await using var db = Database();
        var id = await SeedDispatch(db);
        var dispatch = await db.DispatchOrders.AsNoTracking().SingleAsync(d => d.DispatchOrderId == id);
        (await As(new AccountingController(ControllerTestSender.Create(db, new Actor(1))), "BUSINESS_OWNER").Delivery(dispatch.OutboundOrderId, default)).Should().BeOfType<ConflictObjectResult>();
    }
}
