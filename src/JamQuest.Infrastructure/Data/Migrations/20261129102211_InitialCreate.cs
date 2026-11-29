using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129102211_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "QuestionModels",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ModelName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                TotalOccurrences = table.Column<int>(type: "integer", nullable: false),
                FirstYearSeen = table.Column<int>(type: "integer", nullable: false),
                LastYearSeen = table.Column<int>(type: "integer", nullable: false),
                AvgYearsBetween = table.Column<double>(type: "double precision", nullable: false),
                DifficultyProfile = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestionModels", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Subjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subjects", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Student")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Topics",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SubjectId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Topics", x => x.Id);
                table.ForeignKey(
                    name: "FK_Topics_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ReplacedByTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserStreaks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                CurrentStreak = table.Column<int>(type: "integer", nullable: false),
                LongestStreak = table.Column<int>(type: "integer", nullable: false),
                LastActivityDate = table.Column<DateOnly>(type: "date", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserStreaks", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserStreaks_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Subtopics",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subtopics", x => x.Id);
                table.ForeignKey(
                    name: "FK_Subtopics_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Attempts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                SubjectId = table.Column<int>(type: "integer", nullable: false),
                SubtopicId = table.Column<int>(type: "integer", nullable: true),
                Score = table.Column<int>(type: "integer", nullable: false),
                TotalQuestions = table.Column<int>(type: "integer", nullable: false),
                TimeLimitMinutes = table.Column<int>(type: "integer", nullable: false),
                TimeSpentSeconds = table.Column<int>(type: "integer", nullable: false),
                StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Attempts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Attempts_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Attempts_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Attempts_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Questions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SubtopicId = table.Column<int>(type: "integer", nullable: false),
                QuestionText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Explanation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Difficulty = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Year = table.Column<int>(type: "integer", nullable: true),
                Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ExamReference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                HasDiagram = table.Column<bool>(type: "boolean", nullable: false),
                DiagramDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Questions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Questions_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudentTopicInsights",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                SubtopicId = table.Column<int>(type: "integer", nullable: false),
                MasteryScore = table.Column<int>(type: "integer", nullable: false),
                TopicRecurrenceRate = table.Column<double>(type: "double precision", nullable: false),
                YearsSinceLastAppearance = table.Column<int>(type: "integer", nullable: false),
                PredictedLikelihoodNextExam = table.Column<double>(type: "double precision", nullable: false),
                RecommendedFocus = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentTopicInsights", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentTopicInsights_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentTopicInsights_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyNotes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SubtopicId = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Content = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                KeyConcepts = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                KeyFormulas = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                WorkedExample = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                VideoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsAiGenerated = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyNotes", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyNotes_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SubtopicMasteries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                SubtopicId = table.Column<int>(type: "integer", nullable: false),
                BestScore = table.Column<int>(type: "integer", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                MasteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SubtopicMasteries", x => x.Id);
                table.ForeignKey(
                    name: "FK_SubtopicMasteries_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SubtopicMasteries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TopicTrends",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SubjectId = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                SubtopicId = table.Column<int>(type: "integer", nullable: true),
                ExamYear = table.Column<int>(type: "integer", nullable: false),
                QuestionCount = table.Column<int>(type: "integer", nullable: false),
                RecurrenceRate = table.Column<double>(type: "double precision", nullable: false),
                ComputedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TopicTrends", x => x.Id);
                table.ForeignKey(
                    name: "FK_TopicTrends_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TopicTrends_Subtopics_SubtopicId",
                    column: x => x.SubtopicId,
                    principalTable: "Subtopics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_TopicTrends_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "QuestionModelInstances",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                QuestionModelId = table.Column<int>(type: "integer", nullable: false),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                ExamYear = table.Column<int>(type: "integer", nullable: false),
                VariationType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestionModelInstances", x => x.Id);
                table.ForeignKey(
                    name: "FK_QuestionModelInstances_QuestionModels_QuestionModelId",
                    column: x => x.QuestionModelId,
                    principalTable: "QuestionModels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_QuestionModelInstances_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "QuestionOptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                OptionLetter = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                OptionText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                IsCorrect = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestionOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_QuestionOptions_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "QuestionReports",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: true),
                Reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestionReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_QuestionReports_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_QuestionReports_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "AttemptAnswers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AttemptId = table.Column<int>(type: "integer", nullable: false),
                QuestionId = table.Column<int>(type: "integer", nullable: false),
                SelectedOptionId = table.Column<int>(type: "integer", nullable: true),
                IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                TimeTakenSeconds = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AttemptAnswers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AttemptAnswers_Attempts_AttemptId",
                    column: x => x.AttemptId,
                    principalTable: "Attempts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AttemptAnswers_QuestionOptions_SelectedOptionId",
                    column: x => x.SelectedOptionId,
                    principalTable: "QuestionOptions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AttemptAnswers_Questions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "Questions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswers_AttemptId",
            table: "AttemptAnswers",
            column: "AttemptId");

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswers_QuestionId",
            table: "AttemptAnswers",
            column: "QuestionId");

        migrationBuilder.CreateIndex(
            name: "IX_AttemptAnswers_SelectedOptionId",
            table: "AttemptAnswers",
            column: "SelectedOptionId");

        migrationBuilder.CreateIndex(
            name: "IX_Attempts_SubjectId",
            table: "Attempts",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_Attempts_SubtopicId",
            table: "Attempts",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_Attempts_UserId",
            table: "Attempts",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModelInstances_QuestionId",
            table: "QuestionModelInstances",
            column: "QuestionId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionModelInstances_QuestionModelId",
            table: "QuestionModelInstances",
            column: "QuestionModelId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionOptions_QuestionId_OptionLetter",
            table: "QuestionOptions",
            columns: new[] { "QuestionId", "OptionLetter" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_QuestionReports_QuestionId",
            table: "QuestionReports",
            column: "QuestionId");

        migrationBuilder.CreateIndex(
            name: "IX_QuestionReports_UserId",
            table: "QuestionReports",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Questions_SubtopicId",
            table: "Questions",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentTopicInsights_SubtopicId",
            table: "StudentTopicInsights",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentTopicInsights_UserId",
            table: "StudentTopicInsights",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_SubtopicId",
            table: "StudyNotes",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_OrderIndex",
            table: "Subjects",
            column: "OrderIndex",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SubtopicMasteries_SubtopicId",
            table: "SubtopicMasteries",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_SubtopicMasteries_UserId_SubtopicId",
            table: "SubtopicMasteries",
            columns: new[] { "UserId", "SubtopicId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Subtopics_TopicId_OrderIndex",
            table: "Subtopics",
            columns: new[] { "TopicId", "OrderIndex" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Topics_SubjectId_OrderIndex",
            table: "Topics",
            columns: new[] { "SubjectId", "OrderIndex" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubjectId",
            table: "TopicTrends",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_SubtopicId",
            table: "TopicTrends",
            column: "SubtopicId");

        migrationBuilder.CreateIndex(
            name: "IX_TopicTrends_TopicId",
            table: "TopicTrends",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserStreaks_UserId",
            table: "UserStreaks",
            column: "UserId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AttemptAnswers");

        migrationBuilder.DropTable(
            name: "QuestionModelInstances");

        migrationBuilder.DropTable(
            name: "QuestionReports");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "StudentTopicInsights");

        migrationBuilder.DropTable(
            name: "StudyNotes");

        migrationBuilder.DropTable(
            name: "SubtopicMasteries");

        migrationBuilder.DropTable(
            name: "TopicTrends");

        migrationBuilder.DropTable(
            name: "UserStreaks");

        migrationBuilder.DropTable(
            name: "Attempts");

        migrationBuilder.DropTable(
            name: "QuestionOptions");

        migrationBuilder.DropTable(
            name: "QuestionModels");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "Questions");

        migrationBuilder.DropTable(
            name: "Subtopics");

        migrationBuilder.DropTable(
            name: "Topics");

        migrationBuilder.DropTable(
            name: "Subjects");
    }
}
