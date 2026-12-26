using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MentorMenteePlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedbackUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Feedback_SessionId_FromUserId_ToUserId",
                table: "Feedback",
                columns: new[] { "SessionId", "FromUserId", "ToUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Feedback_SessionId_FromUserId_ToUserId",
                table: "Feedback");
        }
    }
}
