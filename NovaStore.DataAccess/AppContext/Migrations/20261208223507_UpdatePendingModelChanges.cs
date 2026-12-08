using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaStore.DataAccess.Migrations
{
    public partial class UpdatePendingModelChanges : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Customer_Governorate already exists in the database.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep the existing column and customer data.
        }
    }
}
