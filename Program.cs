using System.Collections.Concurrent;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var records = new ConcurrentDictionary<string, IntegratedRecord>(StringComparer.OrdinalIgnoreCase);

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/records", () => Results.Ok(records.Values.OrderBy(x => x.Source).ThenBy(x => x.ExternalId)));
app.MapGet("/api/summary", () => Results.Ok(new
{
    total = records.Count,
    bySource = records.Values.GroupBy(x => x.Source)
        .ToDictionary(x => x.Key, x => x.Count())
}));

app.MapPost("/api/imports", (List<SourceRecord> batch) =>
{
    if (batch.Count is 0 or > 1000)
        return Results.BadRequest(new { error = "Provide 1 to 1000 records." });

    var accepted = 0;
    var rejected = new List<object>();
    for (var i = 0; i < batch.Count; i++)
    {
        var input = batch[i];
        if (string.IsNullOrWhiteSpace(input.Source) ||
            string.IsNullOrWhiteSpace(input.ExternalId) ||
            string.IsNullOrWhiteSpace(input.Address) ||
            !double.IsFinite(input.Latitude) || !double.IsFinite(input.Longitude) ||
            input.Latitude is < -90 or > 90 || input.Longitude is < -180 or > 180)
        {
            rejected.Add(new { index = i, reason = "Missing fields or invalid coordinates." });
            continue;
        }

        var source = input.Source.Trim().ToUpperInvariant();
        var externalId = input.ExternalId.Trim().ToUpperInvariant();
        var address = Regex.Replace(input.Address.Trim(), @"\s+", " ");
        records[$"{source}:{externalId}"] = new IntegratedRecord(source, externalId, address,
            input.Latitude, input.Longitude, DateTimeOffset.UtcNow);
        accepted++;
    }
    return Results.Ok(new { accepted, rejected, stored = records.Count });
});

app.Run();

record SourceRecord(string Source, string ExternalId, string Address,
    double Latitude, double Longitude);
record IntegratedRecord(string Source, string ExternalId, string Address,
    double Latitude, double Longitude, DateTimeOffset ImportedAt);
