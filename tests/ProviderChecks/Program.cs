using System.Data;
using Microsoft.Data.Sqlite;
using Reporter.Engine.Data;
using Reporter.Model;
using Reporter.ReferenceProvider;

static void Check(bool condition, string reason)
{
    if (!condition) throw new Exception(reason);
}

IDbProvider provider = new ReferenceProvider();
ISqlDialect dialect = provider.Dialect;
Check(dialect.QuoteIdentifier("Order Details") == "\"Order Details\"", "identifier quoting");
Check(dialect.QuoteIdentifier("a\"b") == "\"a\"\"b\"", "embedded quote");
Check(dialect.ParameterPlaceholder(0) == "@p0", "placeholder");
Check(!dialect.CanPushComparison(FieldValueType.String, false), "conservative comparison");
Check(dialect.NumericRangeColumn("amount") is null, "local numeric ranges");

string file = Path.Combine(Path.GetTempPath(), "provider-check-" + Guid.NewGuid().ToString("N") + ".db");
var builder = new SqliteConnectionStringBuilder { DataSource = file, Pooling = false };
try
{
    using (var seed = new SqliteConnection(builder.ConnectionString))
    {
        seed.Open();
        using var c = seed.CreateCommand();
        c.CommandText = """
            CREATE TABLE "Order Details" (id INTEGER, name TEXT, amount NUMERIC, day TEXT);
            INSERT INTO "Order Details" VALUES (1, 'Alice', 19.25, '2026-12-10'), (2, NULL, 0, NULL);
            """;
        c.ExecuteNonQuery();
    }
    using var db = provider.Open(builder.ConnectionString);
    Check(db.State == ConnectionState.Closed, "unopened connection contract");
    db.Open();
    using var command = db.CreateCommand();
    command.CommandText = $"SELECT name, amount, day FROM {dialect.QuoteIdentifier("Order Details")} WHERE id = {dialect.ParameterPlaceholder(0)}";
    provider.PrepareCommand(command);
    var parameter = command.CreateParameter();
    parameter.ParameterName = dialect.ParameterPlaceholder(0);
    parameter.Value = 1;
    command.Parameters.Add(parameter);
    using (var reader = command.ExecuteReader())
    {
        Check(reader.Read(), "bound query returns row");
        Check((string?)provider.ReadValue(reader, 0) == "Alice", "text");
        Check(Convert.ToDecimal(provider.ReadValue(reader, 1)) == 19.25m, "decimal");
        Check((string?)provider.ReadValue(reader, 2) == "2026-12-10", "date text");
    }
    parameter.Value = 2;
    using (var reader = command.ExecuteReader())
    {
        Check(reader.Read(), "null row");
        Check(provider.ReadValue(reader, 0) == DBNull.Value, "preserve null");
    }
    command.Parameters.Clear();
    command.CommandText = """SELECT count(*) FROM (SELECT 1 AS id) a FULL OUTER JOIN (SELECT 2 AS id) b ON a.id=b.id""";
    Check(Convert.ToInt32(command.ExecuteScalar()) == 2, "full outer join");
    command.CommandText = provider.ConnectionTestSql;
    Check(Convert.ToInt32(command.ExecuteScalar()) == 1, "connection test");
    Console.WriteLine("Provider checks passed.");
}
finally { File.Delete(file); }
