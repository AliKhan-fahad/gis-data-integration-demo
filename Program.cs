using GisDataIntegration;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var engine = new ImportEngine();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/records", () => Results.Ok(engine.Records()));
app.MapGet("/api/summary", () => Results.Ok(engine.Summary()));

app.MapPost("/api/imports", (List<SourceRecord?> batch) =>
{
    try
    {
        return Results.Ok(engine.Import(batch));
    }
    catch (ArgumentException error) { return Results.BadRequest(new { error = error.Message }); }
});

app.Run();
