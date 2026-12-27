using System.Text;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalFinance.Infrastructure.Impl.Migrations
{
    /// <inheritdoc />
    public partial class AddBackupSupport : Migration
    {
        private static readonly string[] TrackedTables =
        [
            "Profiles",
            "Ledgers",
            "JointMembers",
            "JointShares",
            "Institutions",
            "Accounts",
            "Categories",
            "Transactions"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = new StringBuilder();
            sql.AppendLine(
                """
                CREATE TABLE IF NOT EXISTS "DataChangeState" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataChangeState" PRIMARY KEY,
                    "Version" INTEGER NOT NULL
                );
                """);
            sql.AppendLine(
                """
                INSERT OR IGNORE INTO "DataChangeState" ("Id", "Version") VALUES (1, 1);
                """);

            foreach (var table in TrackedTables)
            {
                sql.AppendLine(
                    $"""
                    CREATE TRIGGER IF NOT EXISTS "TR_{table}_Insert"
                    AFTER INSERT ON "{table}"
                    BEGIN
                        UPDATE "DataChangeState" SET "Version" = "Version" + 1 WHERE "Id" = 1;
                    END;
                    """);
                sql.AppendLine(
                    $"""
                    CREATE TRIGGER IF NOT EXISTS "TR_{table}_Update"
                    AFTER UPDATE ON "{table}"
                    BEGIN
                        UPDATE "DataChangeState" SET "Version" = "Version" + 1 WHERE "Id" = 1;
                    END;
                    """);
                sql.AppendLine(
                    $"""
                    CREATE TRIGGER IF NOT EXISTS "TR_{table}_Delete"
                    AFTER DELETE ON "{table}"
                    BEGIN
                        UPDATE "DataChangeState" SET "Version" = "Version" + 1 WHERE "Id" = 1;
                    END;
                    """);
            }

            migrationBuilder.Sql(sql.ToString());
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var sql = new StringBuilder();
            foreach (var table in TrackedTables)
            {
                sql.AppendLine($"""DROP TRIGGER IF EXISTS "TR_{table}_Insert";""");
                sql.AppendLine($"""DROP TRIGGER IF EXISTS "TR_{table}_Update";""");
                sql.AppendLine($"""DROP TRIGGER IF EXISTS "TR_{table}_Delete";""");
            }

            sql.AppendLine("""DROP TABLE IF EXISTS "DataChangeState";""");
            migrationBuilder.Sql(sql.ToString());
        }
    }
}
