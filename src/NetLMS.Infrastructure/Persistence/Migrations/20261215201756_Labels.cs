using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NetLMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Labels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing libraries start on the Spring template, inserted below
            migrationBuilder.AddColumn<long>(
                name: "LabelSchemeId",
                table: "Libraries",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PlacedAt",
                table: "Copies",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PlacedById",
                table: "Copies",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlacedText",
                table: "Copies",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LabelSchemes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Layout = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabelSchemes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabelSchemes_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BookLabels",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LibraryId = table.Column<long>(type: "bigint", nullable: false),
                    BookId = table.Column<long>(type: "bigint", nullable: false),
                    SchemeId = table.Column<long>(type: "bigint", nullable: false),
                    Layout = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Parts = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TextTemplate = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Outdated = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookLabels", x => x.Id);
                    table.CheckConstraint("CK_BookLabels_Revision", "[Revision] > 0");
                    table.ForeignKey(
                        name: "FK_BookLabels_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookLabels_LabelSchemes_SchemeId",
                        column: x => x.SchemeId,
                        principalTable: "LabelSchemes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookLabels_Libraries_LibraryId",
                        column: x => x.LibraryId,
                        principalTable: "Libraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BookLabelRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookLabelId = table.Column<long>(type: "bigint", nullable: false),
                    RevisionNumber = table.Column<int>(type: "int", nullable: false),
                    SchemeId = table.Column<long>(type: "bigint", nullable: false),
                    Parts = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ChangedById = table.Column<long>(type: "bigint", nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookLabelRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookLabelRevisions_Accounts_ChangedById",
                        column: x => x.ChangedById,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookLabelRevisions_BookLabels_BookLabelId",
                        column: x => x.BookLabelId,
                        principalTable: "BookLabels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookLabelRevisions_LabelSchemes_SchemeId",
                        column: x => x.SchemeId,
                        principalTable: "LabelSchemes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "LabelSchemes",
                columns: new[] { "Id", "CreatedAt", "Layout", "Name", "OrganizationId", "UpdatedAt" },
                values: new object[,]
                {
                    { 1L, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "{\"lines\":[{\"parts\":[{\"part\":\"CATEGORY\",\"required\":false,\"editable\":true,\"prefix\":null}],\"separator\":\"\"},{\"parts\":[{\"part\":\"DEWEY\",\"required\":false,\"editable\":true,\"prefix\":null}],\"separator\":\"\"},{\"parts\":[{\"part\":\"AUTHOR_MALAGA\",\"required\":false,\"editable\":true,\"prefix\":null}],\"separator\":\"\"},{\"parts\":[{\"part\":\"TITLE\",\"required\":true,\"editable\":true,\"prefix\":null}],\"separator\":\"\"},{\"parts\":[{\"part\":\"COLLECTION_VOLUME\",\"required\":false,\"editable\":false,\"prefix\":\"v.\"}],\"separator\":\"\"},{\"parts\":[{\"part\":\"SERIES_VOLUME\",\"required\":false,\"editable\":false,\"prefix\":\"t.\"}],\"separator\":\"\"},{\"parts\":[{\"part\":\"COPY_NUMBER\",\"required\":true,\"editable\":false,\"prefix\":\"c.\"}],\"separator\":\"\"}]}", "Spring", null, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { 2L, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "{\"lines\":[{\"parts\":[{\"part\":\"CATEGORY\",\"required\":true,\"editable\":false,\"prefix\":null},{\"part\":\"AUTHOR_LETTERS\",\"required\":true,\"editable\":false,\"prefix\":null},{\"part\":\"SUBCATEGORY\",\"required\":true,\"editable\":false,\"prefix\":null},{\"part\":\"TITLE\",\"required\":true,\"editable\":false,\"prefix\":null},{\"part\":\"COPY_NUMBER\",\"required\":true,\"editable\":false,\"prefix\":null}],\"separator\":\"-\"}]}", "Native", null, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Libraries_LabelSchemeId",
                table: "Libraries",
                column: "LabelSchemeId");

            migrationBuilder.CreateIndex(
                name: "IX_Copies_PlacedById",
                table: "Copies",
                column: "PlacedById");

            migrationBuilder.CreateIndex(
                name: "UX_Copies_PlacedText",
                table: "Copies",
                columns: new[] { "LibraryId", "PlacedText" },
                unique: true,
                filter: "[PlacedText] IS NOT NULL AND [Status] IN ('Available', 'OnLoan')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Copies_Placed",
                table: "Copies",
                sql: "([PlacedText] IS NULL AND [PlacedAt] IS NULL AND [PlacedById] IS NULL) OR ([PlacedText] IS NOT NULL AND [PlacedAt] IS NOT NULL AND [PlacedById] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_BookLabelRevisions_BookLabelId_RevisionNumber",
                table: "BookLabelRevisions",
                columns: new[] { "BookLabelId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookLabelRevisions_ChangedById",
                table: "BookLabelRevisions",
                column: "ChangedById");

            migrationBuilder.CreateIndex(
                name: "IX_BookLabelRevisions_SchemeId",
                table: "BookLabelRevisions",
                column: "SchemeId");

            migrationBuilder.CreateIndex(
                name: "IX_BookLabels_BookId",
                table: "BookLabels",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_BookLabels_SchemeId",
                table: "BookLabels",
                column: "SchemeId");

            migrationBuilder.CreateIndex(
                name: "UX_BookLabels_Book",
                table: "BookLabels",
                columns: new[] { "LibraryId", "BookId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_BookLabels_Code",
                table: "BookLabels",
                columns: new[] { "LibraryId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LabelSchemes_OrganizationId_Name",
                table: "LabelSchemes",
                columns: new[] { "OrganizationId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Copies_Accounts_PlacedById",
                table: "Copies",
                column: "PlacedById",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Libraries_LabelSchemes_LabelSchemeId",
                table: "Libraries",
                column: "LabelSchemeId",
                principalTable: "LabelSchemes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Copies_Accounts_PlacedById",
                table: "Copies");

            migrationBuilder.DropForeignKey(
                name: "FK_Libraries_LabelSchemes_LabelSchemeId",
                table: "Libraries");

            migrationBuilder.DropTable(
                name: "BookLabelRevisions");

            migrationBuilder.DropTable(
                name: "BookLabels");

            migrationBuilder.DropTable(
                name: "LabelSchemes");

            migrationBuilder.DropIndex(
                name: "IX_Libraries_LabelSchemeId",
                table: "Libraries");

            migrationBuilder.DropIndex(
                name: "IX_Copies_PlacedById",
                table: "Copies");

            migrationBuilder.DropIndex(
                name: "UX_Copies_PlacedText",
                table: "Copies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Copies_Placed",
                table: "Copies");

            migrationBuilder.DropColumn(
                name: "LabelSchemeId",
                table: "Libraries");

            migrationBuilder.DropColumn(
                name: "PlacedAt",
                table: "Copies");

            migrationBuilder.DropColumn(
                name: "PlacedById",
                table: "Copies");

            migrationBuilder.DropColumn(
                name: "PlacedText",
                table: "Copies");
        }
    }
}
