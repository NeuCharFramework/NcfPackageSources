using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class Add_FineTuningRuntimeProfileBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RuntimeProfileAlias",
                table: "Senparc_AIKernel_AIModel",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuntimeProfileAlias",
                table: "Senparc_AIKernel_AIFineTuningModelProposal",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RuntimeProfileAlias",
                table: "Senparc_AIKernel_AIModel");

            migrationBuilder.DropColumn(
                name: "RuntimeProfileAlias",
                table: "Senparc_AIKernel_AIFineTuningModelProposal");
        }
    }
}
