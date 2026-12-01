using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261201134921_TopicTrendNullsNotDistinct : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends");

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends",
            columns: new[] { "SubjectId", "TopicId", "SubtopicId", "ExamYear" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends");

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubjectId_TopicId_SubtopicId_ExamYear",
            table: "TopicTrends",
            columns: new[] { "SubjectId", "TopicId", "SubtopicId", "ExamYear" },
            unique: true);
    }
}
