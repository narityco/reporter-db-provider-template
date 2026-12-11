using System.Data.Common;
using Microsoft.Data.Sqlite;
using Reporter.Engine.Data;

namespace Reporter.ReferenceProvider;

// A deliberately small adapter. The SDK owns query generation and row binding.
public sealed class ReferenceProvider : IDbProvider
{
    public string Name => "reference-sqlite";
    public ISqlDialect Dialect { get; } = new ReferenceDialect();
    public string ConnectionTestSql => "SELECT 1";

    // Despite the interface name, return an unopened connection; the caller owns it.
    public DbConnection Open(string connectionString)
    {
        var options = new SqliteConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(options.DataSource))
            throw new ArgumentException("A database file is required.");
        options.Mode = SqliteOpenMode.ReadOnly;
        return new SqliteConnection(options.ConnectionString);
    }

    public string ComposeConnectionString(ConnectionParts parts)
    {
        // Only map the supported field; do not concatenate untrusted text.
        if (string.IsNullOrWhiteSpace(parts.Database))
            return string.Empty;
        return new SqliteConnectionStringBuilder
        {
            DataSource = parts.Database,
            Mode = SqliteOpenMode.ReadOnly,
        }.ConnectionString;
    }

    public ConnectionFormHints Hints(ConnectionParts parts) =>
        new("Database file", ShowHostPort: false, ShowPassword: false);

    // SQLite binds named parameters without special configuration.
    public void PrepareCommand(DbCommand command) { }

    // Preserve driver values and DBNull; the engine performs canonical conversion.
    public object? ReadValue(DbDataReader reader, int ordinal) => reader.GetValue(ordinal);
}
