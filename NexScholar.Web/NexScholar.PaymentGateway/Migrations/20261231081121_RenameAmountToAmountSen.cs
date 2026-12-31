using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexScholar.PaymentGateway.Migrations
{
    /// <inheritdoc />
    public partial class RenameAmountToAmountSen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Amount",
                table: "GatewayTransactions");

            migrationBuilder.AddColumn<int>(
                name: "AmountSen",
                table: "GatewayTransactions",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AmountSen",
                table: "GatewayTransactions");

            migrationBuilder.AddColumn<decimal>(
                name: "Amount",
                table: "GatewayTransactions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
