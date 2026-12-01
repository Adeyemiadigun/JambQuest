using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129112630_HardenSchemaAndConstraints : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AttemptAnswers_QuestionOptions_SelectedOptionId",
            table: "AttemptAnswers");

        migrationBuilder.DropForeignKey(
            name: "FK_Attempts_Subjects_SubjectId",
            table: "Attempts");

        migrationBuilder.DropForeignKey(
            name: "FK_Attempts_Subtopics_SubtopicId",
            table: "Attempts");

        migrationBuilder.DropIndex(
            name: "IX_TopicTrends_SubjectId",
            table: "TopicTrends");

        migrationBuilder.DropIndex(
            name: "IX_StudyNotes_SubtopicId",
            table: "StudyNotes");

        migrationBuilder.DropIndex(
            name: "IX_StudentTopicInsights_UserId",
            table: "StudentTopicInsights");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens");

        migrationBuilder.DropIndex(
            name: "IX_Questions_SubtopicId",
            table: "Questions");

        migrationBuilder.DropIndex(
            name: "IX_QuestionModelInstances_QuestionModelId",
            table: "QuestionModelInstances");

        migrationBuilder.DropIndex(
            name: "IX_AttemptAnswers_AttemptId",
            table: "AttemptAnswers");

        migrationBuilder.AlterColumn<DateOnly>(
            name: "LastActivityDate",
            table: "UserStreaks",
            type: "date",
            nullable: true,
            oldClrType: typeof(DateOnly),
            oldType: "date");

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "RefreshTokens",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.AddColumn<int>(
            name: "SubjectId",
            table: "QuestionModels",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // Backfill SubjectId on any pre-existing QuestionModels rows before adding FK_QuestionModels_Subjects_SubjectId.
        migrationBuilder.Sql("""
            UPDATE "QuestionModels" AS qm
            SET "SubjectId" = src."SubjectId"
            FROM (
                SELECT DISTINCT ON (qmi."QuestionModelId")
                    qmi."QuestionModelId",
                    t."SubjectId"
                FROM "QuestionModelInstances" AS qmi
                INNER JOIN "Questions" AS q ON q."Id" = qmi."QuestionId"
                INNER JOIN "Subtopics" AS st ON st."Id" = q."SubtopicId"
                INNER JOIN "Topics" AS t ON t."Id" = st."TopicId"
                ORDER BY qmi."QuestionModelId", qmi."Id"
            ) AS src
            WHERE qm."Id" = src."QuestionModelId" AND qm."SubjectId" = 0;

            DELETE FROM "QuestionModels" WHERE "SubjectId" = 0;
            """);

        // Deduplicate existing rows prior to creating new UNIQUE constraints so upgrades on populated DBs succeed safely.
        migrationBuilder.Sql("""
            DELETE FROM "TopicTrends" a USING "TopicTrends" b
            WHERE a."Id" < b."Id"
              AND a."SubjectId" = b."SubjectId"
              AND a."TopicId" = b."TopicId"
              AND a."SubtopicId" IS NOT DISTINCT FROM b."SubtopicId"
              AND a."ExamYear" = b."ExamYear";

            DELETE FROM "StudyNotes" a USING "StudyNotes" b
            WHERE a."Id" < b."Id" AND a."SubtopicId" = b."SubtopicId";

            DELETE FROM "StudentTopicInsights" a USING "StudentTopicInsights" b
            WHERE a."Id" < b."Id" AND a."UserId" = b."UserId" AND a."SubtopicId" = b."SubtopicId";

            DELETE FROM "QuestionModelInstances" a USING "QuestionModelInstances" b
            WHERE a."Id" < b."Id" AND a."QuestionModelId" = b."QuestionModelId" AND a."QuestionId" = b."QuestionId";

            DELETE FROM "AttemptAnswers" a USING "AttemptAnswers" b
            WHERE a."Id" < b."Id" AND a."AttemptId" = b."AttemptId" AND a."QuestionId" = b."QuestionId";
            """);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Attempts",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends",
            columns: new[] { "SubjectId", "TopicId", "SubtopicId", "ExamYear" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_SubtopicId",
            table: "StudyNotes",
            column: "SubtopicId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StudentTopicInsights_UserId_SubtopicId",
            table: "StudentTopicInsights",
            columns: new[] { "UserId", "SubtopicId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId_RevokedAt_ExpiresAt",
            table: "RefreshTokens",
            columns: new[] { "UserId", "RevokedAt", "ExpiresAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Questions_SubtopicId_Year",
            table: "Questions",
            columns: new[] { "SubtopicId", "Year" });

        migrationBuilder.CreateIndex(
            name: "IX_QuestionReports_Status",
            table: "QuestionReports",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModels_SubjectId",
            table: "QuestionModels",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModelInstances_QuestionModelId_QuestionId",
            table: "QuestionModelInstances",
            columns: new[] { "QuestionModelId", "QuestionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Attempts_UserId_CompletedAt_StartedAt",
            table: "Attempts",
            columns: new[] { "UserId", "CompletedAt", "StartedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswers_AttemptId_QuestionId",
            table: "AttemptAnswers",
            columns: new[] { "AttemptId", "QuestionId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_AttemptAnswers_QuestionOptions_SelectedOptionId",
            table: "AttemptAnswers",
            column: "SelectedOptionId",
            principalTable: "QuestionOptions",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_Attempts_Subjects_SubjectId",
            table: "Attempts",
            column: "SubjectId",
            principalTable: "Subjects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Attempts_Subtopics_SubtopicId",
            table: "Attempts",
            column: "SubtopicId",
            principalTable: "Subtopics",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_QuestionModels_Subjects_SubjectId",
            table: "QuestionModels",
            column: "SubjectId",
            principalTable: "Subjects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AttemptAnswers_QuestionOptions_SelectedOptionId",
            table: "AttemptAnswers");

        migrationBuilder.DropForeignKey(
            name: "FK_Attempts_Subjects_SubjectId",
            table: "Attempts");

        migrationBuilder.DropForeignKey(
            name: "FK_Attempts_Subtopics_SubtopicId",
            table: "Attempts");

        migrationBuilder.DropForeignKey(
            name: "FK_QuestionModels_Subjects_SubjectId",
            table: "QuestionModels");

        migrationBuilder.DropIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends");

        migrationBuilder.DropIndex(
            name: "IX_StudyNotes_SubtopicId",
            table: "StudyNotes");

        migrationBuilder.DropIndex(
            name: "IX_StudentTopicInsights_UserId_SubtopicId",
            table: "StudentTopicInsights");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_UserId_RevokedAt_ExpiresAt",
            table: "RefreshTokens");

        migrationBuilder.DropIndex(
            name: "IX_Questions_SubtopicId_Year",
            table: "Questions");

        migrationBuilder.DropIndex(
            name: "IX_QuestionReports_Status",
            table: "QuestionReports");

        migrationBuilder.DropIndex(
            name: "IX_QuestionModels_SubjectId",
            table: "QuestionModels");

        migrationBuilder.DropIndex(
            name: "IX_QuestionModelInstances_QuestionModelId_QuestionId",
            table: "QuestionModelInstances");

        migrationBuilder.DropIndex(
            name: "IX_Attempts_UserId_CompletedAt_StartedAt",
            table: "Attempts");

        migrationBuilder.DropIndex(
            name: "IX_AttemptAnswers_AttemptId_QuestionId",
            table: "AttemptAnswers");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "SubjectId",
            table: "QuestionModels");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "Attempts");

        migrationBuilder.AlterColumn<DateOnly>(
            name: "LastActivityDate",
            table: "UserStreaks",
            type: "date",
            nullable: false,
            defaultValue: new DateOnly(1, 1, 1),
            oldClrType: typeof(DateOnly),
            oldType: "date",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubjectId",
            table: "TopicTrends",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_SubtopicId",
            table: "StudyNotes",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentTopicInsights_UserId",
            table: "StudentTopicInsights",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Questions_SubtopicId",
            table: "Questions",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModelInstances_QuestionModelId",
            table: "QuestionModelInstances",
            column: "QuestionModelId");

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswers_AttemptId",
            table: "AttemptAnswers",
            column: "AttemptId");

        migrationBuilder.AddForeignKey(
            name: "FK_AttemptAnswers_QuestionOptions_SelectedOptionId",
            table: "AttemptAnswers",
            column: "SelectedOptionId",
            principalTable: "QuestionOptions",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Attempts_Subjects_SubjectId",
            table: "Attempts",
            column: "SubjectId",
            principalTable: "Subjects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Attempts_Subtopics_SubtopicId",
            table: "Attempts",
            column: "SubtopicId",
            principalTable: "Subtopics",
            principalColumn: "Id");
    }
}
