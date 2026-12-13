using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261212171840_AddAiStudyNotes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AiGrade",
            table: "StudyNotes",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "AiGradeBreakdownJson",
            table: "StudyNotes",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "GeneratedAtUtc",
            table: "StudyNotes",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GeneratorModel",
            table: "StudyNotes",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PromptVersion",
            table: "StudyNotes",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PublishedAtUtc",
            table: "StudyNotes",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "StudyNotes",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "published");

        migrationBuilder.AddColumn<string>(
            name: "SuggestedSearchQuery",
            table: "StudyNotes",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SuggestedVideosJson",
            table: "StudyNotes",
            type: "character varying(4000)",
            maxLength: 4000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "VerifierModel",
            table: "StudyNotes",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StudentSavedStudyNotes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentSavedStudyNotes", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentSavedStudyNotes_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentSavedStudyNotes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudentStudyNotes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Content = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                KeyConcepts = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                KeyFormulas = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                WorkedExample = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                VideoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                SuggestedVideosJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                SuggestedSearchQuery = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AiGrade = table.Column<int>(type: "integer", nullable: true),
                AiGradeBreakdownJson = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                PromptVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                GeneratorModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                VerifierModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentStudyNotes", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentStudyNotes_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentStudyNotes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyNoteGenerationJobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                StudentStudyNoteId = table.Column<int>(type: "integer", nullable: true),
                RequestedByUserId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AttemptCount = table.Column<int>(type: "integer", nullable: false),
                FinalScore = table.Column<int>(type: "integer", nullable: true),
                Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                EnqueuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyNoteGenerationJobs", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StudentSavedStudyNotes_TopicId",
            table: "StudentSavedStudyNotes",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentSavedStudyNotes_UserId_CreatedAtUtc",
            table: "StudentSavedStudyNotes",
            columns: new[] { "UserId", "CreatedAtUtc" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_StudentSavedStudyNotes_UserId_TopicId",
            table: "StudentSavedStudyNotes",
            columns: new[] { "UserId", "TopicId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StudentStudyNotes_TopicId",
            table: "StudentStudyNotes",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentStudyNotes_UserId_CreatedAtUtc",
            table: "StudentStudyNotes",
            columns: new[] { "UserId", "CreatedAtUtc" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_StudentStudyNotes_UserId_TopicId",
            table: "StudentStudyNotes",
            columns: new[] { "UserId", "TopicId" });

        migrationBuilder.CreateIndex(
            name: "IX_StudyNoteGenerationJobs_RequestedByUserId_EnqueuedAtUtc",
            table: "StudyNoteGenerationJobs",
            columns: new[] { "RequestedByUserId", "EnqueuedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_StudyNoteGenerationJobs_Status_EnqueuedAtUtc",
            table: "StudyNoteGenerationJobs",
            columns: new[] { "Status", "EnqueuedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_StudyNoteGenerationJobs_TopicId_Kind_Status",
            table: "StudyNoteGenerationJobs",
            columns: new[] { "TopicId", "Kind", "Status" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentSavedStudyNotes");

        migrationBuilder.DropTable(
            name: "StudentStudyNotes");

        migrationBuilder.DropTable(
            name: "StudyNoteGenerationJobs");

        migrationBuilder.DropColumn(
            name: "AiGrade",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "AiGradeBreakdownJson",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "GeneratedAtUtc",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "GeneratorModel",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "PromptVersion",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "PublishedAtUtc",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "SuggestedSearchQuery",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "SuggestedVideosJson",
            table: "StudyNotes");

        migrationBuilder.DropColumn(
            name: "VerifierModel",
            table: "StudyNotes");
    }
}
