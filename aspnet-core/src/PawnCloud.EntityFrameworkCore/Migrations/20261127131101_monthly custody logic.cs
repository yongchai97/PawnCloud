using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PawnCloud.Migrations
{
    /// <inheritdoc />
    public partial class monthlycustodylogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "monthDifference",
                table: "RepawnRecordTickets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "monthDifference",
                table: "RedeemRecordTickets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "monthDifference",
                table: "PawnTickets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "PawnTickets",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "monthDifference",
                table: "RepawnRecordTickets");

            migrationBuilder.DropColumn(
                name: "monthDifference",
                table: "RedeemRecordTickets");

            migrationBuilder.DropColumn(
                name: "monthDifference",
                table: "PawnTickets");

            migrationBuilder.DropColumn(
                name: "status",
                table: "PawnTickets");
        }
    }
}
