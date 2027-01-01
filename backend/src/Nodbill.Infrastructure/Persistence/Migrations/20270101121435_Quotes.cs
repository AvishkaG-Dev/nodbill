using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Quotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "quote_drafts",
                columns: table => new
                {
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hours = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    added_working_days = table.Column<int>(type: "integer", nullable: false),
                    included = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    not_included = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    revision = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quote_drafts", x => x.request_id);
                    table.ForeignKey(
                        name: "FK_quote_drafts_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quotes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    included = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    not_included = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    hours = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    hourly_rate = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    added_working_days = table.Column<int>(type: "integer", nullable: false),
                    sent_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quotes", x => x.id);
                    table.UniqueConstraint("AK_quotes_organization_id_id", x => new { x.organization_id, x.id });
                    table.CheckConstraint("ck_quotes_total", "total = round(hours * hourly_rate, 2) AND total > 0 AND added_working_days >= 0");
                    table.ForeignKey(
                        name: "FK_quotes_change_requests_organization_id_request_id",
                        columns: x => new { x.organization_id, x.request_id },
                        principalTable: "change_requests",
                        principalColumns: new[] { "organization_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quotes_users_sent_by_user_id",
                        column: x => x.sent_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_quote_drafts_organization_id_request_id",
                table: "quote_drafts",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_quotes_organization_id_request_id",
                table: "quotes",
                columns: new[] { "organization_id", "request_id" });

            migrationBuilder.CreateIndex(
                name: "IX_quotes_request_id_version",
                table: "quotes",
                columns: new[] { "request_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quotes_sent_by_user_id",
                table: "quotes",
                column: "sent_by_user_id");

            // Quotes: read and add only. Nobody can change what a customer was offered, and only people who manage projects can add one.
            // Requests: only the status can change.
            migrationBuilder.Sql("""
                CREATE FUNCTION app_manages() RETURNS boolean LANGUAGE sql STABLE AS
                $$ SELECT EXISTS (SELECT 1 FROM memberships m WHERE m.organization_id = app_org() AND m.user_id = app_user()
                     AND m.removed_at IS NULL AND m.role IN ('Owner', 'Admin', 'Manager')) $$;
                GRANT SELECT, INSERT ON quotes TO nodbill_app;
                GRANT SELECT, INSERT, UPDATE, DELETE ON quote_drafts TO nodbill_app;
                GRANT UPDATE (status) ON change_requests TO nodbill_app;
                ALTER TABLE quotes ENABLE ROW LEVEL SECURITY;
                ALTER TABLE quote_drafts ENABLE ROW LEVEL SECURITY;
                CREATE POLICY request_people ON quotes FOR SELECT
                  USING (organization_id = app_org() AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = quotes.request_id));
                CREATE POLICY managers_add ON quotes FOR INSERT
                  WITH CHECK (organization_id = app_org() AND app_manages() AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = quotes.request_id));
                CREATE POLICY managers ON quote_drafts
                  USING (organization_id = app_org() AND app_manages() AND EXISTS (SELECT 1 FROM change_requests r WHERE r.id = quote_drafts.request_id));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "quote_drafts");

            migrationBuilder.DropTable(
                name: "quotes");

            migrationBuilder.Sql("""
                DROP FUNCTION app_manages();
                REVOKE UPDATE (status) ON change_requests FROM nodbill_app;
                """);
        }
    }
}
