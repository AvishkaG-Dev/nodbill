using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WorkAndInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "done_at",
                table: "change_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "done_by_user_id",
                table: "change_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "invoice_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    recorded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    removed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_invoice_records_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_records_users_recorded_by_user_id",
                        column: x => x.recorded_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_records_users_removed_by_user_id",
                        column: x => x.removed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_change_requests_done_by_user_id",
                table: "change_requests",
                column: "done_by_user_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_change_requests_done",
                table: "change_requests",
                sql: "(status = 'Done') = (done_at IS NOT NULL) AND (done_at IS NULL) = (done_by_user_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_records_organization_id_request_id",
                table: "invoice_records",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_records_recorded_by_user_id",
                table: "invoice_records",
                column: "recorded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_records_removed_by_user_id",
                table: "invoice_records",
                column: "removed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_records_request_id",
                table: "invoice_records",
                column: "request_id",
                unique: true,
                filter: "removed_at IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_change_requests_users_done_by_user_id",
                table: "change_requests",
                column: "done_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Invoices: the team's money people add them, only for finished work and in their own name. A record can be removed, never changed.
            // Decisions: the project in a decision must also be the project of its request.
            migrationBuilder.Sql("""
                GRANT UPDATE (done_at, done_by_user_id) ON change_requests TO nodbill_app;
                GRANT SELECT, INSERT, UPDATE (removed_at, removed_by_user_id) ON invoice_records TO nodbill_app;
                ALTER TABLE invoice_records ENABLE ROW LEVEL SECURITY;
                CREATE FUNCTION app_handles_money() RETURNS boolean LANGUAGE sql STABLE AS
                $$ SELECT EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                     AND m.removed_at IS NULL AND m.role IN ('Owner', 'Admin', 'Finance')) $$;
                CREATE POLICY money_reads ON invoice_records FOR SELECT
                  USING (organization_id = app_org() AND (app_handles_money() OR app_manages()) AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = invoice_records.request_id));
                CREATE POLICY money_adds ON invoice_records FOR INSERT
                  WITH CHECK (organization_id = app_org() AND app_handles_money() AND recorded_by_user_id = app_user() AND removed_at IS NULL
                    AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = invoice_records.request_id AND r.status = 'Done'));
                CREATE POLICY money_removes ON invoice_records FOR UPDATE
                  USING (organization_id = app_org() AND app_handles_money() AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = invoice_records.request_id));
                DROP POLICY approvers_add ON quote_decisions;
                CREATE POLICY approvers_add ON quote_decisions FOR INSERT
                  WITH CHECK (organization_id = app_org() AND decided_by_user_id = app_user()
                    AND EXISTS (SELECT 1 FROM quotes q JOIN change_requests r ON r.id = q.request_id
                      WHERE q.id = quote_decisions.quote_id AND r.id = quote_decisions.request_id AND r.project_id = quote_decisions.project_id)
                    AND EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                      AND m.removed_at IS NULL AND m.role = 'CustomerApprover'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY approvers_add ON quote_decisions;
                CREATE POLICY approvers_add ON quote_decisions FOR INSERT
                  WITH CHECK (organization_id = app_org() AND decided_by_user_id = app_user()
                    AND EXISTS (SELECT 1 FROM quotes q WHERE q.id = quote_decisions.quote_id AND q.request_id = quote_decisions.request_id)
                    AND EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                      AND m.removed_at IS NULL AND m.role = 'CustomerApprover'));
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_change_requests_users_done_by_user_id",
                table: "change_requests");

            migrationBuilder.DropTable(
                name: "invoice_records");

            migrationBuilder.DropIndex(
                name: "IX_change_requests_done_by_user_id",
                table: "change_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_change_requests_done",
                table: "change_requests");

            migrationBuilder.DropColumn(
                name: "done_at",
                table: "change_requests");

            migrationBuilder.DropColumn(
                name: "done_by_user_id",
                table: "change_requests");

            // After the table, because its rules use the function.
            migrationBuilder.Sql("DROP FUNCTION app_handles_money();");
        }
    }
}
