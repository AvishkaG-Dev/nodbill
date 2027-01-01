using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TasksAndHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    assignee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_hours = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    customer_can_see = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tasks", x => x.id);
                    table.UniqueConstraint("AK_tasks_organization_id_id", x => new { x.organization_id, x.id });
                    table.CheckConstraint("ck_tasks_planned_hours", "planned_hours > 0");
                    table.ForeignKey(
                        name: "FK_tasks_memberships_organization_id_assignee_id",
                        columns: x => new { x.organization_id, x.assignee_id },
                        principalTable: "memberships",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tasks_projects_organization_id_project_id",
                        columns: x => new { x.organization_id, x.project_id },
                        principalTable: "projects",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "time_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hours = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    added_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    removed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_entries", x => x.id);
                    table.CheckConstraint("ck_time_entries_hours", "hours > 0 AND hours <= 24");
                    table.CheckConstraint("ck_time_entries_work", "(task_id IS NULL) <> (request_id IS NULL)");
                    table.ForeignKey(
                        name: "FK_time_entries_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_time_entries_projects_organization_id_project_id",
                        columns: x => new { x.organization_id, x.project_id },
                        principalTable: "projects",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_time_entries_tasks_organization_id_task_id",
                        columns: x => new { x.organization_id, x.task_id },
                        principalTable: "tasks",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_time_entries_users_removed_by_user_id",
                        column: x => x.removed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_time_entries_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_organization_id_assignee_id",
                table: "tasks",
                columns: new[] { "organization_id", "assignee_id" });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_organization_id_project_id",
                table: "tasks",
                columns: new[] { "organization_id", "project_id" });

            migrationBuilder.CreateIndex(
                name: "IX_time_entries_organization_id_project_id",
                table: "time_entries",
                columns: new[] { "organization_id", "project_id" });

            migrationBuilder.CreateIndex(
                name: "IX_time_entries_organization_id_request_id",
                table: "time_entries",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_time_entries_organization_id_task_id",
                table: "time_entries",
                columns: new[] { "organization_id", "task_id" });

            migrationBuilder.CreateIndex(
                name: "IX_time_entries_removed_by_user_id",
                table: "time_entries",
                column: "removed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_time_entries_user_id",
                table: "time_entries",
                column: "user_id");

            // Tasks: managers plan them, and the team moves them along. A customer reads only shared ones.
            // Hours: people add them in their own name and read their own. Managers read all. Nobody can change or delete an entry.
            migrationBuilder.Sql("""
                CREATE FUNCTION app_works() RETURNS boolean LANGUAGE sql STABLE AS
                $$ SELECT EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                     AND m.removed_at IS NULL AND m.role IN ('Owner', 'Admin', 'Manager', 'TeamMember')) $$;
                GRANT SELECT, INSERT, UPDATE, DELETE ON tasks TO nodbill_app;
                GRANT SELECT, INSERT, UPDATE (removed_at, removed_by_user_id) ON time_entries TO nodbill_app;
                ALTER TABLE tasks ENABLE ROW LEVEL SECURITY;
                ALTER TABLE time_entries ENABLE ROW LEVEL SECURITY;
                CREATE POLICY project_people ON tasks FOR SELECT
                  USING (organization_id = app_org() AND EXISTS (SELECT 1 FROM projects p WHERE p.id = tasks.project_id)
                    AND (customer_can_see OR EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                      AND m.removed_at IS NULL AND m.role NOT IN ('CustomerApprover', 'CustomerMember'))));
                CREATE POLICY managers_add ON tasks FOR INSERT
                  WITH CHECK (organization_id = app_org() AND app_manages() AND EXISTS (SELECT 1 FROM projects p WHERE p.id = tasks.project_id));
                CREATE POLICY team_moves ON tasks FOR UPDATE
                  USING (organization_id = app_org() AND app_works() AND EXISTS (SELECT 1 FROM projects p WHERE p.id = tasks.project_id));
                CREATE POLICY managers_remove ON tasks FOR DELETE
                  USING (organization_id = app_org() AND app_manages() AND EXISTS (SELECT 1 FROM projects p WHERE p.id = tasks.project_id));
                CREATE POLICY own_or_manager ON time_entries FOR SELECT
                  USING (organization_id = app_org() AND (user_id = app_user() OR app_manages()) AND EXISTS (SELECT 1 FROM projects p WHERE p.id = time_entries.project_id));
                CREATE POLICY own_add ON time_entries FOR INSERT
                  WITH CHECK (organization_id = app_org() AND user_id = app_user() AND app_works() AND removed_at IS NULL
                    AND (EXISTS (SELECT 1 FROM tasks t WHERE t.id = time_entries.task_id AND t.project_id = time_entries.project_id)
                      OR EXISTS (SELECT 1 FROM change_requests r WHERE r.id = time_entries.request_id AND r.project_id = time_entries.project_id AND r.status IN ('InProgress', 'Done'))));
                CREATE POLICY own_or_manager_removes ON time_entries FOR UPDATE
                  USING (organization_id = app_org() AND (user_id = app_user() OR app_manages()) AND EXISTS (SELECT 1 FROM projects p WHERE p.id = time_entries.project_id));

                -- The only number about hours that a customer can get: one total, of their own project, while it is shared.
                CREATE FUNCTION shared_hours(project uuid) RETURNS numeric
                LANGUAGE sql STABLE SECURITY DEFINER SET search_path = public AS $$
                  SELECT (SELECT coalesce(sum(e.hours), 0) FROM time_entries e WHERE e.project_id = p.id AND e.task_id IS NOT NULL AND e.removed_at IS NULL)
                  FROM projects p JOIN project_access a ON a.project_id = p.id JOIN memberships m ON m.id = a.membership_id
                  WHERE p.id = project AND p.share_hours AND p.organization_id = app_org() AND m.user_id = app_user() AND m.removed_at IS NULL $$;
                REVOKE ALL ON FUNCTION shared_hours(uuid) FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION shared_hours(uuid) TO nodbill_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION shared_hours(uuid);");

            migrationBuilder.DropTable(
                name: "time_entries");

            migrationBuilder.DropTable(
                name: "tasks");

            migrationBuilder.Sql("DROP FUNCTION app_works();");
        }
    }
}
