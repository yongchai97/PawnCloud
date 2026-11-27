using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PawnCloud.Migrations
{
    /// <inheritdoc />
    public partial class addedrepawn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "totalService",
                table: "RedeemRecords");

            migrationBuilder.CreateTable(
                name: "RepawnRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    repawnDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    numberOfTickets = table.Column<int>(type: "int", nullable: false),
                    totalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    totalCustody = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    totalServiceCharge = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    grandTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepawnRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RepawnRecordPayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    RepawnRecord = table.Column<int>(type: "int", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaymentMethod = table.Column<int>(type: "int", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepawnRecordPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepawnRecordPayments_RepawnRecords_RepawnRecord",
                        column: x => x.RepawnRecord,
                        principalTable: "RepawnRecords",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RepawnRecordTickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    PawnTicket = table.Column<int>(type: "int", nullable: true),
                    RepawnRecord = table.Column<int>(type: "int", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepawnRecordTickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepawnRecordTickets_PawnTickets_PawnTicket",
                        column: x => x.PawnTicket,
                        principalTable: "PawnTickets",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RepawnRecordTickets_RepawnRecords_RepawnRecord",
                        column: x => x.RepawnRecord,
                        principalTable: "RepawnRecords",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepawnRecordPayments_RepawnRecord",
                table: "RepawnRecordPayments",
                column: "RepawnRecord");

            migrationBuilder.CreateIndex(
                name: "IX_RepawnRecordTickets_PawnTicket",
                table: "RepawnRecordTickets",
                column: "PawnTicket");

            migrationBuilder.CreateIndex(
                name: "IX_RepawnRecordTickets_RepawnRecord",
                table: "RepawnRecordTickets",
                column: "RepawnRecord");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepawnRecordPayments");

            migrationBuilder.DropTable(
                name: "RepawnRecordTickets");

            migrationBuilder.DropTable(
                name: "RepawnRecords");

            migrationBuilder.AddColumn<decimal>(
                name: "totalService",
                table: "RedeemRecords",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
