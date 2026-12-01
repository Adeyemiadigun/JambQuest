using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261201212650_AddMistakeBankTier2 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AttemptType",
            table: "Attempts",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "normal");

        migrationBuilder.AddColumn<int>(
            name: "SourceAttemptId",
            table: "Attempts",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Attempts_SourceAttemptId",
            table: "Attempts",
            column: "SourceAttemptId");

        migrationBuilder.AddForeignKey(
            name: "FK_Attempts_Attempts_SourceAttemptId",
            table: "Attempts",
            column: "SourceAttemptId",
            principalTable: "Attempts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddColumn<string>(
            name: "SourceRole",
            table: "AttemptQuestions",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "missed");

        migrationBuilder.AddColumn<int>(
            name: "SourceMistakeEntryId",
            table: "AttemptQuestions",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttemptQuestions_SourceMistakeEntryId",
            table: "AttemptQuestions",
            column: "SourceMistakeEntryId");

        migrationBuilder.AddForeignKey(
            name: "FK_AttemptQuestions_MistakeBankEntries_SourceMistakeEntryId",
            table: "AttemptQuestions",
            column: "SourceMistakeEntryId",
            principalTable: "MistakeBankEntries",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.CreateTable(
            name: "MistakeBankEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ConsecutiveCorrect = table.Column<int>(type: "integer", nullable: false),
                LastCorrectUtcDate = table.Column<DateOnly>(type: "date", nullable: true),
                TimesMissed = table.Column<int>(type: "integer", nullable: false),
                RelapseCount = table.Column<int>(type: "integer", nullable: false),
                FirstMissedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastMissedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastCorrectAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MistakeBankEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_MistakeBankEntries_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MistakeBankEntries_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MistakeBankEntries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MistakeBankEntries_QuestionId",
            table: "MistakeBankEntries",
            column: "QuestionId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeBankEntries_TopicId",
            table: "MistakeBankEntries",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeBankEntries_UserId_QuestionId",
            table: "MistakeBankEntries",
            columns: new[] { "UserId", "QuestionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MistakeBankEntries_UserId_Status_ConsecutiveCorrect",
            table: "MistakeBankEntries",
            columns: new[] { "UserId", "Status", "ConsecutiveCorrect" });

        migrationBuilder.CreateIndex(
            name: "IX_MistakeBankEntries_UserId_Status_LastMissedAt",
            table: "MistakeBankEntries",
            columns: new[] { "UserId", "Status", "LastMissedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AttemptQuestions_MistakeBankEntries_SourceMistakeEntryId",
            table: "AttemptQuestions");

        migrationBuilder.DropIndex(
            name: "IX_AttemptQuestions_SourceMistakeEntryId",
            table: "AttemptQuestions");

        migrationBuilder.DropColumn(name: "SourceMistakeEntryId", table: "AttemptQuestions");
        migrationBuilder.DropColumn(name: "SourceRole", table: "AttemptQuestions");

        migrationBuilder.DropForeignKey(
            name: "FK_Attempts_Attempts_SourceAttemptId",
            table: "Attempts");

        migrationBuilder.DropIndex(
            name: "IX_Attempts_SourceAttemptId",
            table: "Attempts");

        migrationBuilder.DropColumn(name: "SourceAttemptId", table: "Attempts");
        migrationBuilder.DropColumn(name: "AttemptType", table: "Attempts");

        migrationBuilder.DropTable(
            name: "MistakeBankEntries");
    }
}
