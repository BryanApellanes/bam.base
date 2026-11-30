using System.Reflection;
using Bam.DependencyInjection;
using Bam.Logging;
using Bam.Test;
using Newtonsoft.Json;

namespace Bam.Tests;

/// <summary>
/// Covers the structured <see cref="LogEvent.ProcessId"/>, <see cref="LogEvent.ThreadId"/> and
/// <see cref="LogEvent.ApplicationVersion"/> fields (bam.base#34): set by the logger, defaulted when absent, and
/// additive to the serialized shape.
/// </summary>
[UnitTestMenu("LogEvent structured fields should")]
public class LogEventStructuredFieldsShould : UnitTestMenuContainer
{
    public LogEventStructuredFieldsShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    [UnitTest]
    public void CarryTheProcessThreadAndVersionThatRaisedTheEvent()
    {
        When.A<LoggerCostShould.RecordingLogger>("logs from a thread of its own",
            () => new LoggerCostShould.RecordingLogger(),
            logger =>
            {
                int loggingThreadId = 0;
                Thread thread = new Thread(() =>
                {
                    loggingThreadId = Environment.CurrentManagedThreadId;
                    logger.AddEntry("structured fields", LogEventType.Information);
                });
                thread.Start();
                thread.Join();
                LogEvent? logged = logger.WaitFor(entry => entry.MessageSignature == "structured fields");
                logger.StopLoggingThread();
                // Read independently of ProcessInfo, so a wrong source in the code under test can't match itself.
                string? expectedVersion = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                return new FieldsOutcome(logged?.ProcessId ?? -1, logged?.ThreadId ?? -1, loggingThreadId,
                    logged?.ApplicationVersion, expectedVersion, logged?.Message ?? string.Empty);
            })
            .TheTest
            .ShouldPass<FieldsOutcome>((because, outcome) =>
            {
                because.ItsTrue("the process id is this process's", outcome.ProcessId == Environment.ProcessId);
                because.ItsTrue("the thread id is the logging thread's, not the commit thread's", outcome.ThreadId == outcome.LoggingThreadId && outcome.ThreadId != 0);
                because.ItsTrue("the runner's entry assembly has an informational version, so the check below isn't null == null", !string.IsNullOrWhiteSpace(outcome.ExpectedVersion));
                because.ItsTrue("the version is the entry assembly's informational version", outcome.Version == outcome.ExpectedVersion);
                because.ItsTrue("the message still carries the PID text", outcome.Message.Contains($"PID={Environment.ProcessId}", StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void DefaultTheFieldsAndKeepTheOldShapeReadable()
    {
        When.A<LogEventStructuredFieldsShould>("reads JSON written before the fields existed, then round-trips a new event",
            () => this,
            _ =>
            {
                string oldJson = "{\"Source\":\"app\",\"Message\":\"hello\",\"Computer\":\"box\",\"Severity\":2,\"Category\":\"Application\",\"EventID\":7,\"User\":\"me\",\"Time\":\"2026-11-30T00:00:00Z\",\"MessageSignature\":\"hello\",\"MessageVariableValues\":[],\"StackTrace\":\"\"}";
                LogEvent old = JsonConvert.DeserializeObject<LogEvent>(oldJson)!;
                LogEntry oldEntry = JsonConvert.DeserializeObject<LogEntry>(oldJson.Replace("\"Severity\":2", "\"Severity\":0", StringComparison.Ordinal))!;

                LogEvent fresh = new LogEvent
                {
                    Source = "app", Message = "hello", MessageSignature = "hello", ProcessId = 42, ThreadId = 9, ApplicationVersion = "1.2.3.4"
                };
                LogEvent back = JsonConvert.DeserializeObject<LogEvent>(JsonConvert.SerializeObject(fresh))!;
                return new ShapeOutcome(old.ProcessId, old.ThreadId, old.ApplicationVersion, old.Message, old.EventID,
                    oldEntry.ProcessId, oldEntry.ThreadId, oldEntry.ApplicationVersion,
                    back.ProcessId, back.ThreadId, back.ApplicationVersion, back.Message);
            })
            .TheTest
            .ShouldPass<ShapeOutcome>((because, outcome) =>
            {
                because.ItsTrue("an old event reads with ProcessId 0", outcome.OldProcessId == 0);
                because.ItsTrue("an old event reads with ThreadId 0", outcome.OldThreadId == 0);
                because.ItsTrue("an old event reads with no version", outcome.OldVersion is null);
                because.ItsTrue("an old event's existing fields are unchanged", outcome.OldMessage == "hello" && outcome.OldEventId == 7);
                because.ItsTrue("an old entry reads with the same defaults", outcome.EntryProcessId == 0 && outcome.EntryThreadId == 0 && outcome.EntryVersion is null);
                because.ItsTrue("a new event round-trips its fields", outcome.BackProcessId == 42 && outcome.BackThreadId == 9 && outcome.BackVersion == "1.2.3.4" && outcome.BackMessage == "hello");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void PreferTheInformationalVersionOverTheAssemblyVersion()
    {
        When.A<LogEventStructuredFieldsShould>("reads the version of assemblies with and without an informational version",
            () => this,
            _ =>
            {
                Assembly stamped = DynamicAssembly("Stamped", new Version(1, 0, 0, 0), "2.3.4+abc123");
                Assembly bare = DynamicAssembly("Bare", new Version(5, 6, 7, 8), null);
                Assembly blank = DynamicAssembly("Blank", new Version(9, 0, 0, 0), " ");
                return new VersionOutcome(ProcessInfo.GetApplicationVersion(stamped), ProcessInfo.GetApplicationVersion(bare),
                    ProcessInfo.GetApplicationVersion(blank), ProcessInfo.GetApplicationVersion(null));
            })
            .TheTest
            .ShouldPass<VersionOutcome>((because, outcome) =>
            {
                because.ItsTrue("an informational version wins over a 1.0.0.0 assembly version", outcome.Stamped == "2.3.4+abc123");
                because.ItsTrue("without one, the assembly version is used", outcome.Bare == "5.6.7.8");
                because.ItsTrue("a blank one falls back to the assembly version", outcome.Blank == "9.0.0.0");
                because.ItsTrue("no assembly gives no version", outcome.None is null);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static Assembly DynamicAssembly(string name, Version version, string? informationalVersion)
    {
        System.Reflection.Emit.AssemblyBuilder builder = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName(name) { Version = version }, System.Reflection.Emit.AssemblyBuilderAccess.Run);
        if (informationalVersion is not null)
        {
            ConstructorInfo constructor = typeof(AssemblyInformationalVersionAttribute).GetConstructor(new[] { typeof(string) })!;
            builder.SetCustomAttribute(new System.Reflection.Emit.CustomAttributeBuilder(constructor, new object[] { informationalVersion }));
        }
        return builder;
    }

    private sealed record VersionOutcome(string? Stamped, string? Bare, string? Blank, string? None);

    private sealed record FieldsOutcome(int ProcessId, int ThreadId, int LoggingThreadId, string? Version, string? ExpectedVersion, string Message);

    private sealed record ShapeOutcome(int OldProcessId, int OldThreadId, string? OldVersion, string OldMessage, int OldEventId,
        int EntryProcessId, int EntryThreadId, string? EntryVersion,
        int BackProcessId, int BackThreadId, string? BackVersion, string BackMessage);
}
