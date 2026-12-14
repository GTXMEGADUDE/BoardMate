using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BoardMate.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantSexAndUserReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Sex",
                table: "Tenants",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "UpdatedByUserId",
                table: "RoomPlans",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReceivedByUserId",
                table: "Payments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PostedByUserId",
                table: "Notices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordedByUserId",
                table: "MeterReadings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MoveOutRoomId",
                table: "Bills",
                type: "int",
                nullable: true);

            // Keep who received, recorded, posted or updated each record:
            // copy the old usernames to the new account ids before the old columns are removed
            migrationBuilder.Sql("UPDATE Payments p JOIN Users u ON u.Username = p.ReceivedBy SET p.ReceivedByUserId = u.Id;");
            migrationBuilder.Sql("UPDATE MeterReadings r JOIN Users u ON u.Username = r.RecordedBy SET r.RecordedByUserId = u.Id;");
            migrationBuilder.Sql("UPDATE Notices n JOIN Users u ON u.Username = n.PostedBy SET n.PostedByUserId = u.Id;");
            migrationBuilder.Sql("UPDATE RoomPlans p JOIN Users u ON u.Username = p.UpdatedBy SET p.UpdatedByUserId = u.Id;");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "RoomPlans");

            migrationBuilder.DropColumn(
                name: "ReceivedBy",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PostedBy",
                table: "Notices");

            migrationBuilder.DropColumn(
                name: "RecordedBy",
                table: "MeterReadings");

            migrationBuilder.CreateIndex(
                name: "IX_RoomPlans_UpdatedByUserId",
                table: "RoomPlans",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReceivedByUserId",
                table: "Payments",
                column: "ReceivedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notices_PostedByUserId",
                table: "Notices",
                column: "PostedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MeterReadings_RecordedByUserId",
                table: "MeterReadings",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_MoveOutRoomId",
                table: "Bills",
                column: "MoveOutRoomId");

            migrationBuilder.AddForeignKey(
                name: "FK_Bills_Rooms_MoveOutRoomId",
                table: "Bills",
                column: "MoveOutRoomId",
                principalTable: "Rooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MeterReadings_Users_RecordedByUserId",
                table: "MeterReadings",
                column: "RecordedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notices_Users_PostedByUserId",
                table: "Notices",
                column: "PostedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Users_ReceivedByUserId",
                table: "Payments",
                column: "ReceivedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RoomPlans_Users_UpdatedByUserId",
                table: "RoomPlans",
                column: "UpdatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bills_Rooms_MoveOutRoomId",
                table: "Bills");

            migrationBuilder.DropForeignKey(
                name: "FK_MeterReadings_Users_RecordedByUserId",
                table: "MeterReadings");

            migrationBuilder.DropForeignKey(
                name: "FK_Notices_Users_PostedByUserId",
                table: "Notices");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Users_ReceivedByUserId",
                table: "Payments");

            migrationBuilder.DropForeignKey(
                name: "FK_RoomPlans_Users_UpdatedByUserId",
                table: "RoomPlans");

            migrationBuilder.DropIndex(
                name: "IX_RoomPlans_UpdatedByUserId",
                table: "RoomPlans");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ReceivedByUserId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Notices_PostedByUserId",
                table: "Notices");

            migrationBuilder.DropIndex(
                name: "IX_MeterReadings_RecordedByUserId",
                table: "MeterReadings");

            migrationBuilder.DropIndex(
                name: "IX_Bills_MoveOutRoomId",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "Sex",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "RoomPlans");

            migrationBuilder.DropColumn(
                name: "ReceivedByUserId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PostedByUserId",
                table: "Notices");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "MeterReadings");

            migrationBuilder.DropColumn(
                name: "MoveOutRoomId",
                table: "Bills");

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "RoomPlans",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceivedBy",
                table: "Payments",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostedBy",
                table: "Notices",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecordedBy",
                table: "MeterReadings",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true);
        }
    }
}
