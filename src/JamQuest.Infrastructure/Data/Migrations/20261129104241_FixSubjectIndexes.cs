using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JamQuest.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129104241_FixSubjectIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Subjects_OrderIndex",
            table: "Subjects");

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_Code",
            table: "Subjects",
            column: "Code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Subjects_Code",
            table: "Subjects");

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_OrderIndex",
            table: "Subjects",
            column: "OrderIndex",
            unique: true);
    }
}
