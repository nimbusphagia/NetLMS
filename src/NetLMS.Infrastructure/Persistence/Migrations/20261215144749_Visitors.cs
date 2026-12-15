using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetLMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Visitors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Libraries_InstitutionId_Id",
                table: "Libraries",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.CreateTable(
                name: "SchoolGrades",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: true),
                    Level = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolGrades", x => x.Id);
                    table.CheckConstraint("CK_SchoolGrades_Grade", "([Level] = 'Primary' AND [Grade] BETWEEN 1 AND 6) OR ([Level] = 'Secondary' AND [Grade] BETWEEN 1 AND 5)");
                    table.ForeignKey(
                        name: "FK_SchoolGrades_Institutions_OrganizationId_InstitutionId",
                        columns: x => new { x.OrganizationId, x.InstitutionId },
                        principalTable: "Institutions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolGrades_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VisitorIncidentTypes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Weight = table.Column<int>(type: "int", nullable: false),
                    Serious = table.Column<bool>(type: "bit", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorIncidentTypes", x => x.Id);
                    table.UniqueConstraint("AK_VisitorIncidentTypes_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.CheckConstraint("CK_VisitorIncidentTypes_Weight", "[Weight] > 0");
                    table.ForeignKey(
                        name: "FK_VisitorIncidentTypes_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VisitorRoles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    RequiresGrade = table.Column<bool>(type: "bit", nullable: false),
                    MaxDays = table.Column<int>(type: "int", nullable: false),
                    MaxActiveLoans = table.Column<int>(type: "int", nullable: false),
                    OverdueBlockThreshold = table.Column<int>(type: "int", nullable: false),
                    GraceDays = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorRoles", x => x.Id);
                    table.CheckConstraint("CK_VisitorRoles_GraceDays", "[GraceDays] >= 0");
                    table.CheckConstraint("CK_VisitorRoles_MaxActiveLoans", "[MaxActiveLoans] > 0");
                    table.CheckConstraint("CK_VisitorRoles_MaxDays", "[MaxDays] > 0");
                    table.CheckConstraint("CK_VisitorRoles_OverdueBlockThreshold", "[OverdueBlockThreshold] > 0");
                    table.ForeignKey(
                        name: "FK_VisitorRoles_Institutions_OrganizationId_InstitutionId",
                        columns: x => new { x.OrganizationId, x.InstitutionId },
                        principalTable: "Institutions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VisitorRoles_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Visitors",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    GradeId = table.Column<long>(type: "bigint", nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Visitors", x => x.Id);
                    table.UniqueConstraint("AK_Visitors_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Visitors_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Visitors_SchoolGrades_GradeId",
                        column: x => x.GradeId,
                        principalTable: "SchoolGrades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Visitors_VisitorRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "VisitorRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VisitorIncidents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    VisitorId = table.Column<long>(type: "bigint", nullable: false),
                    TypeId = table.Column<long>(type: "bigint", nullable: false),
                    LibraryId = table.Column<long>(type: "bigint", nullable: true),
                    RecordedById = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorIncidents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitorIncidents_Accounts_RecordedById",
                        column: x => x.RecordedById,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VisitorIncidents_Libraries_InstitutionId_LibraryId",
                        columns: x => new { x.InstitutionId, x.LibraryId },
                        principalTable: "Libraries",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VisitorIncidents_VisitorIncidentTypes_InstitutionId_TypeId",
                        columns: x => new { x.InstitutionId, x.TypeId },
                        principalTable: "VisitorIncidentTypes",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VisitorIncidents_Visitors_InstitutionId_VisitorId",
                        columns: x => new { x.InstitutionId, x.VisitorId },
                        principalTable: "Visitors",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolGrades_OrganizationId_InstitutionId_Level_Grade",
                table: "SchoolGrades",
                columns: new[] { "OrganizationId", "InstitutionId", "Level", "Grade" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_InstitutionId_LibraryId",
                table: "VisitorIncidents",
                columns: new[] { "InstitutionId", "LibraryId" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_InstitutionId_TypeId",
                table: "VisitorIncidents",
                columns: new[] { "InstitutionId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_InstitutionId_VisitorId",
                table: "VisitorIncidents",
                columns: new[] { "InstitutionId", "VisitorId" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_RecordedById",
                table: "VisitorIncidents",
                column: "RecordedById");

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidents_VisitorId_CreatedAt",
                table: "VisitorIncidents",
                columns: new[] { "VisitorId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorIncidentTypes_InstitutionId_Name",
                table: "VisitorIncidentTypes",
                columns: new[] { "InstitutionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitorRoles_OrganizationId_InstitutionId_Name",
                table: "VisitorRoles",
                columns: new[] { "OrganizationId", "InstitutionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Visitors_GradeId",
                table: "Visitors",
                column: "GradeId");

            migrationBuilder.CreateIndex(
                name: "IX_Visitors_RoleId",
                table: "Visitors",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UX_Visitors_Name",
                table: "Visitors",
                columns: new[] { "InstitutionId", "GradeId", "Name" },
                unique: true,
                filter: "[Active] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VisitorIncidents");

            migrationBuilder.DropTable(
                name: "VisitorIncidentTypes");

            migrationBuilder.DropTable(
                name: "Visitors");

            migrationBuilder.DropTable(
                name: "SchoolGrades");

            migrationBuilder.DropTable(
                name: "VisitorRoles");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Libraries_InstitutionId_Id",
                table: "Libraries");
        }
    }
}
