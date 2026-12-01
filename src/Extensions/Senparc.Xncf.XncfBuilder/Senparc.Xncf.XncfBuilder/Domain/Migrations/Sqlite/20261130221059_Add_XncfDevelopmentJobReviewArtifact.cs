using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.XncfBuilder.Domain.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class Add_XncfDevelopmentJobReviewArtifact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReviewArtifactJson",
                table: "XncfBuilderXncfDevelopmentJob",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewArtifactJson",
                table: "XncfBuilderXncfDevelopmentJob");
        }
    }
}
