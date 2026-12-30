using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TotsToTops.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTheoreticalQuestionsAndAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PendingReviewCount",
                table: "StudentAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresManualReview",
                table: "StudentAttempts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresManualReview",
                table: "StudentAnswers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsFileUpload",
                table: "QuestionSets",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Questions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AttemptAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttemptAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttemptAttachments_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttemptAttachments_StudentAttempts_StudentAttemptId",
                        column: x => x.StudentAttemptId,
                        principalTable: "StudentAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttemptAttachments_QuestionId",
                table: "AttemptAttachments",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptAttachments_Status",
                table: "AttemptAttachments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptAttachments_StudentAttemptId",
                table: "AttemptAttachments",
                column: "StudentAttemptId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttemptAttachments");

            migrationBuilder.DropColumn(
                name: "PendingReviewCount",
                table: "StudentAttempts");

            migrationBuilder.DropColumn(
                name: "RequiresManualReview",
                table: "StudentAttempts");

            migrationBuilder.DropColumn(
                name: "RequiresManualReview",
                table: "StudentAnswers");

            migrationBuilder.DropColumn(
                name: "AllowsFileUpload",
                table: "QuestionSets");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Questions");
        }
    }
}
