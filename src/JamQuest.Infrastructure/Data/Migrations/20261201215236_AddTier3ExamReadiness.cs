using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261201215236_AddTier3ExamReadiness : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AttemptAnswerErrorTags",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AttemptAnswerId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                TaggedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AttemptAnswerErrorTags", x => x.Id);
                table.ForeignKey(
                    name: "FK_AttemptAnswerErrorTags_AttemptAnswers_AttemptAnswerId",
                    column: x => x.AttemptAnswerId,
                    principalTable: "AttemptAnswers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AttemptAnswerErrorTags_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TopicPrerequisites",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                PrerequisiteTopicId = table.Column<int>(type: "integer", nullable: false),
                Strength = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TopicPrerequisites", x => x.Id);
                table.ForeignKey(
                    name: "FK_TopicPrerequisites_Topics_PrerequisiteTopicId",
                    column: x => x.PrerequisiteTopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TopicPrerequisites_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UtmeMockSummaries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AttemptId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                TargetCutoff = table.Column<int>(type: "integer", nullable: true),
                ProjectedScore = table.Column<double>(type: "double precision", nullable: false),
                GapToCutoff = table.Column<double>(type: "double precision", nullable: false),
                CutoffStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                First30Accuracy = table.Column<double>(type: "double precision", nullable: true),
                Last30Accuracy = table.Column<double>(type: "double precision", nullable: true),
                AccuracyDrop = table.Column<double>(type: "double precision", nullable: true),
                FatigueLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                TimedAnswerCount = table.Column<int>(type: "integer", nullable: false),
                SubjectBreakdownJson = table.Column<string>(type: "text", nullable: false),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UtmeMockSummaries", x => x.Id);
                table.ForeignKey(
                    name: "FK_UtmeMockSummaries_Attempts_AttemptId",
                    column: x => x.AttemptId,
                    principalTable: "Attempts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UtmeMockSummaries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswerErrorTags_AttemptAnswerId_UserId",
            table: "AttemptAnswerErrorTags",
            columns: new[] { "AttemptAnswerId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswerErrorTags_UserId",
            table: "AttemptAnswerErrorTags",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_TopicPrerequisites_PrerequisiteTopicId",
            table: "TopicPrerequisites",
            column: "PrerequisiteTopicId");

        migrationBuilder.CreateIndex(
            name: "IX_TopicPrerequisites_TopicId_PrerequisiteTopicId",
            table: "TopicPrerequisites",
            columns: new[] { "TopicId", "PrerequisiteTopicId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UtmeMockSummaries_AttemptId",
            table: "UtmeMockSummaries",
            column: "AttemptId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UtmeMockSummaries_UserId_CompletedAt",
            table: "UtmeMockSummaries",
            columns: new[] { "UserId", "CompletedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AttemptAnswerErrorTags");
        migrationBuilder.DropTable(name: "TopicPrerequisites");
        migrationBuilder.DropTable(name: "UtmeMockSummaries");
    }
}
