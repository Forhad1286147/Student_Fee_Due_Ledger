using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace StudentFeeLedger.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task EnsureDatabaseAndMigrateAsync(
        AppDbContext dbContext,
        CancellationToken ct = default)
    {
        if (!dbContext.Database.IsRelational())
        {
            return;
        }

        var connectionString = dbContext.Database.GetConnectionString();
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            await EnsurePostgresDatabaseExistsAsync(connectionString, ct);
        }

        await dbContext.Database.MigrateAsync(ct);
    }

    private static async Task EnsurePostgresDatabaseExistsAsync(
        string connectionString,
        CancellationToken ct)
    {
        var targetBuilder = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = targetBuilder.Database;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            return;
        }

        var adminBuilder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "postgres"
        };

        try
        {
            await using var conn = new NpgsqlConnection(adminBuilder.ConnectionString);
            await conn.OpenAsync(ct);

            await using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT 1 FROM pg_database WHERE datname = @name;";
            checkCmd.Parameters.Add(new NpgsqlParameter("@name", databaseName));
            var exists = await checkCmd.ExecuteScalarAsync(ct);

            if (exists is null || exists is DBNull)
            {
                var safeIdentifier = "\"" + databaseName.Replace("\"", "\"\"") + "\"";
                await using var createCmd = conn.CreateCommand();
                createCmd.CommandText = $"CREATE DATABASE {safeIdentifier};";
                await createCmd.ExecuteNonQueryAsync(ct);
            }
        }
        catch (PostgresException)
        {
            // Ignore if the DB user lacks CREATEDB privileges on a pre-provisioned database;
            // MigrateAsync will connect directly to the target database.
        }
    }
}
