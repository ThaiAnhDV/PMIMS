using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PianoBeauty.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PianoBeautyDbContext))]
[Migration("20261122090000_RestoreReceivingInspections")]
public sealed class RestoreReceivingInspections : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The original receiving schema may already contain this table.
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS `ReceivingInspections` (
                `ReceivingInspectionId` bigint NOT NULL AUTO_INCREMENT,
                `ReceivingRecordId` bigint NOT NULL,
                `InspectorId` bigint NOT NULL,
                `Result` varchar(20) NOT NULL,
                `InspectionDate` datetime(6) NOT NULL,
                `DiscrepancySummary` varchar(2000) NULL,
                `Notes` varchar(1000) NULL,
                `CreatedAt` datetime(6) NOT NULL,
                PRIMARY KEY (`ReceivingInspectionId`),
                KEY `IX_ReceivingInspections_InspectionDate` (`InspectionDate`),
                KEY `IX_ReceivingInspections_InspectorId` (`InspectorId`),
                KEY `IX_ReceivingInspections_ReceivingRecordId` (`ReceivingRecordId`),
                CONSTRAINT `FK_ReceivingInspections_ReceivingRecords_ReceivingRecordId`
                    FOREIGN KEY (`ReceivingRecordId`) REFERENCES `ReceivingRecords` (`ReceivingRecordId`)
                    ON DELETE CASCADE,
                CONSTRAINT `FK_ReceivingInspections_Users_InspectorId`
                    FOREIGN KEY (`InspectorId`) REFERENCES `Users` (`UserId`)
                    ON DELETE RESTRICT
            ) CHARACTER SET utf8mb4;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ReceivingInspections");
    }
}
