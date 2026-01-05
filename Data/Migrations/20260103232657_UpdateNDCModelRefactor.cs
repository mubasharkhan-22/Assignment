using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assignment.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateNDCModelRefactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "BuyerRelation",
                table: "NDCApplications",
                newName: "TransfereeRelation");

            migrationBuilder.RenameColumn(
                name: "BuyerName",
                table: "NDCApplications",
                newName: "TransfereeName");

            migrationBuilder.RenameColumn(
                name: "BuyerCNIC",
                table: "NDCApplications",
                newName: "TransfereeCNIC");

            migrationBuilder.AddColumn<string>(
                name: "AppliedDate",
                table: "NDCApplications",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LaunchingDate",
                table: "NDCApplications",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppliedDate",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "LaunchingDate",
                table: "NDCApplications");

            migrationBuilder.RenameColumn(
                name: "TransfereeRelation",
                table: "NDCApplications",
                newName: "BuyerRelation");

            migrationBuilder.RenameColumn(
                name: "TransfereeName",
                table: "NDCApplications",
                newName: "BuyerName");

            migrationBuilder.RenameColumn(
                name: "TransfereeCNIC",
                table: "NDCApplications",
                newName: "BuyerCNIC");
        }
    }
}
