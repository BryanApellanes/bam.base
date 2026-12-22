using System.Reflection;
using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Tests;

[UnitTestMenu("bam.base's assembly versions should", Selector = "asmv")]
public class AssemblyVersionShould : UnitTestMenuContainer
{
    public AssemblyVersionShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    // bam.base#82: GenerateAssemblyInfo was off and nothing set AssemblyVersion, so bam.base.dll and
    // bam.base.compilation.dll were 0.0.0.0 whatever PackageVersion said. build/Version.props now stamps each assembly
    // from its PackageVersion, which it also embeds as AssemblyMetadata("PackageVersion"). Comparing against that, and
    // not against another attribute derived the same way, is what lets CI's -p:Version=9.9.9 build catch a consumer's
    // Version restamping the assembly.
    [UnitTest]
    public void FollowThePackageVersion()
    {
        When.A<AssemblyVersionShould>("reads bam.base's and bam.base.compilation's versions and the package version each embeds",
            () => this,
            _ => new VersionOutcome(Read(typeof(ServiceRegistry).Assembly), Read(typeof(Bam.ICompiler).Assembly)))
            .TheTest
            .ShouldPass<VersionOutcome>((because, outcome) =>
            {
                foreach (StampedVersions stamped in new[] { outcome.Base, outcome.Compilation })
                {
                    // The release part of the package version: "3.0.0" from "3.0.0", "3.1.0" from "3.1.0-preview.2".
                    string release = (stamped.PackageVersion ?? string.Empty).Split('+')[0].Split('-')[0];
                    because.ItsTrue($"{stamped.Name} embeds its package version ({stamped.PackageVersion})", Version.TryParse(release, out Version? _));
                    because.ItsTrue($"{stamped.Name}'s assembly version isn't 0.0.0.0 ({stamped.Assembly})", stamped.Assembly != new Version(0, 0, 0, 0));
                    because.ItsTrue($"{stamped.Name}'s assembly version is the package version's ({stamped.Assembly} vs {release}.0)", stamped.Assembly.ToString() == $"{release}.0");
                    because.ItsTrue($"{stamped.Name}'s file version is too ({stamped.File})", stamped.File == $"{release}.0");
                    because.ItsTrue($"{stamped.Name}'s informational version starts with the package version ({stamped.Informational})",
                        stamped.Informational is string informational && (informational == stamped.PackageVersion || informational.StartsWith($"{stamped.PackageVersion}+", StringComparison.Ordinal)));
                }
                because.ItsTrue($"bam.base keeps AssemblyInfo.cs's copyright ({outcome.Base.Copyright})", outcome.Base.Copyright == "Copyright © Bryan Apellanes 2024");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static StampedVersions Read(Assembly assembly)
    {
        string? packageVersion = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Where(metadata => metadata.Key == "PackageVersion")
            .Select(metadata => metadata.Value)
            .FirstOrDefault();
        return new StampedVersions(
            assembly.GetName().Name ?? "(unnamed)",
            assembly.GetName().Version ?? new Version(0, 0, 0, 0),
            assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version,
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            packageVersion,
            assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright);
    }

    private sealed record StampedVersions(string Name, Version Assembly, string? File, string? Informational, string? PackageVersion, string? Copyright);

    private sealed record VersionOutcome(StampedVersions Base, StampedVersions Compilation);
}
