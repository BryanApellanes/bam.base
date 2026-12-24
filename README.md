# bam.base

Base of the Bam Framework — core primitives shared by every other `bam.*` library: dependency injection, data-access contracts, logging, serialization, and process/OS utilities.

## Overview

`bam.base` is the foundational, dependency-free layer that the rest of the Bam Toolkit builds on. It has no `ProjectReference`s of its own — everything else in the framework references it, directly or transitively.

It provides the framework's custom dependency-injection container (`ServiceRegistry` / `DependencyProvider`, under `DependencyInjection/`) used in place of `Microsoft.Extensions.DependencyInjection`; the core data-access contracts consumed by `bam.data*` and `bamdb` (`IDao`, `IDaoRepository`, `IQuery`, `IRepository`, schema interfaces under `Data/Schema/`, and code-generation contracts under `Data/Repositories/` such as `IWrapperGenerator` and `ISourceGenerator`); the logging abstractions (`Logging/ILogger`, `Logger`, `LogEntry`, `Loggable`) that back `bam.logging`; pluggable serialization (`Serialization/` — JSON via Newtonsoft, XML, YAML via YamlDotNet); the `ServiceProxy` contracts consumed by `bam.protocol`; and general-purpose primitives — `BamHome`/`BamDir`/`BamProfile` (the `~/.bam` conventions the whole toolkit relies on), `Exec`/`ProcessInfo` (process execution), and a large set of extension methods (`StringExtensions`, `ReflectionExtensions`, `EnumerableExtensions`, etc.).

It also embeds smaller, self-contained sub-projects: `bam.base.transformers` (byte/value transformer pipelines), `bam.extensions`, and `bam.base.compilation`. `bam.base.compilation` holds runtime C# compilation (`RoslynCompiler`, the `*MetadataReferenceResolver` types, `ICompiler`, `DirectoryInfo.ToAssembly`) and is the only project here that references Roslyn (`Microsoft.CodeAnalysis.CSharp`). It was split out so apps built on bam.base don't carry the compiler (bam.base#64); reference it only if you compile code at run time. The namespace is still `Bam`.

## Key Classes

| Class / Interface | Description |
|---|---|
| `ServiceRegistry` | Fluent DI container (`For<T>().Use<TImpl>()`) used across the entire toolkit instead of a third-party DI framework. |
| `DependencyProvider` | Resolves dependencies registered on a `ServiceRegistry`. |
| `Loggable` | Base class giving any type `ILogger`-backed logging (`Bam.Logging` namespace). |
| `IDao` / `IDaoRepository` / `IRepository` | Core data-access contracts implemented by generated DAOs and consumed by `bam.data*`/`bamdb`. |
| `BamHome` / `BamDir` / `BamProfile` | Resolve the `~/.bam` home directory conventions (build output, packages, profile) used framework-wide. |
| `RoslynCompiler` | Ad-hoc in-memory C# compilation via Roslyn (in `bam.base.compilation`). |
| `Config` | Framework configuration access. |

## Dependencies

**Package References:** `Microsoft.Extensions.Configuration.Abstractions`, `Newtonsoft.Json`, `System.Configuration.ConfigurationManager`, `YamlDotNet`.

**Target Framework:** net10.0, packaged as the `BamToolkit.Base` NuGet package (Three Headz); runtime compilation is a separate project whose package ID is `BamToolkit.Base.Compilation`, though it isn't published yet. The NuGet IDs use the `BamToolkit.` prefix; the namespace is still `Bam`.

`bam.base` has no project references — it is the root of the framework's dependency graph.

## Running Tests

```bash
dotnet run --project bam.base.tests/bam.base.tests.csproj -- --ut
dotnet run --project bam.base.transformers.tests/bam.base.transformers.tests.csproj -- --ut
```
