# Narity Reporter database provider template

A small, MIT-licensed reference implementation of a custom database provider for Narity Reporter. Fork it to add a different database dialect or ADO.NET driver. It depends on the published Narity.Reporter SDK and Microsoft.Data.Sqlite, not the official Reporter SQLite adapter or any private source.

## Run

Install the .NET 10 SDK. From the repository root:

```sh
dotnet run --project tests/ProviderChecks
dotnet run --project examples/RenderPdf
```

The demo creates a temporary fictional SQLite database, reads it through the custom adapter, renders the bundled order summary to `out.pdf` and deletes the temporary database. Expect two orders, REF-1001 and REF-1002, and a total of 191.34 (different from the report’s saved data). The SDK adds a watermark unless licensed. The original report fixture is from [reporter-examples](https://github.com/narityco/reporter-examples) (MIT). The Reporter SDK itself is separately licensed.

## Extend it

1. Replace the SQLite driver package in `src/ReferenceProvider/ReferenceProvider.csproj`.
2. Implement `IDbProvider`: name, dialect, connection factory, connection-string composition (use the driver's builder), health query, command preparation, and native value extraction. Return an unopened connection; the caller disposes it. Keep credentials out of logs.
3. Implement `ISqlDialect`: quote each identifier component, produce matching parameter placeholders, declare join and lexical capabilities and parameter limits. Start with comparisons and ranges local. Enable pushdown only after testing equivalence with Reporter’s canonical semantics; collation, time zones, decimal precision and nulls can differ. Never interpolate parameter values.
4. Supply the provider directly to `DbRowSource` as shown in the demo. This does not install a provider into the standalone Reporter CLI or viewer.
5. Adapt the checks for your database, including multi-table joins, parameters, selection semantics, nullable fields, temporal values and precision. Add a rendering comparison with a known expected result before claiming support.

This template is educational, not a replacement for the supported SQLite package. It intentionally omits stored procedures and optional connection-form controls; unsupported operations should be reported rather than silently approximated. Use read-only credentials and trusted report definitions with any live database.

[Reporter database documentation](https://reporter.narity.com/connect-database.html) · [SDK license](https://reporter.narity.com/licence.html)
