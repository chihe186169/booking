using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingSimulator.Api.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignBookingEventsForInbound : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "BookingId",
                table: "BookingEvents",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateTime>(
                name: "OccurredAt",
                table: "BookingEvents",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "RoomCode",
                table: "BookingEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "BookingEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TurnoverNo",
                table: "BookingEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Backfill bản ghi outbound đã có từ payload §10.2.
            migrationBuilder.Sql(@"UPDATE BookingEvents SET
    RoomCode = ISNULL(JSON_VALUE(Payload, '$.roomCode'), ''),
    TurnoverNo = ISNULL(TRY_CAST(JSON_VALUE(Payload, '$.turnoverNo') AS int), 0),
    OccurredAt = CreatedAt,
    Source = 'SIMULATOR'
WHERE Source = '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OccurredAt",
                table: "BookingEvents");

            migrationBuilder.DropColumn(
                name: "RoomCode",
                table: "BookingEvents");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "BookingEvents");

            migrationBuilder.DropColumn(
                name: "TurnoverNo",
                table: "BookingEvents");

            migrationBuilder.AlterColumn<int>(
                name: "BookingId",
                table: "BookingEvents",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
