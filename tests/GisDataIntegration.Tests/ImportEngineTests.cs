using GisDataIntegration;

namespace GisDataIntegration.Tests;

public class ImportEngineTests
{
    [Fact]
    public void Replaying_same_record_is_unchanged_then_changed_payload_updates()
    {
        var engine = new ImportEngine();
        var sample = new SourceRecord(" sample a ", " id-1 ", "10  Example Street", 1, 2);

        Assert.Equal(1, engine.Import([sample]).Created);
        var original = Assert.Single(engine.Records());
        Assert.Equal("SAMPLE A", original.Source);
        Assert.Equal("10 Example Street", original.Address);

        Assert.Equal(1, engine.Import([sample]).Unchanged);
        Assert.Equal(original.UpdatedAt, Assert.Single(engine.Records()).UpdatedAt);
        Assert.Equal(1, engine.Import([sample with { Latitude = 3 }]).Updated);
        Assert.Equal(3, Assert.Single(engine.Records()).Latitude);
    }

    [Fact]
    public void Duplicate_key_and_bad_coordinates_are_rejected_with_indices()
    {
        var engine = new ImportEngine();
        var result = engine.Import([
            new("sample", "one", "Example", 1, 2),
            new(" SAMPLE ", " ONE ", "Changed", 2, 3),
            new("sample", "two", "Example", 91, 2)
        ]);

        Assert.Equal(1, result.Created);
        Assert.Equal(new[] { 1, 2 }, result.Rejected.Select(x => x.Index));
        Assert.Equal(1, result.Stored);
    }
}
