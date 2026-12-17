using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuCharChat.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Add_ChatConnectorSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConnectorInstanceIdsJson",
                table: "NEUCHARCHAT_NeuCharChatSession",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConnectorInstanceIdsJson",
                table: "NEUCHARCHAT_NeuCharChatSession");
        }
    }
}
