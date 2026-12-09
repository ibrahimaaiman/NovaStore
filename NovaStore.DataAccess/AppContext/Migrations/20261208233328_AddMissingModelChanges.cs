using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Customer_Governorate",
                table: "Orders",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Customer_Governorate",
                table: "Orders");
        }
    }
}
