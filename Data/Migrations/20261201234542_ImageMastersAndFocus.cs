using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portofolio.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImageMastersAndFocus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "OgFocusX",
                table: "site_profile",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<float>(
                name: "OgFocusY",
                table: "site_profile",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<Guid>(
                name: "OgImageMasterId",
                table: "site_profile",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "ImageFocusX",
                table: "projects",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<float>(
                name: "ImageFocusY",
                table: "projects",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageMasterId",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_site_profile_OgImageMasterId",
                table: "site_profile",
                column: "OgImageMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_projects_ImageMasterId",
                table: "projects",
                column: "ImageMasterId");

            migrationBuilder.AddForeignKey(
                name: "FK_projects_files_ImageMasterId",
                table: "projects",
                column: "ImageMasterId",
                principalTable: "files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_site_profile_files_OgImageMasterId",
                table: "site_profile",
                column: "OgImageMasterId",
                principalTable: "files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_projects_files_ImageMasterId",
                table: "projects");

            migrationBuilder.DropForeignKey(
                name: "FK_site_profile_files_OgImageMasterId",
                table: "site_profile");

            migrationBuilder.DropIndex(
                name: "IX_site_profile_OgImageMasterId",
                table: "site_profile");

            migrationBuilder.DropIndex(
                name: "IX_projects_ImageMasterId",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "OgFocusX",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "OgFocusY",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "OgImageMasterId",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "ImageFocusX",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ImageFocusY",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ImageMasterId",
                table: "projects");
        }
    }
}
