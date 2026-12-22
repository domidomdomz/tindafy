using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tindafy.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleSyncBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SaleSyncBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequestedCount = table.Column<int>(type: "integer", nullable: false),
                    AcceptedCount = table.Column<int>(type: "integer", nullable: false),
                    DuplicateCount = table.Column<int>(type: "integer", nullable: false),
                    RejectedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleSyncBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleSyncBatches_AspNetUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleSyncBatches_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleSyncBatches_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleSyncBatchItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleSyncBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientSaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleSyncBatchItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleSyncBatchItems_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleSyncBatchItems_SaleSyncBatches_SaleSyncBatchId",
                        column: x => x.SaleSyncBatchId,
                        principalTable: "SaleSyncBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatches_ActorUserId",
                table: "SaleSyncBatches",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatches_BranchId",
                table: "SaleSyncBatches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatches_OrganizationId_BranchId_ReceivedAt",
                table: "SaleSyncBatches",
                columns: new[] { "OrganizationId", "BranchId", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatches_OrganizationId_ReceivedAt",
                table: "SaleSyncBatches",
                columns: new[] { "OrganizationId", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatchItems_OrganizationId_ClientSaleId",
                table: "SaleSyncBatchItems",
                columns: new[] { "OrganizationId", "ClientSaleId" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatchItems_OrganizationId_SaleSyncBatchId",
                table: "SaleSyncBatchItems",
                columns: new[] { "OrganizationId", "SaleSyncBatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleSyncBatchItems_SaleSyncBatchId",
                table: "SaleSyncBatchItems",
                column: "SaleSyncBatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SaleSyncBatchItems");

            migrationBuilder.DropTable(
                name: "SaleSyncBatches");
        }
    }
}
