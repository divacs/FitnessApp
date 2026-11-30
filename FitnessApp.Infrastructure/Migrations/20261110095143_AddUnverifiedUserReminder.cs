using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUnverifiedUserReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UnverifiedReminderSentAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_UserStatus_IsDeleted_UnverifiedReminderSentAt_C~",
                table: "AspNetUsers",
                columns: new[] { "UserStatus", "IsDeleted", "UnverifiedReminderSentAt", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_UserStatus_IsDeleted_UnverifiedReminderSentAt_C~",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "UnverifiedReminderSentAt",
                table: "AspNetUsers");
        }
    }
}
