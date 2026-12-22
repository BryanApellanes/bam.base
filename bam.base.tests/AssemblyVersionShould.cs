using System.Reflection;
using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Tests;

[UnitTestMenu("bam.base's assembly version should", Selector = "asmv")]
public class AssemblyVersionShould : UnitTestMenuContainer
{
    public AssemblyVersionShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    // bam.base#82: GenerateAssemblyInfo was off and AssemblyInfo.cs had no AssemblyVersion, so bam.base.dll was 0.0.0.0
    // whatever PackageVersion said. The SDK now writes the version attributes from PackageVersion, the number a release
    // bumps and the nuget.org package carries.
    [UnitTest]
    public void FollowThePackageVersion()
    {
        When.A<AssemblyVersionShould>("reads bam.base.dll's assembly, file and informational versions",
            () => this,
            _ =>
            {
                Assembly assembly = typeof(ServiceRegistry).Assembly;
                AssemblyFileVersionAttribute? file = assembly.GetCustomAttribute<AssemblyFileVersionAttribute>();
                AssemblyInformationalVersionAttribute? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                AssemblyCopyrightAttribute? copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>();
                return new VersionOutcome(assembly.GetName().Version ?? new Version(0, 0, 0, 0), file?.Version, informational?.InformationalVersion, copyright?.Copyright);
            })
            .TheTest
            .ShouldPass<VersionOutcome>((because, outcome) =>
            {
                // The package version without any prerelease suffix or build metadata ("3.0.0" from "3.0.0+sha" or "3.1.0-preview.2+sha").
                string release = (outcome.Informational ?? string.Empty).Split('+')[0].Split('-')[0];
                because.ItsTrue($"the assembly version isn't 0.0.0.0 ({outcome.Assembly})", outcome.Assembly != new Version(0, 0, 0, 0));
                because.ItsTrue($"the informational version is the package version ({outcome.Informational})", Version.TryParse(release, out Version? _));
                because.ItsTrue($"the assembly version is the package version's ({outcome.Assembly} vs {release}.0)", outcome.Assembly.ToString() == $"{release}.0");
                because.ItsTrue($"the file version matches it ({outcome.File})", outcome.File == $"{release}.0");
                because.ItsTrue($"AssemblyInfo.cs's copyright is still there, once ({outcome.Copyright})", outcome.Copyright == "Copyright © Bryan Apellanes 2024");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private sealed record VersionOutcome(Version Assembly, string? File, string? Informational, string? Copyright);
}
