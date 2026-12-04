using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainingProject.Domain.Migrations
{
    /// <inheritdoc />
    public partial class RenameQuizToTraining : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Quizzes_QuizId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_QuizAttemptAnswers_Answers_SelectedAnswerId",
                table: "QuizAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_QuizAttemptAnswers_Questions_QuestionId",
                table: "QuizAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_QuizAttemptAnswers_QuizAttempts_AttemptId",
                table: "QuizAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_QuizAttempts_AspNetUsers_UserId",
                table: "QuizAttempts");

            migrationBuilder.DropForeignKey(
                name: "FK_QuizAttempts_Quizzes_QuizId",
                table: "QuizAttempts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Quizzes",
                table: "Quizzes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_QuizAttempts",
                table: "QuizAttempts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_QuizAttemptAnswers",
                table: "QuizAttemptAnswers");

            migrationBuilder.RenameTable(
                name: "Quizzes",
                newName: "Trainings");

            migrationBuilder.RenameTable(
                name: "QuizAttempts",
                newName: "TrainingAttempts");

            migrationBuilder.RenameTable(
                name: "QuizAttemptAnswers",
                newName: "TrainingAttemptAnswers");

            migrationBuilder.RenameColumn(
                name: "QuizTitle",
                table: "TrainingAuditLogs",
                newName: "TrainingTitle");

            migrationBuilder.RenameColumn(
                name: "QuizId",
                table: "TrainingAuditLogs",
                newName: "TrainingId");

            migrationBuilder.RenameColumn(
                name: "QuizId",
                table: "Questions",
                newName: "TrainingId");

            migrationBuilder.RenameIndex(
                name: "IX_Questions_QuizId",
                table: "Questions",
                newName: "IX_Questions_TrainingId");

            migrationBuilder.RenameIndex(
                name: "IX_Quizzes_PublishedAt",
                table: "Trainings",
                newName: "IX_Trainings_PublishedAt");

            migrationBuilder.RenameColumn(
                name: "QuizId",
                table: "TrainingAttempts",
                newName: "TrainingId");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttempts_UserId",
                table: "TrainingAttempts",
                newName: "IX_TrainingAttempts_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttempts_QuizId",
                table: "TrainingAttempts",
                newName: "IX_TrainingAttempts_TrainingId");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttempts_CompletedAt",
                table: "TrainingAttempts",
                newName: "IX_TrainingAttempts_CompletedAt");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttemptAnswers_SelectedAnswerId",
                table: "TrainingAttemptAnswers",
                newName: "IX_TrainingAttemptAnswers_SelectedAnswerId");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttemptAnswers_QuestionId",
                table: "TrainingAttemptAnswers",
                newName: "IX_TrainingAttemptAnswers_QuestionId");

            migrationBuilder.RenameIndex(
                name: "IX_QuizAttemptAnswers_AttemptId",
                table: "TrainingAttemptAnswers",
                newName: "IX_TrainingAttemptAnswers_AttemptId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Trainings",
                table: "Trainings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TrainingAttempts",
                table: "TrainingAttempts",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TrainingAttemptAnswers",
                table: "TrainingAttemptAnswers",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Trainings_TrainingId",
                table: "Questions",
                column: "TrainingId",
                principalTable: "Trainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingAttemptAnswers_Answers_SelectedAnswerId",
                table: "TrainingAttemptAnswers",
                column: "SelectedAnswerId",
                principalTable: "Answers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingAttemptAnswers_Questions_QuestionId",
                table: "TrainingAttemptAnswers",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingAttemptAnswers_TrainingAttempts_AttemptId",
                table: "TrainingAttemptAnswers",
                column: "AttemptId",
                principalTable: "TrainingAttempts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingAttempts_AspNetUsers_UserId",
                table: "TrainingAttempts",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingAttempts_Trainings_TrainingId",
                table: "TrainingAttempts",
                column: "TrainingId",
                principalTable: "Trainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Trainings_TrainingId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_TrainingAttemptAnswers_Answers_SelectedAnswerId",
                table: "TrainingAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_TrainingAttemptAnswers_Questions_QuestionId",
                table: "TrainingAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_TrainingAttemptAnswers_TrainingAttempts_AttemptId",
                table: "TrainingAttemptAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_TrainingAttempts_AspNetUsers_UserId",
                table: "TrainingAttempts");

            migrationBuilder.DropForeignKey(
                name: "FK_TrainingAttempts_Trainings_TrainingId",
                table: "TrainingAttempts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Trainings",
                table: "Trainings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TrainingAttempts",
                table: "TrainingAttempts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TrainingAttemptAnswers",
                table: "TrainingAttemptAnswers");

            migrationBuilder.RenameTable(
                name: "Trainings",
                newName: "Quizzes");

            migrationBuilder.RenameTable(
                name: "TrainingAttempts",
                newName: "QuizAttempts");

            migrationBuilder.RenameTable(
                name: "TrainingAttemptAnswers",
                newName: "QuizAttemptAnswers");

            migrationBuilder.RenameColumn(
                name: "TrainingTitle",
                table: "TrainingAuditLogs",
                newName: "QuizTitle");

            migrationBuilder.RenameColumn(
                name: "TrainingId",
                table: "TrainingAuditLogs",
                newName: "QuizId");

            migrationBuilder.RenameColumn(
                name: "TrainingId",
                table: "Questions",
                newName: "QuizId");

            migrationBuilder.RenameIndex(
                name: "IX_Questions_TrainingId",
                table: "Questions",
                newName: "IX_Questions_QuizId");

            migrationBuilder.RenameIndex(
                name: "IX_Trainings_PublishedAt",
                table: "Quizzes",
                newName: "IX_Quizzes_PublishedAt");

            migrationBuilder.RenameColumn(
                name: "TrainingId",
                table: "QuizAttempts",
                newName: "QuizId");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttempts_UserId",
                table: "QuizAttempts",
                newName: "IX_QuizAttempts_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttempts_TrainingId",
                table: "QuizAttempts",
                newName: "IX_QuizAttempts_QuizId");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttempts_CompletedAt",
                table: "QuizAttempts",
                newName: "IX_QuizAttempts_CompletedAt");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttemptAnswers_SelectedAnswerId",
                table: "QuizAttemptAnswers",
                newName: "IX_QuizAttemptAnswers_SelectedAnswerId");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttemptAnswers_QuestionId",
                table: "QuizAttemptAnswers",
                newName: "IX_QuizAttemptAnswers_QuestionId");

            migrationBuilder.RenameIndex(
                name: "IX_TrainingAttemptAnswers_AttemptId",
                table: "QuizAttemptAnswers",
                newName: "IX_QuizAttemptAnswers_AttemptId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Quizzes",
                table: "Quizzes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_QuizAttempts",
                table: "QuizAttempts",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_QuizAttemptAnswers",
                table: "QuizAttemptAnswers",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Quizzes_QuizId",
                table: "Questions",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_QuizAttemptAnswers_Answers_SelectedAnswerId",
                table: "QuizAttemptAnswers",
                column: "SelectedAnswerId",
                principalTable: "Answers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_QuizAttemptAnswers_Questions_QuestionId",
                table: "QuizAttemptAnswers",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_QuizAttemptAnswers_QuizAttempts_AttemptId",
                table: "QuizAttemptAnswers",
                column: "AttemptId",
                principalTable: "QuizAttempts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_QuizAttempts_AspNetUsers_UserId",
                table: "QuizAttempts",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_QuizAttempts_Quizzes_QuizId",
                table: "QuizAttempts",
                column: "QuizId",
                principalTable: "Quizzes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
