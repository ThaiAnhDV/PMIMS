using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PianoBeauty.Infrastructure.Persistence;

#nullable disable

namespace PianoBeauty.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PianoBeautyDbContext))]
[Migration("20261115000200_RestoreInstrumentSellingPriceGroups")]
public sealed class RestoreInstrumentSellingPriceGroups : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(InstrumentSellingPriceSchema.CreateGroupsSql);

        // Restore historical rows only when their model and user still exist.
        // Retrying after partial MySQL DDL must preserve existing price groups.
        migrationBuilder.Sql("""
            INSERT INTO `InstrumentSellingPriceGroups`
                (`InstrumentSellingPriceGroupId`, `ModelId`, `SellingPrice`, `Revision`, `UpdatedAt`, `ConfiguredBy`, `Condition`)
            SELECT seed.*
            FROM (
                SELECT 1 AS `InstrumentSellingPriceGroupId`, 11 AS `ModelId`, 100000.00 AS `SellingPrice`, 1 AS `Revision`, '2026-10-28 02:33:12.234019' AS `UpdatedAt`, 3 AS `ConfiguredBy`, 'New' AS `Condition`
                UNION ALL
                SELECT 2, 1, 200000.00, 1, '2026-10-28 02:33:17.792315', 3, 'Used'
                UNION ALL
                SELECT 3, 2, 300000.00, 1, '2026-10-28 02:33:21.611977', 3, 'Used'
                UNION ALL
                SELECT 4, 3, 400000.00, 1, '2026-10-28 02:33:25.150737', 3, 'Used'
                UNION ALL
                SELECT 5, 4, 500000.00, 1, '2026-10-28 02:33:28.961183', 3, 'Used'
                UNION ALL
                SELECT 6, 5, 600000.00, 1, '2026-10-28 02:33:32.669694', 3, 'Used'
                UNION ALL
                SELECT 7, 6, 700000.00, 1, '2026-10-28 02:33:36.914076', 3, 'Used'
                UNION ALL
                SELECT 8, 7, 800000.00, 1, '2026-10-28 02:33:41.439739', 3, 'Used'
                UNION ALL
                SELECT 9, 8, 900000.00, 1, '2026-10-28 02:33:44.987798', 3, 'Used'
                UNION ALL
                SELECT 10, 9, 1000000.00, 1, '2026-10-28 02:33:49.072228', 3, 'Used'
                UNION ALL
                SELECT 11, 10, 2000000.00, 1, '2026-10-28 02:33:53.775521', 3, 'Used'
                UNION ALL
                SELECT 12, 12, 1000.00, 1, '2026-10-28 02:33:58.024572', 3, 'Unrepairable'
            ) AS seed
            JOIN `InstrumentModels` AS models ON models.`ModelId` = seed.`ModelId`
            JOIN `Users` AS users ON users.`UserId` = seed.`ConfiguredBy`
            WHERE NOT EXISTS (
                SELECT 1 FROM `InstrumentSellingPriceGroups` AS existing
                WHERE existing.`InstrumentSellingPriceGroupId` = seed.`InstrumentSellingPriceGroupId`
                   OR (existing.`ModelId` = seed.`ModelId` AND existing.`Condition` = seed.`Condition`)
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "InstrumentSellingPriceGroups");
    }
}
