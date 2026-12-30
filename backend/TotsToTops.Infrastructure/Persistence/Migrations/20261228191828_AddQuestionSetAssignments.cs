using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TotsToTops.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionSetAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestionSetAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionSetAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionSetAssignments_QuestionSets_QuestionSetId",
                        column: x => x.QuestionSetId,
                        principalTable: "QuestionSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestionSetAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionSetAssignments_QuestionSetId_StudentId",
                table: "QuestionSetAssignments",
                columns: new[] { "QuestionSetId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestionSetAssignments_Status",
                table: "QuestionSetAssignments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionSetAssignments_StudentId",
                table: "QuestionSetAssignments",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionSetAssignments");
        }
    }
}
