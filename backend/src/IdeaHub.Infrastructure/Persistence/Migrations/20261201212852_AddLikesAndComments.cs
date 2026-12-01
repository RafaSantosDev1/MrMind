using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdeaHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLikesAndComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "like_count",
                table: "ideas",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "idea_comments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    idea_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    language_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idea_comments", x => x.id);
                    table.ForeignKey(
                        name: "FK_idea_comments_ideas_idea_id",
                        column: x => x.idea_id,
                        principalTable: "ideas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ideas_like_count_created_at",
                table: "ideas",
                columns: new[] { "like_count", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_idea_comments_idea_id_created_at",
                table: "idea_comments",
                columns: new[] { "idea_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idea_comments");

            migrationBuilder.DropIndex(
                name: "IX_ideas_like_count_created_at",
                table: "ideas");

            migrationBuilder.DropColumn(
                name: "like_count",
                table: "ideas");
        }
    }
}
