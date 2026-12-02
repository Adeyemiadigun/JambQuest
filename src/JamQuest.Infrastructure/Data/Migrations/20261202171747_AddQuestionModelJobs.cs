using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261202171747_AddQuestionModelJobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>(
            name: "SubjectId",
            table: "Attempts",
            type: "integer",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.CreateTable(
            name: "QuestionModelJobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<int>(type: "integer", nullable: false),
                SimilarityThreshold = table.Column<double>(type: "double precision", nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ComputedModels = table.Column<int>(type: "integer", nullable: true),
                Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                EnqueuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestionModelJobs", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModelJobs_Status_EnqueuedAtUtc",
            table: "QuestionModelJobs",
            columns: new[] { "Status", "EnqueuedAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QuestionModelJobs");

        migrationBuilder.AlterColumn<int>(
            name: "SubjectId",
            table: "Attempts",
            type: "integer",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);
    }
}
