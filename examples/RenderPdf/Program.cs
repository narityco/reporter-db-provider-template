using Microsoft.Data.Sqlite;
using Reporter.Engine.Data;
using Reporter.Engine.Format;
using Reporter.Engine.Formula;
using Reporter.Engine.Layout;
using Reporter.Engine.Render;
using Reporter.Model;
using Reporter.Rpt;
using Reporter.ReferenceProvider;

string path = Path.Combine(Path.GetTempPath(), "reporter-reference-" + Guid.NewGuid().ToString("N") + ".db");
try
{
    var builder = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false };
    using (var seed = new SqliteConnection(builder.ConnectionString))
    {
        seed.Open();
        using var command = seed.CreateCommand();
        command.CommandText = """
            CREATE TABLE ORDERS (ID TEXT, CUSTOMER TEXT, AMOUNT NUMERIC);
            INSERT INTO ORDERS VALUES ('REF-1001', 'Example Orchard', 100.00), ('REF-1002', 'Sample Workshop', 91.34);
            """;
        command.ExecuteNonQuery();
    }
    IDbProvider provider = new ReferenceProvider();
    string report = Path.Combine(AppContext.BaseDirectory, "order-summary.rpt");
    ReportModel model = ReportModelBuilder.FromRpt(report);
    IReadOnlyDictionary<string, FormulaValue> parameters = ParameterBinding.Resolve(
        model, new Dictionary<string, string>(), useSavedValues: false);
    var source = new DbRowSource(() => provider.Open(builder.ConnectionString),
        provider.Dialect, provider.PrepareCommand, provider.ReadValue);
    model = ReportDataBinder.Bind(model, source, parameters, report);
    var document = Paginator.Paginate(model, new PdfTextMeasurer(), Locale.EnGb, parameters);
    PdfRenderer.RenderToFile(document, model, "out.pdf");
    Console.WriteLine($"Rendered {document.Pages.Count} page(s) to out.pdf.");
}
finally
{
    File.Delete(path);
}
