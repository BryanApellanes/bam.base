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
                string? expectedVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString();
                return new FieldsOutcome(logged?.ProcessId ?? -1, logged?.ThreadId ?? -1, loggingThreadId,
                    logged?.ApplicationVersion, expectedVersion, logged?.Message ?? string.Empty);
            })
            .TheTest
            .ShouldPass<FieldsOutcome>((because, outcome) =>
            {
                because.ItsTrue("the process id is this process's", outcome.ProcessId == Environment.ProcessId);
                because.ItsTrue("the thread id is the logging thread's, not the commit thread's", outcome.ThreadId == outcome.LoggingThreadId && outcome.ThreadId != 0);
                because.ItsTrue("the version is the entry assembly's", outcome.Version == outcome.ExpectedVersion);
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

    private sealed record FieldsOutcome(int ProcessId, int ThreadId, int LoggingThreadId, string? Version, string? ExpectedVersion, string Message);

    private sealed record ShapeOutcome(int OldProcessId, int OldThreadId, string? OldVersion, string OldMessage, int OldEventId,
        int EntryProcessId, int EntryThreadId, string? EntryVersion,
        int BackProcessId, int BackThreadId, string? BackVersion, string BackMessage);
}
