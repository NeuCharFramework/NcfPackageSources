using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.Dm
{
    /// <inheritdoc />
    public partial class AddChangeSetOwnerNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OwnerNotificationAt",
                table: "SYSTEM_MANAGER_LoopingChangeSet",
                type: "TIMESTAMP",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OwnerNotificationConsumed",
                table: "SYSTEM_MANAGER_LoopingChangeSet",
                type: "BIT",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OwnerNotificationKind",
                table: "SYSTEM_MANAGER_LoopingChangeSet",
                type: "NVARCHAR2(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerNotificationAt",
                table: "SYSTEM_MANAGER_LoopingChangeSet");

            migrationBuilder.DropColumn(
                name: "OwnerNotificationConsumed",
                table: "SYSTEM_MANAGER_LoopingChangeSet");

            migrationBuilder.DropColumn(
                name: "OwnerNotificationKind",
                table: "SYSTEM_MANAGER_LoopingChangeSet");
        }
    }
}
