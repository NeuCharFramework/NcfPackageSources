using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.XncfBuilder.Domain.Migrations.PostgreSQL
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
                type: "character varying(4000)",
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
