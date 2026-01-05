using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assignment.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDealerTargetingAndSpecificStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UploadedById",
                table: "NDCDocuments",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DealerId",
                table: "NDCApplications",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NDCDocuments_UploadedById",
                table: "NDCDocuments",
                column: "UploadedById");

            migrationBuilder.CreateIndex(
                name: "IX_NDCApplications_DealerId",
                table: "NDCApplications",
                column: "DealerId");

            migrationBuilder.AddForeignKey(
                name: "FK_NDCApplications_AspNetUsers_DealerId",
                table: "NDCApplications",
                column: "DealerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_NDCDocuments_AspNetUsers_UploadedById",
                table: "NDCDocuments",
                column: "UploadedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NDCApplications_AspNetUsers_DealerId",
                table: "NDCApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_NDCDocuments_AspNetUsers_UploadedById",
                table: "NDCDocuments");

            migrationBuilder.DropIndex(
                name: "IX_NDCDocuments_UploadedById",
                table: "NDCDocuments");

            migrationBuilder.DropIndex(
                name: "IX_NDCApplications_DealerId",
                table: "NDCApplications");

            migrationBuilder.DropColumn(
                name: "UploadedById",
                table: "NDCDocuments");

            migrationBuilder.DropColumn(
                name: "DealerId",
                table: "NDCApplications");
        }
    }
}
