using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cardex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssistantNoApproverSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAssistant",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NoApproverNeeded",
                table: "CardRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_CardRequests_HolderEmail",
                table: "CardRequests",
                column: "Email");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CardRequests_HolderEmail",
                table: "CardRequests");

            migrationBuilder.DropColumn(
                name: "IsAssistant",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NoApproverNeeded",
                table: "CardRequests");
        }
    }
}
