using Bam.DependencyInjection;
using Bam.Test;
using YamlDotNet.Serialization;

namespace Bam.Tests;

/// <summary>
/// bam.base's YAML helpers write and read the same text across YamlDotNet versions (bam.base#76: 16.3.0 to 18.1.2 for
/// GHSA-r5w3-c3gf-w53h). The expected text was captured on 16.3.0, so a version that writes or reads differently fails here.
/// </summary>
[UnitTestMenu("Yaml round trip should")]
public class YamlRoundTripShould : UnitTestMenuContainer
{
    private const string ExpectedSampleYaml = "Name: bambot\nCount: 3\nEnabled: true\nTags:\n  - a\n  - 'b: c'\nSettings:\n  Host: localhost\n  Port: 8080\nChild:\n  Label: inner\n  Ratio: 0.5\n";

    public YamlRoundTripShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    [UnitTest]
    public void WriteAnObjectAsItAlwaysHas()
    {
        When.A<YamlSample>("writes a sample object as YAML",
            () => YamlSample.Create(),
            (sample) => Normalize(sample.ToYaml()))
        .TheTest
        .ShouldPass<string>((because, yaml) =>
        {
            because.ItsTrue($"the YAML text is unchanged, and the ignored property is left out ({yaml})", yaml == ExpectedSampleYaml);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void ReadWhatItWrote()
    {
        When.A<YamlSample>("reads back the YAML it wrote, typed and untyped",
            () => YamlSample.Create(),
            (sample) =>
            {
                string yaml = sample.ToYaml();
                return new ReadBackOutcome(yaml.FromYaml<YamlSample>(), (YamlSample)yaml.FromYaml(typeof(YamlSample)));
            })
        .TheTest
        .ShouldPass<ReadBackOutcome>((because, outcome) =>
        {
            because.ItsTrue("the typed read matches the original", outcome.Typed.SameAs(YamlSample.Create()));
            because.ItsTrue("the untyped read matches the original", outcome.Untyped.SameAs(YamlSample.Create()));
            because.ItsTrue("the ignored property is not written, so it reads back empty", outcome.Typed.Secret is null);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void SkipUnknownKeysOnlyWhenAsked()
    {
        When.A<string>("reads YAML carrying a key the type doesn't have",
            () => ExpectedSampleYaml + "Unknown: value\n",
            (yaml) =>
            {
                YamlSample lenient = yaml.FromYaml<YamlSample>(true);
                bool strictThrew;
                try
                {
                    yaml.FromYaml<YamlSample>(false);
                    strictThrew = false;
                }
                catch (YamlDotNet.Core.YamlException)
                {
                    strictThrew = true;
                }

                return new UnknownKeyOutcome(lenient, strictThrew);
            })
        .TheTest
        .ShouldPass<UnknownKeyOutcome>((because, outcome) =>
        {
            because.ItsTrue("the lenient read ignores the unknown key", outcome.Lenient.SameAs(YamlSample.Create()));
            because.ItsTrue("the strict read refuses it", outcome.StrictThrew);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void RoundTripAConfigFile()
    {
        string folder = Path.Combine(Path.GetTempPath(), "bam-base-76", Guid.NewGuid().ToString("N"));
        When.A<Dictionary<string, string>>("writes app settings to a YAML file and reads them back, as Config does",
            () => new Dictionary<string, string>
            {
                ["ApplicationName"] = "bambot",
                ["DatabaseConnection"] = "Host=db;Port=5432",
                ["Empty"] = string.Empty,
                ["Quoted"] = "it's: \"quoted\" # not a comment",
                ["Number"] = "007",
                ["Multiline"] = "one\ntwo",
            },
            (settings) =>
            {
                try
                {
                    FileInfo file = new FileInfo(Path.Combine(folder, "app.yaml"));
                    settings.ToYamlFile(file);
                    return new ConfigFileOutcome(Normalize(System.IO.File.ReadAllText(file.FullName)), file.FromYamlFile<Dictionary<string, string>>());
                }
                finally
                {
                    if (Directory.Exists(folder))
                    {
                        Directory.Delete(folder, true);
                    }
                }
            })
        .TheTest
        .ShouldPass<ConfigFileOutcome>((because, outcome) =>
        {
            because.ItsTrue($"the file text is unchanged ({outcome.Text})", outcome.Text == ExpectedConfigYaml);
            because.ItsTrue("every setting reads back exactly", outcome.Read.Count == 6
                && outcome.Read["ApplicationName"] == "bambot"
                && outcome.Read["DatabaseConnection"] == "Host=db;Port=5432"
                && outcome.Read["Empty"] == string.Empty
                && outcome.Read["Quoted"] == "it's: \"quoted\" # not a comment"
                && outcome.Read["Number"] == "007"
                && outcome.Read["Multiline"] == "one\ntwo");
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private const string ExpectedConfigYaml = "ApplicationName: bambot\nDatabaseConnection: Host=db;Port=5432\nEmpty: ''\nQuoted: \"it's: \\\"quoted\\\" # not a comment\"\nNumber: 007\nMultiline: >-\n  one\n\n  two\n";

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n");
    }

    private sealed record ReadBackOutcome(YamlSample Typed, YamlSample Untyped);

    private sealed record UnknownKeyOutcome(YamlSample Lenient, bool StrictThrew);

    private sealed record ConfigFileOutcome(string Text, Dictionary<string, string> Read);
}

/// <summary>A sample shape for <see cref="YamlRoundTripShould"/>: scalars, a list, a map, a nested object and an ignored property.</summary>
public sealed class YamlSample
{
    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }

    public bool Enabled { get; set; }

    public List<string> Tags { get; set; } = new List<string>();

    public Dictionary<string, string> Settings { get; set; } = new Dictionary<string, string>();

    public YamlSampleChild Child { get; set; } = new YamlSampleChild();

    [YamlIgnore]
    public string? Secret { get; set; }

    public static YamlSample Create()
    {
        return new YamlSample
        {
            Name = "bambot",
            Count = 3,
            Enabled = true,
            Tags = new List<string> { "a", "b: c" },
            Settings = new Dictionary<string, string> { ["Host"] = "localhost", ["Port"] = "8080" },
            Child = new YamlSampleChild { Label = "inner", Ratio = 0.5 },
            Secret = "not written",
        };
    }

    public bool SameAs(YamlSample other)
    {
        return Name == other.Name && Count == other.Count && Enabled == other.Enabled
            && Tags.SequenceEqual(other.Tags)
            && Settings.Count == other.Settings.Count && Settings.All(pair => other.Settings.TryGetValue(pair.Key, out string? value) && value == pair.Value)
            && Child.Label == other.Child.Label && Child.Ratio == other.Child.Ratio;
    }
}

/// <summary>The nested object in <see cref="YamlSample"/>.</summary>
public sealed class YamlSampleChild
{
    public string Label { get; set; } = string.Empty;

    public double Ratio { get; set; }
}
