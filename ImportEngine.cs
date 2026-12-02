using System.Text.RegularExpressions;

namespace GisDataIntegration;

public sealed record SourceRecord(string? Source, string? ExternalId, string? Address,
    double Latitude, double Longitude);
public sealed record IntegratedRecord(string Source, string ExternalId, string Address,
    double Latitude, double Longitude, DateTimeOffset UpdatedAt);
public sealed record RejectedRecord(int Index, string Reason);
public sealed record ImportResult(int Created, int Updated, int Unchanged, RejectedRecord[] Rejected, int Stored);
public sealed record ImportSummary(int Total, Dictionary<string, int> BySource);

public sealed class ImportEngine
{
    private readonly Dictionary<(string Source, string ExternalId), IntegratedRecord> _records = [];
    private readonly object _gate = new();

    public ImportResult Import(IReadOnlyList<SourceRecord?> batch)
    {
        if (batch.Count is 0 or > 1000)
            throw new ArgumentException("Provide 1 to 1000 records.");

        var created = 0;
        var updated = 0;
        var unchanged = 0;
        var rejected = new List<RejectedRecord>();
        var seen = new HashSet<(string, string)>();
        lock (_gate)
        {
            for (var index = 0; index < batch.Count; index++)
            {
                if (!TryNormalize(batch[index], out var normalized))
                {
                    rejected.Add(new(index, "Required fields, lengths, or coordinates are invalid."));
                    continue;
                }

                var key = (normalized.Source, normalized.ExternalId);
                if (!seen.Add(key))
                {
                    rejected.Add(new(index, "Duplicate source and external ID in this batch."));
                    continue;
                }

                if (!_records.TryGetValue(key, out var existing))
                {
                    _records[key] = normalized;
                    created++;
                }
                else if (existing.Address == normalized.Address &&
                         existing.Latitude == normalized.Latitude && existing.Longitude == normalized.Longitude)
                {
                    unchanged++;
                }
                else
                {
                    _records[key] = normalized;
                    updated++;
                }
            }
            return new(created, updated, unchanged, [.. rejected], _records.Count);
        }
    }

    public IntegratedRecord[] Records()
    {
        lock (_gate) return [.. _records.Values.OrderBy(x => x.Source).ThenBy(x => x.ExternalId)];
    }

    public ImportSummary Summary()
    {
        lock (_gate)
            return new(_records.Count, _records.Values.GroupBy(x => x.Source)
                .ToDictionary(x => x.Key, x => x.Count()));
    }

    private static bool TryNormalize(SourceRecord? input, out IntegratedRecord result)
    {
        result = null!;
        if (input is null || string.IsNullOrWhiteSpace(input.Source) ||
            string.IsNullOrWhiteSpace(input.ExternalId) || string.IsNullOrWhiteSpace(input.Address) ||
            !double.IsFinite(input.Latitude) || !double.IsFinite(input.Longitude) ||
            input.Latitude is < -90 or > 90 || input.Longitude is < -180 or > 180)
            return false;

        var source = input.Source.Trim().ToUpperInvariant();
        var externalId = input.ExternalId.Trim().ToUpperInvariant();
        var address = Regex.Replace(input.Address.Trim(), @"\s+", " ");
        if (source.Length > 80 || externalId.Length > 80 || address.Length > 250)
            return false;
        result = new(source, externalId, address, input.Latitude, input.Longitude, DateTimeOffset.UtcNow);
        return true;
    }
}
