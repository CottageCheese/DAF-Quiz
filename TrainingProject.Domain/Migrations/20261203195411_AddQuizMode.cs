using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainingProject.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AnonymousResults",
                table: "Quizzes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Mode",
                table: "Quizzes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PassingScorePercent",
                table: "Quizzes",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnonymousResults",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "PassingScorePercent",
                table: "Quizzes");
        }
    }
}
