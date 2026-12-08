using System.Reflection;
using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Tests;

/// <summary>
/// Covers bam.base#64: runtime compilation lives in bam.base.compilation, so bam.base itself carries no Roslyn.
/// </summary>
[UnitTestMenu("Compilation split should", Selector = "cmps")]
public class CompilationSplitShould : UnitTestMenuContainer
{
    public CompilationSplitShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    [UnitTest]
    public void LeaveBamBaseWithoutAReferenceToRoslyn()
    {
        When.A<Assembly>("is bam.base, and its referenced assemblies are listed",
            () => typeof(ServiceRegistry).Assembly,
            assembly => new ReferenceOutcome(
                assembly.GetName().Name ?? string.Empty,
                assembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).Where(name => name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)).ToArray(),
                typeof(RoslynCompiler).Assembly.GetName().Name ?? string.Empty))
            .TheTest
            .ShouldPass<ReferenceOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the assembly checked is bam.base ({outcome.Assembly})", outcome.Assembly == "bam.base");
                because.ItsTrue($"it references no Microsoft.CodeAnalysis assembly ({string.Join(", ", outcome.RoslynReferences)})", outcome.RoslynReferences.Length == 0);
                because.ItsTrue($"RoslynCompiler lives in bam.base.compilation ({outcome.CompilerAssembly})", outcome.CompilerAssembly == "bam.base.compilation");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void CompileADirectoryIntoALoadableAssembly()
    {
        When.A<DirectoryInfo>("holds one C# file, and is compiled with ToAssembly",
            () =>
            {
                DirectoryInfo directory = new DirectoryInfo(Path.Combine(Path.GetTempPath(), "bam-base-64-" + Guid.NewGuid().ToString("N")));
                directory.Create();
                File.WriteAllText(Path.Combine(directory.FullName, "Greeter.cs"), "namespace Compiled { public static class Greeter { public static string Greet(string name) { return \"hello \" + name; } } }");
                return directory;
            },
            directory =>
            {
                try
                {
                    Assembly assembly = directory.ToAssembly("bam-base-64-compiled", out byte[] bytes);
                    MethodInfo? greet = assembly.GetType("Compiled.Greeter")?.GetMethod("Greet");
                    string? greeting = greet?.Invoke(null, new object[] { "bam" }) as string;
                    return new CompileOutcome(bytes.Length, greeting);
                }
                finally
                {
                    directory.Delete(true);
                }
            })
            .TheTest
            .ShouldPass<CompileOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the compiler produced bytes ({outcome.ByteCount})", outcome.ByteCount > 0);
                because.ItsTrue($"the loaded type runs ({outcome.Greeting})", outcome.Greeting == "hello bam");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private sealed record ReferenceOutcome(string Assembly, string[] RoslynReferences, string CompilerAssembly);

    private sealed record CompileOutcome(int ByteCount, string? Greeting);
}
