using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assignment.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentalClearanceFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasCompletionCertificate",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsBCCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsFinanceCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsLandCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsLegalCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPlansCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsRecordCleared",
                table: "NDCApplications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "NDCApplications",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasCompletionCertificate",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsBCCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsFinanceCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsLandCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsLegalCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsPlansCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "IsRecordCleared",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "NDCApplications");
        }
    }
}
