using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portofolio.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProfilePhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PhotoFileId",
                table: "site_profile",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "PhotoFocusX",
                table: "site_profile",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<float>(
                name: "PhotoFocusY",
                table: "site_profile",
                type: "real",
                nullable: false,
                defaultValue: 0.5f);

            migrationBuilder.AddColumn<Guid>(
                name: "PhotoMasterId",
                table: "site_profile",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_site_profile_PhotoFileId",
                table: "site_profile",
                column: "PhotoFileId");

            migrationBuilder.CreateIndex(
                name: "IX_site_profile_PhotoMasterId",
                table: "site_profile",
                column: "PhotoMasterId");

            migrationBuilder.AddForeignKey(
                name: "FK_site_profile_files_PhotoFileId",
                table: "site_profile",
                column: "PhotoFileId",
                principalTable: "files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_site_profile_files_PhotoMasterId",
                table: "site_profile",
                column: "PhotoMasterId",
                principalTable: "files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_site_profile_files_PhotoFileId",
                table: "site_profile");

            migrationBuilder.DropForeignKey(
                name: "FK_site_profile_files_PhotoMasterId",
                table: "site_profile");

            migrationBuilder.DropIndex(
                name: "IX_site_profile_PhotoFileId",
                table: "site_profile");

            migrationBuilder.DropIndex(
                name: "IX_site_profile_PhotoMasterId",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "PhotoFileId",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "PhotoFocusX",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "PhotoFocusY",
                table: "site_profile");

            migrationBuilder.DropColumn(
                name: "PhotoMasterId",
                table: "site_profile");
        }
    }
}
