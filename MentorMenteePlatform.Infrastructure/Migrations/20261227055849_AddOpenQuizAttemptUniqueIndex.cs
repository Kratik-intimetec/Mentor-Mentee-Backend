using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MentorMenteePlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOpenQuizAttemptUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_QuizAttempts_UserId_Open",
                table: "QuizAttempts",
                column: "UserId",
                unique: true,
                filter: "[SubmittedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuizAttempts_UserId_Open",
                table: "QuizAttempts");
        }
    }
}
