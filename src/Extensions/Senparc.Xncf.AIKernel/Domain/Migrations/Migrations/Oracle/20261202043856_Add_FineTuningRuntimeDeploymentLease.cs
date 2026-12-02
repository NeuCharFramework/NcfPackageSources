using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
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
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaseToken",
                table: "Senparc_AIKernel_AIFineTuningRuntimeDeployment",
                type: "NVARCHAR2(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");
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
