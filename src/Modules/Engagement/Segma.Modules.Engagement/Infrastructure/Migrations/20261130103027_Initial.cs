using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Segma.Modules.Engagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "engagement");

            migrationBuilder.CreateTable(
                name: "consent_records",
                schema: "engagement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    person_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purpose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    text_version = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    locale = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    granted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ip_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    user_agent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    withdrawn_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "engagement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    attempts = table.Column<int>(type: "int", nullable: false),
                    last_error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "waitlist_entries",
                schema: "engagement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    person_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    organization_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    specialization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    job_title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    study_year = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    interests = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    locale = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    confirmation_token_hash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: true),
                    token_expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    confirmed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_waitlist_entries", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_person_id_purpose",
                schema: "engagement",
                table: "consent_records",
                columns: new[] { "person_id", "purpose" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_occurred_at",
                schema: "engagement",
                table: "outbox_messages",
                column: "occurred_at",
                filter: "processed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_confirmation_token_hash",
                schema: "engagement",
                table: "waitlist_entries",
                column: "confirmation_token_hash",
                unique: true,
                filter: "confirmation_token_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_created_at",
                schema: "engagement",
                table: "waitlist_entries",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_person_id",
                schema: "engagement",
                table: "waitlist_entries",
                column: "person_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_type_status",
                schema: "engagement",
                table: "waitlist_entries",
                columns: new[] { "type", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consent_records",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "waitlist_entries",
                schema: "engagement");
        }
    }
}
