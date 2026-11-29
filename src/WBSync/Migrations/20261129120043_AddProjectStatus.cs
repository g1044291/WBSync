using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WBSync.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "completed_at",
                table: "projects",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "未着手");

            migrationBuilder.AddCheckConstraint(
                name: "CK_projects_status",
                table: "projects",
                sql: "status IN ('未着手', '進行中', '完了')");

            // 既存プロジェクトのうち、すでに実績が記録されているものは進行中とする
            migrationBuilder.Sql(
                """
                UPDATE projects
                SET status = '進行中'
                WHERE id IN (
                    SELECT t.project_id
                    FROM work_logs w
                    INNER JOIN tasks t ON t.id = w.task_id
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_projects_status",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "status",
                table: "projects");
        }
    }
}
