using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DEDKR.Identity.WebAPI.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlServer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "applications",
                schema: "dbo",
                columns: table => new
                {
                    uid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    name = table.Column<string>(type: "varchar(255)", nullable: false),
                    code = table.Column<string>(type: "varchar(100)", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    keycloak_client_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    client_id = table.Column<string>(type: "varchar(255)", nullable: false),
                    protocol = table.Column<string>(type: "varchar(50)", nullable: false),
                    root_url = table.Column<string>(type: "varchar(2048)", nullable: true),
                    base_url = table.Column<string>(type: "varchar(2048)", nullable: false),
                    admin_url = table.Column<string>(type: "varchar(2048)", nullable: true),
                    redirect_uris = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    web_origins = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    is_public_client = table.Column<bool>(type: "bit", nullable: false),
                    standard_flow_enabled = table.Column<bool>(type: "bit", nullable: false),
                    direct_access_grants_enabled = table.Column<bool>(type: "bit", nullable: false),
                    implicit_flow_enabled = table.Column<bool>(type: "bit", nullable: false),
                    service_accounts_enabled = table.Column<bool>(type: "bit", nullable: false),
                    authorization_services_enabled = table.Column<bool>(type: "bit", nullable: false),
                    attributes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    icon_url = table.Column<string>(type: "varchar(2048)", nullable: true),
                    logo_url = table.Column<string>(type: "varchar(2048)", nullable: true),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    is_visible = table.Column<bool>(type: "bit", nullable: false),
                    is_under_maintenance = table.Column<bool>(type: "bit", nullable: false),
                    synchronization_status = table.Column<int>(type: "int", nullable: false),
                    last_synchronized_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    synchronization_error = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    synchronized_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_applications", x => x.uid);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "dbo",
                columns: table => new
                {
                    uid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    application_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    operation = table.Column<int>(type: "int", nullable: false),
                    application_version = table.Column<long>(type: "bigint", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    next_retry_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    retry_count = table.Column<int>(type: "int", nullable: false),
                    error = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.uid);
                    table.ForeignKey(
                        name: "FK_outbox_messages_applications_application_id",
                        column: x => x.application_id,
                        principalSchema: "dbo",
                        principalTable: "applications",
                        principalColumn: "uid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_applications_client_id",
                schema: "dbo",
                table: "applications",
                column: "client_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_applications_code",
                schema: "dbo",
                table: "applications",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_applications_keycloak_client_id",
                schema: "dbo",
                table: "applications",
                column: "keycloak_client_id",
                unique: true,
                filter: "[keycloak_client_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_applications_synchronization_status",
                schema: "dbo",
                table: "applications",
                column: "synchronization_status");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_application_id_application_version",
                schema: "dbo",
                table: "outbox_messages",
                columns: new[] { "application_id", "application_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_is_deleted_processed_at_next_retry_at",
                schema: "dbo",
                table: "outbox_messages",
                columns: new[] { "is_deleted", "processed_at", "next_retry_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "applications",
                schema: "dbo");
        }
    }
}
