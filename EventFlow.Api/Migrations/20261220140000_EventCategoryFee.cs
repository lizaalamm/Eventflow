using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class EventCategoryFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Events",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "Fee",
                table: "Events",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 0m);

            // Existing events keep a sensible category so the student filters work.
            migrationBuilder.Sql("UPDATE \"Events\" SET \"Category\" = 'Seminars' WHERE \"Category\" = '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Category", table: "Events");
            migrationBuilder.DropColumn(name: "Fee", table: "Events");
        }
    }
}
