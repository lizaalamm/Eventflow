using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class UniversityAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentRef",
                table: "Teams",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EmailDomain",
                table: "Organizations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InviteCode",
                table: "Organizations",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentRef",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "EmailDomain",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "InviteCode",
                table: "Organizations");
        }
    }
}
