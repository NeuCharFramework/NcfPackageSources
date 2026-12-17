using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuCharChat.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Add_ChatFunctionSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SelectedFunctionKeysJson",
                table: "NEUCHARCHAT_NeuCharChatSessionModule",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelectedFunctionKeysJson",
                table: "NEUCHARCHAT_NeuCharChatSessionModule");
        }
    }
}
