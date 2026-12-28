using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalFinance.Infrastructure.Impl.Migrations
{
    /// <inheritdoc />
    public partial class RenameMioToPersonal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Profiles"
                SET "Name" = 'Personal'
                WHERE "Name" = 'Mío'
                  AND "Kind" = 'Real'
                  AND NOT EXISTS (SELECT 1 FROM "Profiles" WHERE "Name" = 'Personal');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Profiles"
                SET "Name" = 'Mío'
                WHERE "Name" = 'Personal'
                  AND "Kind" = 'Real'
                  AND NOT EXISTS (SELECT 1 FROM "Profiles" WHERE "Name" = 'Mío');
                """);
        }
    }
}
