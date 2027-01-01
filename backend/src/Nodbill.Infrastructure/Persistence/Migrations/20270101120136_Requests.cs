using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Requests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "change_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    details = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    source = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_change_requests", x => x.id);
                    table.UniqueConstraint("AK_change_requests_organization_id_id", x => new { x.organization_id, x.id });
                    table.ForeignKey(
                        name: "FK_change_requests_projects_organization_id_project_id",
                        columns: x => new { x.organization_id, x.project_id },
                        principalTable: "projects",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_change_requests_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "request_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    customer_can_see = table.Column<bool>(type: "boolean", nullable: false),
                    added_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    added_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_request_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_request_files_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_request_files_users_added_by_user_id",
                        column: x => x.added_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_change_requests_created_by_user_id",
                table: "change_requests",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_change_requests_organization_id_project_id_created_at",
                table: "change_requests",
                columns: new[] { "organization_id", "project_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_request_files_added_by_user_id",
                table: "request_files",
                column: "added_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_request_files_organization_id_request_id",
                table: "request_files",
                columns: new[] { "organization_id", "request_id" });

            // The same rules as the API, in case it ever forgets one. A request follows its project, and a file follows its request.
            // Nobody gets UPDATE or DELETE: the features that need them will add them.
            migrationBuilder.Sql("""
                GRANT SELECT, INSERT ON change_requests, request_files TO nodbill_app;
                ALTER TABLE change_requests ENABLE ROW LEVEL SECURITY;
                ALTER TABLE request_files ENABLE ROW LEVEL SECURITY;
                CREATE POLICY project_people ON change_requests
                  USING (organization_id = app_org() AND EXISTS (SELECT 1 FROM projects p WHERE p.id = change_requests.project_id));
                CREATE POLICY request_people ON request_files
                  USING (organization_id = app_org()
                    AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = request_files.request_id)
                    AND (customer_can_see OR EXISTS (
                      SELECT 1 FROM memberships m
                      WHERE m.organization_id = request_files.organization_id AND m.user_id = app_user() AND m.removed_at IS NULL
                        AND m.role NOT IN ('CustomerApprover', 'CustomerMember'))));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "request_files");

            migrationBuilder.DropTable(
                name: "change_requests");
        }
    }
}
