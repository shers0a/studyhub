using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace proiect_dotnet.Migrations
{
    /// <inheritdoc />
    public partial class ProfileYearAndVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPrivate",
                schema: "studyhub",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "StudyYear",
                schema: "studyhub",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPrivate",
                schema: "studyhub",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "StudyYear",
                schema: "studyhub",
                table: "AspNetUsers");
        }
    }
}
