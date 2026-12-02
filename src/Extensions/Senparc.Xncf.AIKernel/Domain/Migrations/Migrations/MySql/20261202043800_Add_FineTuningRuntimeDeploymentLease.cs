using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.MySql
{
    /// <inheritdoc />
    public partial class Add_FineTuningRuntimeDeploymentLease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LeaseExpiresUtc",
                table: "Senparc_AIKernel_AIFineTuningRuntimeDeployment",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaseToken",
                table: "Senparc_AIKernel_AIFineTuningRuntimeDeployment",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LeaseExpiresUtc",
                table: "Senparc_AIKernel_AIFineTuningRuntimeDeployment");

            migrationBuilder.DropColumn(
                name: "LeaseToken",
                table: "Senparc_AIKernel_AIFineTuningRuntimeDeployment");
        }
    }
}
