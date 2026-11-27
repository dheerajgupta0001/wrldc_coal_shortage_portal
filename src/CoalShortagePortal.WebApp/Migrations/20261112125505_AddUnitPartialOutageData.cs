using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CoalShortagePortal.WebApp.Migrations
{
    /// <inheritdoc />
    public partial class AddUnitPartialOutageData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UnitPartialOutageData",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReportingDate = table.Column<DateTime>(type: "date", nullable: false),
                    GeneratingStationId = table.Column<int>(type: "integer", nullable: false),
                    UnitNumber = table.Column<int>(type: "integer", nullable: false),
                    UnitStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PeakGenerationMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    PeakGenerationTime = table.Column<TimeSpan>(type: "interval", nullable: true),
                    DcAtPeakGenerationMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    NormativeCapacityMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    PartialOutageMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    Reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedById = table.Column<string>(type: "text", nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastModifiedById = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitPartialOutageData", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnitPartialOutageData_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnitPartialOutageData_AspNetUsers_LastModifiedById",
                        column: x => x.LastModifiedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UnitPartialOutageData_CreatedById",
                table: "UnitPartialOutageData",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_UnitPartialOutageData_LastModifiedById",
                table: "UnitPartialOutageData",
                column: "LastModifiedById");

            migrationBuilder.CreateIndex(
                name: "IX_UnitPartialOutageData_ReportingDate_GeneratingStationId_Uni~",
                table: "UnitPartialOutageData",
                columns: new[] { "ReportingDate", "GeneratingStationId", "UnitNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UnitPartialOutageData");
        }
    }
}
