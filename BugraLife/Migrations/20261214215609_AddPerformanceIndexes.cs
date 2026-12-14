using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BugraLife.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PlannedToDos_plannedtodo_done_plannedtodo_date",
                table: "PlannedToDos",
                columns: new[] { "plannedtodo_done", "plannedtodo_date" });

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_income_date",
                table: "Incomes",
                column: "income_date");

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_is_bankmovement_income_date",
                table: "Incomes",
                columns: new[] { "is_bankmovement", "income_date" });

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_expense_date",
                table: "Expenses",
                column: "expense_date");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_is_bankmovement_expense_date",
                table: "Expenses",
                columns: new[] { "is_bankmovement", "expense_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlannedToDos_plannedtodo_done_plannedtodo_date",
                table: "PlannedToDos");

            migrationBuilder.DropIndex(
                name: "IX_Incomes_income_date",
                table: "Incomes");

            migrationBuilder.DropIndex(
                name: "IX_Incomes_is_bankmovement_income_date",
                table: "Incomes");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_expense_date",
                table: "Expenses");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_is_bankmovement_expense_date",
                table: "Expenses");
        }
    }
}
