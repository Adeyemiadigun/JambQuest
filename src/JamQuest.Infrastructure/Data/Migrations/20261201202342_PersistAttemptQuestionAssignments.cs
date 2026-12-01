using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261201202342_PersistAttemptQuestionAssignments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AttemptQuestions",
            columns: table => new
            {
                AttemptId = table.Column<int>(type: "integer", nullable: false),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AttemptQuestions", x => new { x.AttemptId, x.QuestionId });
                table.ForeignKey(
                    name: "FK_AttemptQuestions_Attempts_AttemptId",
                    column: x => x.AttemptId,
                    principalTable: "Attempts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AttemptQuestions_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.Sql(@"
INSERT INTO ""AttemptQuestions"" (""AttemptId"", ""QuestionId"", ""OrderIndex"")
SELECT ""AttemptId"", ""QuestionId"",
       (ROW_NUMBER() OVER (PARTITION BY ""AttemptId"" ORDER BY ""Id"") - 1)::integer
FROM ""AttemptAnswers""
ON CONFLICT (""AttemptId"", ""QuestionId"") DO NOTHING;");

        migrationBuilder.CreateIndex(
            name: "IX_AttemptQuestions_AttemptId_OrderIndex",
            table: "AttemptQuestions",
            columns: new[] { "AttemptId", "OrderIndex" });

        migrationBuilder.CreateIndex(
            name: "IX_AttemptQuestions_QuestionId",
            table: "AttemptQuestions",
            column: "QuestionId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AttemptQuestions");
    }
}
