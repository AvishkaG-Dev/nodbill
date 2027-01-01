using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FindMyInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Before an organization is chosen, a person can read invitations sent to the email they signed in with. Nothing else opens.
            migrationBuilder.Sql("""
                CREATE FUNCTION app_email() RETURNS text LANGUAGE sql STABLE AS
                $$ SELECT nullif(current_setting('app.email', true), '') $$;
                CREATE POLICY sent_to_me ON invitations FOR SELECT
                  USING (app_org() IS NULL AND email = app_email());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY sent_to_me ON invitations;
                DROP FUNCTION app_email();
                """);
        }
    }
}
