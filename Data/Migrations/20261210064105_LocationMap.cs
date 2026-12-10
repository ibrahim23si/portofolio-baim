using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portofolio.Data.Migrations
{
    /// <inheritdoc />
    public partial class LocationMap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "site_profile",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "site_profile",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemoteNote",
                table: "site_profile",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "ShowMap",
                table: "site_profile",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "RemoteNote",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "ShowMap",
                table: "site_profile");
        }
    }
}
