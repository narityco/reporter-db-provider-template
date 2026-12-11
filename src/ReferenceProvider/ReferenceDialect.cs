using System.Globalization;
using Reporter.Engine.Data;
using Reporter.Model;

namespace Reporter.ReferenceProvider;

public sealed class ReferenceDialect : ISqlDialect
{
    public string QuoteIdentifier(string name)
    {
        if (name.Contains('\0'))
            throw new ArgumentException("Invalid identifier.");
        return "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    public string ParameterPlaceholder(int index) =>
        "@p" + index.ToString(CultureInfo.InvariantCulture);

    // The pinned driver bundles a SQLite version that supports full outer joins.
    public bool SupportsFullOuterJoin => true;
    public int MaxParameters => 999;

    public SqlCommandLexicalFeatures CommandLexicalFeatures =>
        SqlCommandLexicalFeatures.BracketIdentifiers | SqlCommandLexicalFeatures.BacktickIdentifiers;

    // Start conservatively: leave all comparisons/ranges to Reporter until parity
    // with the target database's types, collation and null semantics is proven.
    public bool CanPushComparison(FieldValueType type, bool fieldToField) => false;
    public string? DateRangeColumn(string columnSql) => null;
    public string? DateTimeRangeColumn(string columnSql) => null;
    public string? NumericRangeColumn(string columnSql) => null;
    public string? TextEqualityPattern(string value) => null;
    public string? SingletonTextInPrefix(string value) => null;
}
