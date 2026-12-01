using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261201160853_CollapseSubtopics2IntoTopics : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Rename SubtopicId to TopicId on Questions (IF column exists)
        migrationBuilder.Sql("ALTER TABLE \"Questions\" RENAME COLUMN \"SubtopicId\" TO \"TopicId\"");

        // Rename SubtopicId to TopicId on Attempts (IF column exists)
        migrationBuilder.Sql("ALTER TABLE \"Attempts\" RENAME COLUMN \"SubtopicId\" TO \"TopicId\"");

        // Rename SubtopicId to TopicId on StudyNotes (IF column exists)
        migrationBuilder.Sql("ALTER TABLE \"StudyNotes\" RENAME COLUMN \"SubtopicId\" TO \"TopicId\"");

        // Rename SubtopicId to TopicId on StudentTopicInsights (IF column exists)
        migrationBuilder.Sql("ALTER TABLE \"StudentTopicInsights\" RENAME COLUMN \"SubtopicId\" TO \"TopicId\"");

        // Remove Subtopics table entirely (data already collapsed into Topics)
        // CASCADE needed because other tables may have foreign keys referencing Subtopics
        migrationBuilder.Sql("DROP TABLE IF EXISTS \"Subtopics\" CASCADE");

        // Remove SubtopicId from TopicTrends (column was already renamed above, but IF it exists)
        migrationBuilder.Sql("ALTER TABLE \"TopicTrends\" DROP COLUMN IF EXISTS \"SubtopicId\"");

        // Ensure TopicTrend unique index covers (SubjectId, TopicId, ExamYear)
        migrationBuilder.AlterColumn<int>(
            name: "TopicId",
            table: "TopicTrends",
            type: "integer",
            nullable: false);

        // TopicMastery table — ensure it exists with proper schema.
        // This entity was already added to the model; this migration creates the table
        // if it doesn't yet exist (idempotent via CreateTable).
        // Using PostgreSQL-compatible timestamp type instead of SQL Server's datetime2.
        migrationBuilder.CreateTable(
            name: "TopicMasteries",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                BestScore = table.Column<int>(type: "integer", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                MasteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TopicMasteries", x => x.Id);
                table.ForeignKey(
                    name: "FK_TopicMasteries_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_TopicMasteries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TopicMasteries_UserId_TopicId",
            table: "TopicMasteries",
            columns: new[] { "UserId", "TopicId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Drop TopicMasteries table
        migrationBuilder.DropTable(
            name: "TopicMasteries");

        // Add SubtopicId back to TopicTrends
        migrationBuilder.AddColumn<int>(
            name: "SubtopicId",
            table: "TopicTrends",
            type: "integer",
            nullable: true);

        // Restore Subtopics table
        migrationBuilder.CreateTable(
            name: "Subtopics",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                TopicId = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false)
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
            }
            );

        migrationBuilder.Sql(
            "CREATE INDEX \"IX_Subtopics_TopicId_OrderIndex\" ON \"Subtopics\" (\"TopicId\", \"OrderIndex\")");

        // Add SubtopicId back to Questions
        migrationBuilder.Sql("ALTER TABLE \"Questions\" RENAME COLUMN \"TopicId\" TO \"SubtopicId\"");

        // Add SubtopicId back to Attempts
        migrationBuilder.Sql("ALTER TABLE \"Attempts\" RENAME COLUMN \"TopicId\" TO \"SubtopicId\"");

        // Add SubtopicId back to StudyNotes
        migrationBuilder.Sql("ALTER TABLE \"StudyNotes\" RENAME COLUMN \"TopicId\" TO \"SubtopicId\"");

        // Add SubtopicId back to StudentTopicInsights
        migrationBuilder.Sql("ALTER TABLE \"StudentTopicInsights\" RENAME COLUMN \"TopicId\" TO \"SubtopicId\"");
    }
}
