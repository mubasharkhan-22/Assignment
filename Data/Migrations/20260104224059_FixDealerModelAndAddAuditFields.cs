using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assignment.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixDealerModelAndAddAuditFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dealers_AspNetUsers_AdminUserId1",
                table: "Dealers");

            migrationBuilder.DropIndex(
                name: "IX_Dealers_AdminUserId1",
                table: "Dealers");

            migrationBuilder.DropColumn(
                name: "AdminUserId1",
                table: "Dealers");

            migrationBuilder.AlterColumn<string>(
                name: "AdminUserId",
                table: "Dealers",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Dealers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "Dealers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Dealers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedDate",
                table: "Dealers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dealers_AdminUserId",
                table: "Dealers",
                column: "AdminUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Dealers_AspNetUsers_AdminUserId",
                table: "Dealers",
                column: "AdminUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dealers_AspNetUsers_AdminUserId",
                table: "Dealers");

            migrationBuilder.DropIndex(
                name: "IX_Dealers_AdminUserId",
                table: "Dealers");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Dealers");

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "Dealers");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Dealers");

            migrationBuilder.DropColumn(
                name: "UpdatedDate",
                table: "Dealers");

            migrationBuilder.AlterColumn<string>(
                name: "AdminUserId",
                table: "Dealers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "AdminUserId1",
                table: "Dealers",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Dealers_AdminUserId1",
                table: "Dealers",
                column: "AdminUserId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Dealers_AspNetUsers_AdminUserId1",
                table: "Dealers",
                column: "AdminUserId1",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
