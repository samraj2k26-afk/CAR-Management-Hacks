using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Car.Api.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeUserRoleAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserRoleAssignments",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoleAssignments", x => new { x.UserId, x.Role });
                    table.ForeignKey(
                        name: "FK_UserRoleAssignments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO dbo.UserRoleAssignments (UserId, Role)
                SELECT DISTINCT u.Id, LTRIM(RTRIM(parts.value))
                FROM dbo.Users AS u
                CROSS APPLY STRING_SPLIT(u.Roles, ',') AS parts
                WHERE LEN(LTRIM(RTRIM(parts.value))) > 0;
                """);

            migrationBuilder.DropColumn(
                name: "Roles",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Roles",
                table: "Users",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE u
                SET Roles = COALESCE(
                    STUFF((
                        SELECT ',' + assignment.Role
                        FROM dbo.UserRoleAssignments AS assignment
                        WHERE assignment.UserId = u.Id
                        ORDER BY assignment.Role
                        FOR XML PATH(''), TYPE
                    ).value('.', 'nvarchar(max)'), 1, 1, ''),
                    '')
                FROM dbo.Users AS u;
                """);

            migrationBuilder.DropTable(
                name: "UserRoleAssignments");
        }
    }
}
