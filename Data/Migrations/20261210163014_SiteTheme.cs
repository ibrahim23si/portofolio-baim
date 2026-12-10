using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portofolio.Data.Migrations
{
    /// <inheritdoc />
    public partial class SiteTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Theme",
                table: "site_profile",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "dark");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Theme",
                table: "site_profile");
        }
    }
}
