using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nodbill.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomersAndProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "agreed_price",
                table: "projects",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "agreed_scope",
                table: "projects",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "projects",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD");

            migrationBuilder.AddColumn<decimal>(
                name: "hourly_rate",
                table: "projects",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "planned_hours",
                table: "projects",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "share_hours",
                table: "projects",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "start_date",
                table: "projects",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_email",
                table: "customers",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_name",
                table: "customers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_amounts",
                table: "projects",
                sql: "hourly_rate >= 0 AND agreed_price >= 0 AND planned_hours >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_dates",
                table: "projects",
                sql: "due_date >= start_date");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_amounts",
                table: "projects");

            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_dates",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "agreed_price",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "agreed_scope",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "hourly_rate",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "planned_hours",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "share_hours",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "start_date",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "contact_email",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "contact_name",
                table: "customers");
        }
    }
}
