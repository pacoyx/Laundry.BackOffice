using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _24dex_backend_comercial.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerSitesAndAreas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CustomerAreaId",
                table: "PickupGuides",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CustomerSiteId",
                table: "PickupGuides",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CustomerSites",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerSites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerSites_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerAreas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerSiteId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAreas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerAreas_CustomerSites_CustomerSiteId",
                        column: x => x.CustomerSiteId,
                        principalTable: "CustomerSites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PickupGuides_CustomerAreaId",
                table: "PickupGuides",
                column: "CustomerAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupGuides_CustomerSiteId",
                table: "PickupGuides",
                column: "CustomerSiteId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAreas_CustomerSiteId_Name",
                table: "CustomerAreas",
                columns: new[] { "CustomerSiteId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerSites_CustomerId_Name",
                table: "CustomerSites",
                columns: new[] { "CustomerId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PickupGuides_CustomerAreas_CustomerAreaId",
                table: "PickupGuides",
                column: "CustomerAreaId",
                principalTable: "CustomerAreas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PickupGuides_CustomerSites_CustomerSiteId",
                table: "PickupGuides",
                column: "CustomerSiteId",
                principalTable: "CustomerSites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PickupGuides_CustomerAreas_CustomerAreaId",
                table: "PickupGuides");

            migrationBuilder.DropForeignKey(
                name: "FK_PickupGuides_CustomerSites_CustomerSiteId",
                table: "PickupGuides");

            migrationBuilder.DropTable(
                name: "CustomerAreas");

            migrationBuilder.DropTable(
                name: "CustomerSites");

            migrationBuilder.DropIndex(
                name: "IX_PickupGuides_CustomerAreaId",
                table: "PickupGuides");

            migrationBuilder.DropIndex(
                name: "IX_PickupGuides_CustomerSiteId",
                table: "PickupGuides");

            migrationBuilder.DropColumn(
                name: "CustomerAreaId",
                table: "PickupGuides");

            migrationBuilder.DropColumn(
                name: "CustomerSiteId",
                table: "PickupGuides");
        }
    }
}
