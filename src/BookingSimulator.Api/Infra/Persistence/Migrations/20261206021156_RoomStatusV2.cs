using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingSimulator.Api.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomStatusV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SPEC §5.4 / REQ-116: AVAILABLE không còn thuộc tám trạng thái; chuyển sang DIRTY (không READY)
            // trước khi ứng dụng đọc enum. Down không đảo dữ liệu này (rollback = restore backup).
            migrationBuilder.Sql("UPDATE [Rooms] SET [Status] = N'DIRTY' WHERE [Status] = N'AVAILABLE';");

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "RoomMoveHistories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceRoomCondition",
                table: "RoomMoveHistories",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceStatusAfter",
                table: "RoomMoveHistories",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Reason",
                table: "RoomMoveHistories");

            migrationBuilder.DropColumn(
                name: "SourceRoomCondition",
                table: "RoomMoveHistories");

            migrationBuilder.DropColumn(
                name: "SourceStatusAfter",
                table: "RoomMoveHistories");
        }
    }
}
