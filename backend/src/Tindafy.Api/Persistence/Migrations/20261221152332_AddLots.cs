using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tindafy.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Lots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(14,3)", precision: 14, scale: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lots_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lots_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lots_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lots_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_LotId",
                table: "StockMovements",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_BranchId",
                table: "Lots",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_OrganizationId_BranchId_ExpiryDate",
                table: "Lots",
                columns: new[] { "OrganizationId", "BranchId", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Lots_OrganizationId_BranchId_ProductId_ExpiryDate",
                table: "Lots",
                columns: new[] { "OrganizationId", "BranchId", "ProductId", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Lots_OrganizationId_BranchId_ProductId_LotCode",
                table: "Lots",
                columns: new[] { "OrganizationId", "BranchId", "ProductId", "LotCode" },
                unique: true,
                filter: "\"ProductVariantId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_OrganizationId_BranchId_ProductId_ProductVariantId_Lot~",
                table: "Lots",
                columns: new[] { "OrganizationId", "BranchId", "ProductId", "ProductVariantId", "LotCode" },
                unique: true,
                filter: "\"ProductVariantId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_ProductId",
                table: "Lots",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Lots_ProductVariantId",
                table: "Lots",
                column: "ProductVariantId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_Lots_LotId",
                table: "StockMovements",
                column: "LotId",
                principalTable: "Lots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_Lots_LotId",
                table: "StockMovements");

            migrationBuilder.DropTable(
                name: "Lots");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_LotId",
                table: "StockMovements");
        }
    }
}
