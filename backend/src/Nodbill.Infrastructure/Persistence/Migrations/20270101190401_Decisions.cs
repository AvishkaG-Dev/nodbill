using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Decisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    next_try_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    given_up_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_outbox_messages_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_outbox_messages_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quote_decisions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quote_id = table.Column<Guid>(type: "uuid", nullable: false),
                    outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    number = table.Column<int>(type: "integer", nullable: true),
                    comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    due_date_before = table.Column<DateOnly>(type: "date", nullable: true),
                    due_date_after = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quote_decisions", x => x.id);
                    table.CheckConstraint("ck_quote_decisions_number", "(outcome = 'Approved') = (number IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_quote_decisions_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quote_decisions_projects_organization_id_project_id",
                        columns: x => new { x.organization_id, x.project_id },
                        principalTable: "projects",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quote_decisions_quotes_organization_id_quote_id",
                        columns: x => new { x.organization_id, x.quote_id },
                        principalTable: "quotes",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quote_decisions_users_decided_by_user_id",
                        column: x => x.decided_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_next_try_at",
                table: "outbox_messages",
                column: "next_try_at",
                filter: "sent_at IS NULL AND given_up_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_organization_id_request_id",
                table: "outbox_messages",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_user_id",
                table: "outbox_messages",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_decided_by_user_id",
                table: "quote_decisions",
                column: "decided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_organization_id_project_id",
                table: "quote_decisions",
                columns: new[] { "organization_id", "project_id" });

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_organization_id_quote_id",
                table: "quote_decisions",
                columns: new[] { "organization_id", "quote_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_organization_id_request_id",
                table: "quote_decisions",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_project_id_number",
                table: "quote_decisions",
                columns: new[] { "project_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_quote_id",
                table: "quote_decisions",
                column: "quote_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quote_decisions_request_id",
                table: "quote_decisions",
                column: "request_id",
                unique: true,
                filter: "outcome = 'Approved'");

            // Decisions: read and add only, and only by a customer approver in their own name.
            // Emails: anyone may queue one in their organization, but each person reads and marks only their own. The sender works as the recipient.
            migrationBuilder.Sql("""
                GRANT SELECT, INSERT ON quote_decisions TO nodbill_app;
                GRANT SELECT, INSERT, UPDATE (next_try_at, sent_at, given_up_at) ON outbox_messages TO nodbill_app;
                ALTER TABLE quote_decisions ENABLE ROW LEVEL SECURITY;
                ALTER TABLE outbox_messages ENABLE ROW LEVEL SECURITY;
                CREATE POLICY request_people ON quote_decisions FOR SELECT
                  USING (organization_id = app_org() AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = quote_decisions.request_id));
                CREATE POLICY approvers_add ON quote_decisions FOR INSERT
                  WITH CHECK (organization_id = app_org() AND decided_by_user_id = app_user()
                    AND EXISTS (SELECT 1 FROM quotes q WHERE q.id = quote_decisions.quote_id AND q.request_id = quote_decisions.request_id)
                    AND EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                      AND m.removed_at IS NULL AND m.role = 'CustomerApprover'));
                CREATE POLICY queue ON outbox_messages FOR INSERT WITH CHECK (organization_id = app_org());
                CREATE POLICY own_read ON outbox_messages FOR SELECT USING (organization_id = app_org() AND user_id = app_user());
                CREATE POLICY own_mark ON outbox_messages FOR UPDATE USING (organization_id = app_org() AND user_id = app_user());

                CREATE FUNCTION claim_outbox(batch integer, at timestamptz) RETURNS SETOF outbox_messages
                LANGUAGE sql SECURITY DEFINER SET search_path = public AS $$
                  UPDATE outbox_messages SET attempts = attempts + 1, next_try_at = at + interval '5 minutes'
                  WHERE id IN (
                    SELECT id FROM outbox_messages WHERE sent_at IS NULL AND given_up_at IS NULL AND next_try_at <= at
                    ORDER BY next_try_at LIMIT batch FOR UPDATE SKIP LOCKED)
                  RETURNING * $$;
                REVOKE ALL ON FUNCTION claim_outbox(integer, timestamptz) FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION claim_outbox(integer, timestamptz) TO nodbill_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION claim_outbox(integer, timestamptz);");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "quote_decisions");
        }
    }
}
