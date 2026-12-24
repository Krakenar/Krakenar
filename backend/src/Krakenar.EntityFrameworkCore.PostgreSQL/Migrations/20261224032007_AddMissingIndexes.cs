using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krakenar.EntityFrameworkCore.PostgreSQL.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Users_AddressFormatted",
                schema: "Identity",
                table: "Users",
                column: "AddressFormatted");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Gender",
                schema: "Identity",
                table: "Users",
                column: "Gender");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Locale",
                schema: "Identity",
                table: "Users",
                column: "Locale");

            migrationBuilder.CreateIndex(
                name: "IX_Users_PhoneE164Formatted",
                schema: "Identity",
                table: "Users",
                column: "PhoneE164Formatted");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TimeZone",
                schema: "Identity",
                table: "Users",
                column: "TimeZone");

            migrationBuilder.CreateIndex(
                name: "IX_Senders_PhoneE164Formatted",
                schema: "Messaging",
                table: "Senders",
                column: "PhoneE164Formatted");

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_Attempts",
                schema: "Krakenar",
                table: "Outbox",
                column: "Attempts");

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_ExpiresOn",
                schema: "Krakenar",
                table: "Outbox",
                column: "ExpiresOn");

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_NextAttemptOn",
                schema: "Krakenar",
                table: "Outbox",
                column: "NextAttemptOn");

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_PublishedOn",
                schema: "Krakenar",
                table: "Outbox",
                column: "PublishedOn");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ScheduledOn",
                schema: "Messaging",
                table: "Messages",
                column: "ScheduledOn");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_Status_ScheduledOn",
                schema: "Messaging",
                table: "Messages",
                columns: new[] { "Status", "ScheduledOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_AddressFormatted",
                schema: "Identity",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Gender",
                schema: "Identity",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Locale",
                schema: "Identity",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_PhoneE164Formatted",
                schema: "Identity",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_TimeZone",
                schema: "Identity",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Senders_PhoneE164Formatted",
                schema: "Messaging",
                table: "Senders");

            migrationBuilder.DropIndex(
                name: "IX_Outbox_Attempts",
                schema: "Krakenar",
                table: "Outbox");

            migrationBuilder.DropIndex(
                name: "IX_Outbox_ExpiresOn",
                schema: "Krakenar",
                table: "Outbox");

            migrationBuilder.DropIndex(
                name: "IX_Outbox_NextAttemptOn",
                schema: "Krakenar",
                table: "Outbox");

            migrationBuilder.DropIndex(
                name: "IX_Outbox_PublishedOn",
                schema: "Krakenar",
                table: "Outbox");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ScheduledOn",
                schema: "Messaging",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_Status_ScheduledOn",
                schema: "Messaging",
                table: "Messages");
        }
    }
}
