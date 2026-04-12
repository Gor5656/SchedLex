using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace SchedLex_Test.Data;

public interface IDatabaseSchemaInitializer
{
    Task EnsureSchemaAsync();
}

public class DatabaseSchemaInitializer(AppDbContext dbContext) : IDatabaseSchemaInitializer
{
    public async Task EnsureSchemaAsync()
    {
        await dbContext.Database.EnsureCreatedAsync();

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "Users" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
                "FullName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PasswordHash" TEXT NOT NULL,
                "Role" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_Email" ON "Users" ("Email");
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "CourtroomAvailabilities" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CourtroomAvailabilities" PRIMARY KEY AUTOINCREMENT,
                "CourtroomId" INTEGER NOT NULL,
                "StartTime" TEXT NOT NULL,
                "EndTime" TEXT NOT NULL,
                "Reason" TEXT NOT NULL,
                CONSTRAINT "FK_CourtroomAvailabilities_Courtrooms_CourtroomId" FOREIGN KEY ("CourtroomId") REFERENCES "Courtrooms" ("Id") ON DELETE CASCADE
            );
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_CourtroomAvailabilities_CourtroomId" ON "CourtroomAvailabilities" ("CourtroomId");
            """);

        await AddColumnIfMissingAsync("Hearings", "ScheduledByUserId", "INTEGER NULL");
        await AddColumnIfMissingAsync("Hearings", "ReviewedByUserId", "INTEGER NULL");
        await AddColumnIfMissingAsync("Hearings", "ReviewNotes", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync("Hearings", "CreatedAt", "TEXT NOT NULL DEFAULT '2026-04-07T00:00:00Z'");
        await AddColumnIfMissingAsync("Hearings", "ReviewedAt", "TEXT NULL");
        await AddColumnIfMissingAsync("AvailabilityBlocks", "UserId", "INTEGER NULL");
        await AddColumnIfMissingAsync("Users", "ParticipantId", "INTEGER NULL");
        await AddColumnIfMissingAsync("Users", "MustChangePassword", "INTEGER NOT NULL DEFAULT 0");

        await dbContext.Database.ExecuteSqlRawAsync("""
            UPDATE "AvailabilityBlocks"
            SET "UserId" = (
                SELECT "Users"."Id"
                FROM "Users"
                WHERE "Users"."ParticipantId" = "AvailabilityBlocks"."ParticipantId"
                ORDER BY "Users"."Id"
                LIMIT 1
            )
            WHERE "UserId" IS NULL;
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "CaseDefenders" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CaseDefenders" PRIMARY KEY AUTOINCREMENT,
                "CaseId" INTEGER NOT NULL,
                "DefenderId" INTEGER NOT NULL,
                CONSTRAINT "FK_CaseDefenders_CourtCases_CaseId" FOREIGN KEY ("CaseId") REFERENCES "CourtCases" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_CaseDefenders_Participants_DefenderId" FOREIGN KEY ("DefenderId") REFERENCES "Participants" ("Id") ON DELETE RESTRICT
            );
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CaseDefenders_CaseId_DefenderId" ON "CaseDefenders" ("CaseId", "DefenderId");
            """);

        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_CaseDefenders_DefenderId" ON "CaseDefenders" ("DefenderId");
            """);

        if (await ColumnExistsAsync("CourtCases", "DefenderId"))
        {
            await dbContext.Database.ExecuteSqlRawAsync("""
                INSERT OR IGNORE INTO "CaseDefenders" ("CaseId", "DefenderId")
                SELECT "Id", "DefenderId"
                FROM "CourtCases"
                WHERE "DefenderId" IS NOT NULL AND "DefenderId" > 0;
                """);
        }
    }

    private async Task<bool> ColumnExistsAsync(string tableName, string columnName)
    {
        await using var connection = (SqliteConnection)dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{tableName}')";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task AddColumnIfMissingAsync(string tableName, string columnName, string definition)
    {
        await using var connection = (SqliteConnection)dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        var exists = false;
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{tableName}')";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                exists = true;
                break;
            }
        }

        await reader.DisposeAsync();

        if (!exists)
        {
            await using var alterCommand = connection.CreateCommand();
            alterCommand.CommandText = $"""ALTER TABLE "{tableName}" ADD COLUMN "{columnName}" {definition};""";
            await alterCommand.ExecuteNonQueryAsync();
        }
    }
}
