using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SenMapic.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class SaveTaskHtmlToAppData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SaveHtmlToAppData",
                table: "Senparc_SenMapic_SenMapicTask",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SaveHtmlToAppData",
                table: "Senparc_SenMapic_SenMapicTask");
        }
    }
}
