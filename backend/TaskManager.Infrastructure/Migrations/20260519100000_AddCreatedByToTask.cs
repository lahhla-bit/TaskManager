using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManager.Infrastructure.Migrations
{
    public partial class AddCreatedByToTask : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tasks_created_by_user_id",
                table: "tasks",
                column: "created_by_user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_tasks_users_created_by_user_id",
                table: "tasks",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tasks_users_created_by_user_id",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "IX_tasks_created_by_user_id",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "tasks");
        }
    }
}
