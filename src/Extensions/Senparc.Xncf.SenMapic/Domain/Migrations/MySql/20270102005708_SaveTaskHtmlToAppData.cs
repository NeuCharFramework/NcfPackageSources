using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SenMapic.Domain.Migrations.MySql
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
                type: "tinyint(1)",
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
