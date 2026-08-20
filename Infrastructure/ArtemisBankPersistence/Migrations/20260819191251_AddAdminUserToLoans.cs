using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtemisBankPersistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminUserToLoans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdminUserId",
                table: "Loans",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdminUserId",
                table: "Loans");
        }
    }
}
