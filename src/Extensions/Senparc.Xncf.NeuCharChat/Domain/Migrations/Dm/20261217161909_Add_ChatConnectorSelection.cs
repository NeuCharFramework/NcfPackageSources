using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuCharChat.Domain.Migrations.Dm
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
                type: "NVARCHAR2(32767)",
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
