using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.XncfBuilder.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_XncfDevelopmentJobDiffArtifact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiffArtifactJson",
                table: "XncfBuilderXncfDevelopmentJob",
                type: "NCLOB",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiffArtifactJson",
                table: "XncfBuilderXncfDevelopmentJob");
        }
    }
}
