using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaStore.DataAccess.Migrations
{
    public partial class AddMissingModelChanges : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Customer_Governorate already exists.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep the existing column and customer data.
        }
    }
}
