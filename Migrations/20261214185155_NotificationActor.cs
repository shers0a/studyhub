using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace proiect_dotnet.Migrations
{
    /// <inheritdoc />
    public partial class NotificationActor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActorId",
                schema: "studyhub",
                table: "Notifications",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ActorId",
                schema: "studyhub",
                table: "Notifications",
                column: "ActorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_AspNetUsers_ActorId",
                schema: "studyhub",
                table: "Notifications",
                column: "ActorId",
                principalSchema: "studyhub",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_AspNetUsers_ActorId",
                schema: "studyhub",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ActorId",
                schema: "studyhub",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ActorId",
                schema: "studyhub",
                table: "Notifications");
        }
    }
}
