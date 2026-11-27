using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cardex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMicrosoftObjectId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MicrosoftObjectId",
                table: "Users",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Users_MicrosoftObjectId",
                table: "Users",
                column: "MicrosoftObjectId",
                unique: true,
                filter: "[MicrosoftObjectId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Users_MicrosoftObjectId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MicrosoftObjectId",
                table: "Users");
        }
    }
}
