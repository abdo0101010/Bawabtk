using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanArchitecture.Infrastructre.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLessonDurationSeconds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The real length of a lesson video. DurationInMinutes stays as the ceiling of it, so every
            // screen that still shows whole minutes keeps working, and the player and the list can both
            // show 1:32 instead of "2 دقيقة".
            migrationBuilder.AddColumn<int>(
                name: "DurationSeconds",
                table: "CourseLessons",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "CourseLessons");
        }
    }
}
