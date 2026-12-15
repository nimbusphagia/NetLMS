using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetLMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Loans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "LoanLineId",
                table: "VisitorIncidents",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LoanLineId",
                table: "StockMovementLines",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Loans",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LibraryId = table.Column<long>(type: "bigint", nullable: false),
                    LoanedById = table.Column<long>(type: "bigint", nullable: false),
                    LoanedToId = table.Column<long>(type: "bigint", nullable: false),
                    ExpiresBy = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loans", x => x.Id);
                    table.CheckConstraint("CK_Loans_ExpiresBy", "[ExpiresBy] > [CreatedAt]");
                    table.ForeignKey(
                        name: "FK_Loans_Accounts_LoanedById",
                        column: x => x.LoanedById,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loans_Libraries_LibraryId",
                        column: x => x.LibraryId,
                        principalTable: "Libraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loans_Visitors_LoanedToId",
                        column: x => x.LoanedToId,
                        principalTable: "Visitors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoanLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoanId = table.Column<long>(type: "bigint", nullable: false),
                    CopyId = table.Column<long>(type: "bigint", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolvedById = table.Column<long>(type: "bigint", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    DaysLate = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanLines", x => x.Id);
                    table.CheckConstraint("CK_LoanLines_DaysLate", "[DaysLate] >= 0");
                    table.CheckConstraint("CK_LoanLines_Resolution", "([ResolvedAt] IS NULL AND [ResolvedById] IS NULL AND [Outcome] IS NULL AND [DaysLate] IS NULL) OR ([ResolvedAt] IS NOT NULL AND [ResolvedById] IS NOT NULL AND [Outcome] IS NOT NULL AND [DaysLate] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_LoanLines_Accounts_ResolvedById",
                        column: x => x.ResolvedById,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanLines_Copies_CopyId",
                        column: x => x.CopyId,
                        principalTable: "Copies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanLines_Loans_LoanId",
                        column: x => x.LoanId,
                        principalTable: "Loans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_LoanLineId",
                table: "VisitorIncidents",
                column: "LoanLineId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementLines_LoanLineId",
                table: "StockMovementLines",
                column: "LoanLineId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanLines_LoanId_CopyId",
                table: "LoanLines",
                columns: new[] { "LoanId", "CopyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoanLines_ResolvedById",
                table: "LoanLines",
                column: "ResolvedById");

            migrationBuilder.CreateIndex(
                name: "UX_LoanLines_OpenCopy",
                table: "LoanLines",
                column: "CopyId",
                unique: true,
                filter: "[ResolvedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_LibraryId_CreatedAt",
                table: "Loans",
                columns: new[] { "LibraryId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Loans_LoanedById",
                table: "Loans",
                column: "LoanedById");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_LoanedToId",
                table: "Loans",
                column: "LoanedToId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovementLines_LoanLines_LoanLineId",
                table: "StockMovementLines",
                column: "LoanLineId",
                principalTable: "LoanLines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VisitorIncidents_LoanLines_LoanLineId",
                table: "VisitorIncidents",
                column: "LoanLineId",
                principalTable: "LoanLines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Ported from SpringLMS's views, with the time as a parameter so the API's clock decides it.
            // A UNION ALL rather than a join, so filters on the visitor or the institution reach the
            // base tables. A recovered loss counts as late.
            migrationBuilder.Sql("""
                CREATE FUNCTION dbo.VisitorHistoryByLibrary(@now datetimeoffset) RETURNS TABLE AS RETURN
                SELECT VisitorId, InstitutionId, LibraryId,
                       CAST(SUM(Resolved) AS bigint) AS Resolved,
                       CAST(SUM(Late) AS bigint) AS Late,
                       CAST(SUM(Damaged) AS bigint) AS Damaged,
                       CAST(SUM(Lost) AS bigint) AS Lost,
                       CAST(SUM(IncidentPoints) AS bigint) AS IncidentPoints,
                       CAST(SUM(SeriousIncidents) AS bigint) AS SeriousIncidents
                FROM (
                    SELECT m.LoanedToId AS VisitorId, v.InstitutionId, m.LibraryId,
                           1 AS Resolved,
                           CASE WHEN (l.Outcome = 'Returned' AND l.DaysLate > r.GraceDays)
                                  OR (l.Outcome = 'Lost' AND rec.Id IS NOT NULL) THEN 1 ELSE 0 END AS Late,
                           CASE WHEN l.Outcome IN ('ReturnedDamaged', 'Discarded') THEN 1 ELSE 0 END AS Damaged,
                           CASE WHEN l.Outcome = 'Lost' AND rec.Id IS NULL THEN 1 ELSE 0 END AS Lost,
                           0 AS IncidentPoints,
                           0 AS SeriousIncidents
                    FROM LoanLines l
                    JOIN Loans m ON m.Id = l.LoanId
                    JOIN Visitors v ON v.Id = m.LoanedToId
                    JOIN VisitorRoles r ON r.Id = v.RoleId
                    LEFT JOIN StockMovementLines ex ON ex.LoanLineId = l.Id
                    LEFT JOIN StockMovementLines rec ON rec.RecoveredLineId = ex.Id
                    WHERE l.ResolvedAt >= DATEADD(month, -12, @now)
                    UNION ALL
                    SELECT i.VisitorId, i.InstitutionId, i.LibraryId, 0, 0, 0, 0, t.Weight, CASE WHEN t.Serious = 1 THEN 1 ELSE 0 END
                    FROM VisitorIncidents i
                    JOIN VisitorIncidentTypes t ON t.Id = i.TypeId
                    WHERE i.CreatedAt >= DATEADD(month, -12, @now)
                ) h
                GROUP BY VisitorId, InstitutionId, LibraryId
                """);

            migrationBuilder.Sql("""
                CREATE FUNCTION dbo.VisitorOpenLoansByLibrary(@now datetimeoffset) RETURNS TABLE AS RETURN
                SELECT m.LoanedToId AS VisitorId, v.InstitutionId, m.LibraryId,
                       COUNT_BIG(*) AS [Open],
                       COUNT_BIG(CASE WHEN m.ExpiresBy < @now THEN 1 END) AS Overdue,
                       COUNT_BIG(CASE WHEN m.ExpiresBy < DATEADD(hour, -24 * r.GraceDays, @now) THEN 1 END) AS Blocking
                FROM LoanLines l
                JOIN Loans m ON m.Id = l.LoanId
                JOIN Visitors v ON v.Id = m.LoanedToId
                JOIN VisitorRoles r ON r.Id = v.RoleId
                WHERE l.ResolvedAt IS NULL
                GROUP BY m.LoanedToId, v.InstitutionId, m.LibraryId
                """);

            // NativeLMS's reputation rules, except that discarded copies weigh as damaged and incidents
            // add their type's weight, counting as serious like a loss when their type says so
            migrationBuilder.Sql("""
                CREATE FUNCTION dbo.VisitorStats(@now datetimeoffset) RETURNS TABLE AS RETURN
                SELECT v.Id AS VisitorId, v.InstitutionId,
                       CAST(CASE
                           WHEN ISNULL(h.Lost + h.SeriousIncidents, 0) >= 3
                             OR (ISNULL(h.Lost + h.SeriousIncidents, 0) >= 2
                                 AND CAST(h.Late + h.Damaged * 2 + h.Lost * 4 + h.IncidentPoints AS decimal(19, 4)) / NULLIF(h.Resolved, 0) >= 1.5) THEN 'AtRisk'
                           WHEN ISNULL(h.Resolved, 0) < 3 THEN 'New'
                           WHEN CAST(h.Late + h.Damaged * 2 + h.Lost * 4 + h.IncidentPoints AS decimal(19, 4)) / h.Resolved >= 0.5 THEN 'Regular'
                           ELSE 'Reliable'
                       END AS nvarchar(32)) AS Reputation,
                       ISNULL(h.IncidentPoints, 0) AS IncidentPoints,
                       ISNULL(o.Overdue, 0) AS OverdueLoans
                FROM Visitors v
                LEFT JOIN (
                    SELECT VisitorId, InstitutionId,
                           SUM(Resolved) AS Resolved, SUM(Late) AS Late, SUM(Damaged) AS Damaged, SUM(Lost) AS Lost,
                           SUM(IncidentPoints) AS IncidentPoints, SUM(SeriousIncidents) AS SeriousIncidents
                    FROM dbo.VisitorHistoryByLibrary(@now)
                    GROUP BY VisitorId, InstitutionId
                ) h ON h.VisitorId = v.Id AND h.InstitutionId = v.InstitutionId
                LEFT JOIN (
                    SELECT VisitorId, InstitutionId, SUM(Overdue) AS Overdue
                    FROM dbo.VisitorOpenLoansByLibrary(@now)
                    GROUP BY VisitorId, InstitutionId
                ) o ON o.VisitorId = v.Id AND o.InstitutionId = v.InstitutionId
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION dbo.VisitorStats");
            migrationBuilder.Sql("DROP FUNCTION dbo.VisitorOpenLoansByLibrary");
            migrationBuilder.Sql("DROP FUNCTION dbo.VisitorHistoryByLibrary");

            migrationBuilder.DropForeignKey(
                name: "FK_StockMovementLines_LoanLines_LoanLineId",
                table: "StockMovementLines");

            migrationBuilder.DropForeignKey(
                name: "FK_VisitorIncidents_LoanLines_LoanLineId",
                table: "VisitorIncidents");

            migrationBuilder.DropTable(
                name: "LoanLines");

            migrationBuilder.DropTable(
                name: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_VisitorIncidents_LoanLineId",
                table: "VisitorIncidents");

            migrationBuilder.DropIndex(
                name: "IX_StockMovementLines_LoanLineId",
                table: "StockMovementLines");

            migrationBuilder.DropColumn(
                name: "LoanLineId",
                table: "VisitorIncidents");

            migrationBuilder.DropColumn(
                name: "LoanLineId",
                table: "StockMovementLines");
        }
    }
}
