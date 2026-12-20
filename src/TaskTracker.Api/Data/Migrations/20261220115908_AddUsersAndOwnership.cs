using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersAndOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerId",
                table: "Tasks",
                type: "TEXT",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActorName",
                table: "TaskEvents",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnerId",
                table: "TaskEvents",
                type: "TEXT",
                maxLength: 32,
                nullable: true);

            // The primary key gets the owner. EF Core would rebuild the table with a statement that
            // cannot run inside the migration's transaction, so the table is copied here instead.
            migrationBuilder.Sql("""
                CREATE TABLE "IdempotencyRecords_new" (
                    "OwnerId" TEXT NOT NULL,
                    "Key" TEXT NOT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    "RequestHash" TEXT NOT NULL,
                    "Response" TEXT NOT NULL,
                    "TaskId" INTEGER NOT NULL,
                    CONSTRAINT "PK_IdempotencyRecords" PRIMARY KEY ("OwnerId", "Key")
                );
                INSERT INTO "IdempotencyRecords_new" ("OwnerId", "Key", "CreatedAt", "RequestHash", "Response", "TaskId")
                    SELECT '', "Key", "CreatedAt", "RequestHash", "Response", "TaskId" FROM "IdempotencyRecords";
                DROP TABLE "IdempotencyRecords";
                ALTER TABLE "IdempotencyRecords_new" RENAME TO "IdempotencyRecords";
                """);

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_OwnerId",
                table: "Tasks",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskEvents_OwnerId",
                table: "TaskEvents",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_OwnerId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_TaskEvents_OwnerId",
                table: "TaskEvents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_IdempotencyRecords",
                table: "IdempotencyRecords");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ActorName",
                table: "TaskEvents");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "TaskEvents");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "IdempotencyRecords");

            migrationBuilder.AddPrimaryKey(
                name: "PK_IdempotencyRecords",
                table: "IdempotencyRecords",
                column: "Key");
        }
    }
}
