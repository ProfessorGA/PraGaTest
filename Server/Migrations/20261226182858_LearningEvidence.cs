using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CareerForge.Migrations
{
    /// <inheritdoc />
    public partial class LearningEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roadmap_GoalId_Cycle_Day",
                table: "Roadmap");

            migrationBuilder.AddColumn<int>(
                name: "Consistency",
                table: "Sessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Interview",
                table: "Sessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Kind",
                table: "Roadmap",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                table: "Roadmap",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerId",
                table: "Questions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Roadmap_GoalId_Cycle_Day_Kind",
                table: "Roadmap",
                columns: new[] { "GoalId", "Cycle", "Day", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_OwnerId_SkillId_Enabled",
                table: "Questions",
                columns: new[] { "OwnerId", "SkillId", "Enabled" });

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_AspNetUsers_OwnerId",
                table: "Questions",
                column: "OwnerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_AspNetUsers_OwnerId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Roadmap_GoalId_Cycle_Day_Kind",
                table: "Roadmap");

            migrationBuilder.DropIndex(
                name: "IX_Questions_OwnerId_SkillId_Enabled",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "Consistency",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "Interview",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "Roadmap");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Questions");

            migrationBuilder.AlterColumn<string>(
                name: "Kind",
                table: "Roadmap",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_Roadmap_GoalId_Cycle_Day",
                table: "Roadmap",
                columns: new[] { "GoalId", "Cycle", "Day" });
        }
    }
}
