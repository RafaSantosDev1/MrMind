using Microsoft.EntityFrameworkCore;

namespace IdeaHub.Infrastructure.Persistence;

/// <summary>
/// Idempotently upgrades local SQLite development databases when new columns or tables are added.
/// </summary>
public static class SqliteSchemaHelper
{
    public static async Task EnsureSchemaUpToDateAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlite())
        {
            return;
        }

        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        var hasLikeCount = false;
        await using (var pragmaCmd = connection.CreateCommand())
        {
            pragmaCmd.CommandText = "PRAGMA table_info('ideas');";
            await using var reader = await pragmaCmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), "like_count", StringComparison.OrdinalIgnoreCase))
                {
                    hasLikeCount = true;
                    break;
                }
            }
        }

        if (!hasLikeCount)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "ALTER TABLE ideas ADD COLUMN like_count INTEGER NOT NULL DEFAULT 0;",
                cancellationToken);
        }

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS idea_comments (
                id TEXT NOT NULL CONSTRAINT PK_idea_comments PRIMARY KEY,
                idea_id TEXT NOT NULL,
                author_name TEXT NOT NULL,
                content TEXT NOT NULL,
                language_code TEXT NULL,
                created_at TEXT NOT NULL,
                CONSTRAINT FK_idea_comments_ideas_idea_id FOREIGN KEY (idea_id) REFERENCES ideas (id) ON DELETE RESTRICT
            );
            CREATE INDEX IF NOT EXISTS IX_idea_comments_idea_id_created_at
                ON idea_comments (idea_id, created_at);
            CREATE INDEX IF NOT EXISTS IX_ideas_like_count_created_at
                ON ideas (like_count, created_at);
            """,
            cancellationToken);
    }
}
