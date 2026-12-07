using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingSimulator.Api.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HotelOpsIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "Rooms",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CleaningStatus",
                table: "Rooms",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FloorName",
                table: "Rooms",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "HotelOpsBranchId",
                table: "Rooms",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "HotelOpsRoomId",
                table: "Rooms",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RoomTypeName",
                table: "Rooms",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HotelOpsOperations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BookingCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    BranchCode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    RoomCode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TargetRoomId = table.Column<int>(type: "int", nullable: true),
                    TargetRoomCode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    CommandJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StepsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HotelOpsOperations", x => x.OperationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_HotelOpsRoomId",
                table: "Rooms",
                column: "HotelOpsRoomId",
                unique: true,
                filter: "[HotelOpsRoomId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HotelOpsOperations_Status_CreatedAt",
                table: "HotelOpsOperations",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HotelOpsOperations");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_HotelOpsRoomId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "CleaningStatus",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "FloorName",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "HotelOpsBranchId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "HotelOpsRoomId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "RoomTypeName",
                table: "Rooms");
        }
    }
}
