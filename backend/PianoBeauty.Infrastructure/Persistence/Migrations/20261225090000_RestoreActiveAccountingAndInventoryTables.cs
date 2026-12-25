using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PianoBeauty.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PianoBeautyDbContext))]
[Migration("20261225090000_RestoreActiveAccountingAndInventoryTables")]
public sealed class RestoreActiveAccountingAndInventoryTables : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // These tables are still used by the current model and API endpoints.
        // Create each table with its indexes atomically so retries preserve data.
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS `MoneySources` (
                `MoneySourceId` bigint NOT NULL AUTO_INCREMENT,
                `Name` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
                `Type` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `IsActive` tinyint(1) NOT NULL,
                CONSTRAINT `PK_MoneySources` PRIMARY KEY (`MoneySourceId`),
                UNIQUE KEY `IX_MoneySources_Name` (`Name`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `PayrollEntries` (
                `PayrollEntryId` bigint NOT NULL AUTO_INCREMENT,
                `UserId` bigint NOT NULL,
                `Year` int NOT NULL,
                `Month` int NOT NULL,
                `Amount` decimal(18,2) NOT NULL,
                `PaidAmount` decimal(18,2) NOT NULL,
                `SalesChannel` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `Revision` int NOT NULL,
                CONSTRAINT `PK_PayrollEntries` PRIMARY KEY (`PayrollEntryId`),
                CONSTRAINT `FK_PayrollEntries_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
                UNIQUE KEY `IX_PayrollEntries_UserId_Year_Month` (`UserId`, `Year`, `Month`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `SalarySettings` (
                `SalarySettingId` bigint NOT NULL AUTO_INCREMENT,
                `UserId` bigint NOT NULL,
                `MonthlySalary` decimal(18,2) NOT NULL,
                `EffectiveFrom` datetime(6) NOT NULL,
                `ConfiguredBy` bigint NOT NULL,
                CONSTRAINT `PK_SalarySettings` PRIMARY KEY (`SalarySettingId`),
                CONSTRAINT `FK_SalarySettings_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
                UNIQUE KEY `IX_SalarySettings_UserId_EffectiveFrom` (`UserId`, `EffectiveFrom`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `StocktakeSessions` (
                `StocktakeSessionId` bigint NOT NULL AUTO_INCREMENT,
                `Title` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
                `AssignedTo` bigint NOT NULL,
                `CreatedBy` bigint NOT NULL,
                `Status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `CreatedAt` datetime(6) NOT NULL,
                `ReviewedBy` bigint NULL,
                CONSTRAINT `PK_StocktakeSessions` PRIMARY KEY (`StocktakeSessionId`),
                CONSTRAINT `FK_StocktakeSessions_Users_AssignedTo` FOREIGN KEY (`AssignedTo`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
                KEY `IX_StocktakeSessions_AssignedTo` (`AssignedTo`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `CashEntries` (
                `CashEntryId` bigint NOT NULL AUTO_INCREMENT,
                `RequestKey` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
                `MoneySourceId` bigint NOT NULL,
                `Direction` varchar(10) CHARACTER SET utf8mb4 NOT NULL,
                `Category` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                `SalesChannel` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `Amount` decimal(18,2) NOT NULL,
                `OccurredAt` datetime(6) NOT NULL,
                `OutboundOrderId` bigint NULL,
                `PayrollEntryId` bigint NULL,
                `Notes` varchar(2000) CHARACTER SET utf8mb4 NOT NULL,
                `CreatedBy` bigint NOT NULL,
                CONSTRAINT `PK_CashEntries` PRIMARY KEY (`CashEntryId`),
                CONSTRAINT `FK_CashEntries_MoneySources_MoneySourceId` FOREIGN KEY (`MoneySourceId`) REFERENCES `MoneySources` (`MoneySourceId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_CashEntries_OutboundOrders_OutboundOrderId` FOREIGN KEY (`OutboundOrderId`) REFERENCES `OutboundOrders` (`OutboundOrderId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_CashEntries_PayrollEntries_PayrollEntryId` FOREIGN KEY (`PayrollEntryId`) REFERENCES `PayrollEntries` (`PayrollEntryId`) ON DELETE RESTRICT,
                KEY `IX_CashEntries_MoneySourceId` (`MoneySourceId`),
                KEY `IX_CashEntries_OutboundOrderId` (`OutboundOrderId`),
                KEY `IX_CashEntries_PayrollEntryId` (`PayrollEntryId`),
                UNIQUE KEY `IX_CashEntries_RequestKey` (`RequestKey`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `StockAdjustments` (
                `StockAdjustmentId` bigint NOT NULL AUTO_INCREMENT,
                `AdjustmentCode` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                `InstrumentId` bigint NOT NULL,
                `AdjustmentType` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `Quantity` int NOT NULL,
                `Reason` varchar(1000) CHARACTER SET utf8mb4 NOT NULL,
                `Status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
                `CreatedBy` bigint NOT NULL,
                `CreatedAt` datetime(6) NOT NULL,
                `UpdatedAt` datetime(6) NOT NULL,
                `ReviewedBy` bigint NULL,
                `ReviewedAt` datetime(6) NULL,
                `RejectionReason` varchar(1000) CHARACTER SET utf8mb4 NULL,
                `ReferenceTransactionId` bigint NULL,
                CONSTRAINT `PK_StockAdjustments` PRIMARY KEY (`StockAdjustmentId`),
                CONSTRAINT `FK_StockAdjustments_Instruments_InstrumentId` FOREIGN KEY (`InstrumentId`) REFERENCES `Instruments` (`InstrumentId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_StockAdjustments_InventoryTransactions_ReferenceTransactionId` FOREIGN KEY (`ReferenceTransactionId`) REFERENCES `InventoryTransactions` (`InventoryTransactionId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_StockAdjustments_Users_CreatedBy` FOREIGN KEY (`CreatedBy`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_StockAdjustments_Users_ReviewedBy` FOREIGN KEY (`ReviewedBy`) REFERENCES `Users` (`UserId`) ON DELETE RESTRICT,
                UNIQUE KEY `IX_StockAdjustments_AdjustmentCode` (`AdjustmentCode`),
                KEY `IX_StockAdjustments_CreatedAt` (`CreatedAt`),
                KEY `IX_StockAdjustments_CreatedBy` (`CreatedBy`),
                KEY `IX_StockAdjustments_InstrumentId` (`InstrumentId`),
                KEY `IX_StockAdjustments_ReferenceTransactionId` (`ReferenceTransactionId`),
                KEY `IX_StockAdjustments_ReviewedBy` (`ReviewedBy`),
                KEY `IX_StockAdjustments_Status` (`Status`)
            ) CHARACTER SET=utf8mb4;

            CREATE TABLE IF NOT EXISTS `StocktakeLines` (
                `StocktakeLineId` bigint NOT NULL AUTO_INCREMENT,
                `StocktakeSessionId` bigint NOT NULL,
                `InstrumentId` bigint NULL,
                `SparePartLotId` bigint NULL,
                `LocationId` bigint NULL,
                `ExpectedQuantity` int NOT NULL,
                `CountedQuantity` int NULL,
                `SnapshotStatus` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                `SnapshotCondition` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                `LotRevision` int NOT NULL,
                `SnapshotUpdatedAt` datetime(6) NOT NULL,
                `IsDamaged` tinyint(1) NOT NULL,
                `Notes` varchar(2000) CHARACTER SET utf8mb4 NOT NULL,
                CONSTRAINT `PK_StocktakeLines` PRIMARY KEY (`StocktakeLineId`),
                CONSTRAINT `FK_StocktakeLines_Instruments_InstrumentId` FOREIGN KEY (`InstrumentId`) REFERENCES `Instruments` (`InstrumentId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_StocktakeLines_SparePartLots_SparePartLotId` FOREIGN KEY (`SparePartLotId`) REFERENCES `SparePartLots` (`SparePartLotId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_StocktakeLines_StocktakeSessions_StocktakeSessionId` FOREIGN KEY (`StocktakeSessionId`) REFERENCES `StocktakeSessions` (`StocktakeSessionId`) ON DELETE RESTRICT,
                KEY `IX_StocktakeLines_InstrumentId` (`InstrumentId`),
                KEY `IX_StocktakeLines_SparePartLotId` (`SparePartLotId`),
                KEY `IX_StocktakeLines_StocktakeSessionId` (`StocktakeSessionId`)
            ) CHARACTER SET=utf8mb4;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Restored accounting and inventory data must be preserved.");
    }
}
