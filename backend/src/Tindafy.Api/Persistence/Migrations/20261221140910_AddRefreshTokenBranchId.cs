using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tindafy.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefreshTokenBranchId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "RefreshTokens",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "RefreshTokens");
        }
    }
}
