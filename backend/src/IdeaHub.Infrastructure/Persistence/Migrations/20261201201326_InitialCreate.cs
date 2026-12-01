using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdeaHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ideas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    original_title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    original_content = table.Column<string>(type: "text", nullable: false),
                    working_language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    normalized_title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    normalized_summary = table.Column<string>(type: "text", nullable: false),
                    opportunity_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    niche = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    origin_country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    external_reference_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    source_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    source_identifier = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    potential_score = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    validation_score = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    curation_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    content_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    duplicate_of_idea_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ideas", x => x.id);
                    table.ForeignKey(
                        name: "FK_ideas_ideas_duplicate_of_idea_id",
                        column: x => x.duplicate_of_idea_id,
                        principalTable: "ideas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tags", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "idea_translations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    idea_id = table.Column<Guid>(type: "uuid", nullable: false),
                    language_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    summary = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idea_translations", x => x.id);
                    table.ForeignKey(
                        name: "FK_idea_translations_ideas_idea_id",
                        column: x => x.idea_id,
                        principalTable: "ideas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "idea_tags",
                columns: table => new
                {
                    idea_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tag_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idea_tags", x => new { x.idea_id, x.tag_id });
                    table.ForeignKey(
                        name: "FK_idea_tags_ideas_idea_id",
                        column: x => x.idea_id,
                        principalTable: "ideas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_idea_tags_tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_idea_tags_tag_id",
                table: "idea_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "IX_idea_translations_idea_id_language_code",
                table: "idea_translations",
                columns: new[] { "idea_id", "language_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ideas_content_hash",
                table: "ideas",
                column: "content_hash",
                unique: true,
                filter: "curation_status NOT IN ('Duplicate', 'Rejected', 'Archived')");

            migrationBuilder.CreateIndex(
                name: "IX_ideas_curation_status_opportunity_type_created_at",
                table: "ideas",
                columns: new[] { "curation_status", "opportunity_type", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_ideas_duplicate_of_idea_id",
                table: "ideas",
                column: "duplicate_of_idea_id");

            migrationBuilder.CreateIndex(
                name: "IX_ideas_niche",
                table: "ideas",
                column: "niche");

            migrationBuilder.CreateIndex(
                name: "IX_ideas_normalized_search_gin",
                table: "ideas",
                columns: new[] { "normalized_title", "normalized_summary" })
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:TsVectorConfig", "simple");

            migrationBuilder.CreateIndex(
                name: "IX_ideas_original_language",
                table: "ideas",
                column: "original_language");

            migrationBuilder.CreateIndex(
                name: "IX_tags_slug",
                table: "tags",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idea_tags");

            migrationBuilder.DropTable(
                name: "idea_translations");

            migrationBuilder.DropTable(
                name: "tags");

            migrationBuilder.DropTable(
                name: "ideas");
        }
    }
}
