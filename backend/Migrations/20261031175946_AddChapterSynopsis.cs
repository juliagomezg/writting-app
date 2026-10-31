using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace writing_app.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddChapterSynopsis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Synopsis",
                table: "Chapters",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Synopsis",
                table: "Chapters");
        }
    }
}
