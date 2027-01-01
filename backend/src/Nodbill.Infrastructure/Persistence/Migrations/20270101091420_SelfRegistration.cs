using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SelfRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "organizations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_organizations_created_by_user_id",
                table: "organizations",
                column: "created_by_user_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_organizations_users_created_by_user_id",
                table: "organizations",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // The API may now add an organization, but only the one it is working in, and only in the name of the signed-in person.
            migrationBuilder.Sql("""
                GRANT INSERT ON organizations TO nodbill_app;
                CREATE POLICY own_registration ON organizations AS RESTRICTIVE FOR INSERT
                  WITH CHECK (id = app_org() AND created_by_user_id = app_user());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY own_registration ON organizations;
                REVOKE INSERT ON organizations FROM nodbill_app;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_organizations_users_created_by_user_id",
                table: "organizations");

            migrationBuilder.DropIndex(
                name: "IX_organizations_created_by_user_id",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "organizations");
        }
    }
}
