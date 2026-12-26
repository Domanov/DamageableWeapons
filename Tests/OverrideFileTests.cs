using System.Collections.Generic;
using System.Text.Json;
using DamageableWeapons.Client.Parts;

namespace DamageableWeapons.Tests;

public class OverrideFileTests
{
    [Fact]
    public void ParsesPartMultiplierAndIgnore()
    {
        List<string> problems = new();

        Dictionary<string, OverrideFile.Entry> entries = OverrideFile.Parse(
            "{ \"5447a9cd4bdc2dbd208b4567\": { \"part\": \"barrel\", \"mult\": 2.5 }, \"6183afd850224f204c1da514\": { \"ignore\": true } }", problems);

        Assert.Empty(problems);
        Assert.Equal(2, entries.Count);
        Assert.True(OverrideFile.TryPart(entries["5447a9cd4bdc2dbd208b4567"], out PartKind kind));
        Assert.Equal(PartKind.Barrel, kind);
        Assert.Equal(2.5f, entries["5447a9cd4bdc2dbd208b4567"].Multiplier);
        Assert.True(entries["6183afd850224f204c1da514"].Ignore);
        Assert.Null(entries["6183afd850224f204c1da514"].Multiplier);
    }

    [Theory]
    [InlineData("Barrrel")]
    [InlineData("42")]
    public void UnknownPartIsReportedAndNotUsed(string part)
    {
        List<string> problems = new();

        Dictionary<string, OverrideFile.Entry> entries = OverrideFile.Parse("{ \"abc\": { \"part\": \"" + part + "\", \"mult\": 1.5 } }", problems);

        Assert.Single(problems);
        Assert.False(OverrideFile.TryPart(entries["abc"], out _));
        Assert.Equal(1.5f, entries["abc"].Multiplier);
    }

    [Fact]
    public void HandEditedFileIsAccepted()
    {
        Dictionary<string, OverrideFile.Entry> entries = OverrideFile.Parse(
            "{ // my gun\n \"abc\": { \"Part\": \"Barrel\", \"MULT\": \"2.5\", }, }", new List<string>());

        Assert.Equal("Barrel", entries["abc"].Part);
        Assert.Equal(2.5f, entries["abc"].Multiplier);
    }

    [Fact]
    public void MalformedJsonThrows()
    {
        Assert.ThrowsAny<JsonException>(() => OverrideFile.Parse("{ \"abc\": { \"part\": ", new List<string>()));
    }
}
