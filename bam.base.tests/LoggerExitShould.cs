using System.Diagnostics;
using Bam.DependencyInjection;
using Bam.Logging;
using Bam.Test;

namespace Bam.Tests;

/// <summary>
/// Covers bam.base#67: a logger flushes its queue when the process exits (on <see cref="AppDomain.ProcessExit"/>, since
/// <see cref="AppDomain.DomainUnload"/> never fires on .NET Core), within a bound, and the exit hook holds only loggers
/// whose commit thread is running.
/// </summary>
[UnitTestMenu("Logger exit should", Selector = "lgex")]
public class LoggerExitShould : UnitTestMenuContainer
{
    /// <summary>The environment variable that makes this test assembly run <see cref="RunProbe"/> instead of its tests.</summary>
    public const string ProbeVariable = "BAM_LOGGER_EXIT_PROBE";

    /// <summary>How many events the probe logs before it exits.</summary>
    public const int ProbeEvents = 10;

    public LoggerExitShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    [UnitTest]
    public void CommitTheQueueWhenTheProcessExits()
    {
        When.A<LoggerExitShould>("runs a child process that logs ten events to a slow file sink and exits without stopping its logger",
            () => this,
            _ =>
            {
                string file = Path.Combine(Path.GetTempPath(), "bam-logger-exit-" + Guid.NewGuid().ToString("N") + ".log");
                try
                {
                    ProcessStartInfo start = new ProcessStartInfo("dotnet", $"\"{typeof(LoggerExitShould).Assembly.Location}\"")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    };
                    start.Environment[ProbeVariable] = file;
                    using Process child = Process.Start(start)!;
                    // Read both streams asynchronously so the 60-second bound below actually bounds the wait.
                    Task<string> output = child.StandardOutput.ReadToEndAsync();
                    Task<string> errors = child.StandardError.ReadToEndAsync();
                    bool exited = child.WaitForExit(60000);
                    if (!exited)
                    {
                        child.Kill(entireProcessTree: true);
                        child.WaitForExit(5000);
                    }
                    Task.WaitAll(new Task[] { output, errors }, 5000);
                    string stderr = errors.IsCompletedSuccessfully ? errors.Result.Trim() : string.Empty;
                    int lines = File.Exists(file) ? File.ReadAllLines(file).Length : 0;
                    return new ChildOutcome(exited, exited ? child.ExitCode : -1, lines, stderr);
                }
                finally
                {
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                    }
                }
            })
            .TheTest
            .ShouldPass<ChildOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the child exits by itself within 60 seconds, with code 0 ({outcome.ExitCode}; stderr: {outcome.Errors})", outcome.Exited && outcome.ExitCode == 0);
                because.ItsTrue($"all {ProbeEvents} events reached the file ({outcome.Lines})", outcome.Lines == ProbeEvents);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void DrainAndStopARunningLoggerOnExit()
    {
        After.Setup(reg => reg.Set(new LoggerDrainShould.SlowLogger(20)))
        .When<LoggerDrainShould.SlowLogger>("queues ten events behind a slow sink, then flushes as a process exit would", (logger, reg) =>
        {
            for (int index = 0; index < ProbeEvents; index++)
            {
                logger.AddEntry("exit {0}", LogEventType.Warning, index.ToString());
            }
            bool heldBefore = logger.FlushesAtExit;
            Logger.FlushAtExit(new Logger[] { logger });
            return new FlushOutcome(heldBefore, logger.CommittedCount, logger.FlushesAtExit);
        })
        .TheTest
        .ShouldPass<FlushOutcome>((because, outcome) =>
        {
            because.ItsTrue("a running logger is flushed at exit", outcome.HeldBefore);
            because.ItsTrue($"all ten events are committed ({outcome.Committed})", outcome.Committed == ProbeEvents);
            because.ItsFalse("the stopped logger is no longer held", outcome.HeldAfter);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void HoldOnlyLoggersThatAreRunning()
    {
        After.Setup(reg => reg.Set(new LoggerDrainShould.SlowLogger(0)))
        .When<LoggerDrainShould.SlowLogger>("stops, restarts and stops the logger", (logger, reg) =>
        {
            bool started = logger.FlushesAtExit;
            logger.StopLoggingThread();
            bool stopped = logger.FlushesAtExit;
            logger.StartLoggingThread();
            bool restarted = logger.FlushesAtExit;
            logger.StopLoggingThread();
            return new HeldOutcome(started, stopped, restarted, logger.FlushesAtExit);
        })
        .TheTest
        .ShouldPass<HeldOutcome>((because, outcome) =>
        {
            because.ItsTrue("a new logger is held", outcome.Started);
            because.ItsFalse("a stopped one is not", outcome.Stopped);
            because.ItsTrue("a restarted one is again", outcome.Restarted);
            because.ItsFalse("nor once it stops again", outcome.StoppedAgain);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void StopWaitingForASinkThatNeverFinishes()
    {
        After.Setup(reg => reg.Set(new LoggerDrainShould.SlowLogger(10000) { ProcessExitFlushTimeout = TimeSpan.FromMilliseconds(200) }))
        .When<LoggerDrainShould.SlowLogger>("queues events behind a sink that takes ten seconds each, then flushes as a process exit would", (logger, reg) =>
        {
            logger.AddEntry("stuck one", LogEventType.Warning);
            logger.AddEntry("stuck two", LogEventType.Warning);
            Stopwatch watch = Stopwatch.StartNew();
            Logger.FlushAtExit(new Logger[] { logger });
            return new BoundOutcome(watch.ElapsedMilliseconds);
        })
        .TheTest
        .ShouldPass<BoundOutcome>((because, outcome) =>
        {
            because.ItsTrue($"the flush returns well before the sink would finish ({outcome.Milliseconds} ms)", outcome.Milliseconds < 6000);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void KeepTheExitTimeoutBetweenZeroAndTheMaximum()
    {
        After.Setup(reg => reg.Set(new LoggerDrainShould.SlowLogger(0)))
        .When<LoggerDrainShould.SlowLogger>("sets the exit timeout to -1 ms, the maximum plus 1 ms, the maximum, and zero", (logger, reg) =>
        {
            try
            {
                return new TimeoutRangeOutcome(
                    SetTimeout(logger, TimeSpan.FromMilliseconds(-1)),
                    SetTimeout(logger, Logger.MaxProcessExitFlushTimeout + TimeSpan.FromMilliseconds(1)),
                    SetTimeout(logger, Logger.MaxProcessExitFlushTimeout),
                    SetTimeout(logger, TimeSpan.Zero));
            }
            finally
            {
                logger.StopLoggingThread();
            }
        })
        .TheTest
        .ShouldPass<TimeoutRangeOutcome>((because, outcome) =>
        {
            because.ItsTrue($"a negative timeout is refused ({outcome.Negative})", outcome.Negative == nameof(ArgumentOutOfRangeException));
            because.ItsTrue($"so is one over the maximum ({outcome.OverMax})", outcome.OverMax == nameof(ArgumentOutOfRangeException));
            because.ItsTrue($"the maximum is accepted ({outcome.AtMax})", outcome.AtMax == "set");
            because.ItsTrue($"so is zero ({outcome.Zero})", outcome.Zero == "set");
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    private static string SetTimeout(Logger logger, TimeSpan timeout)
    {
        try
        {
            logger.ProcessExitFlushTimeout = timeout;
            return logger.ProcessExitFlushTimeout == timeout ? "set" : "not kept";
        }
        catch (Exception ex)
        {
            return ex.GetType().Name;
        }
    }

    /// <summary>
    /// Run by the child process of <see cref="CommitTheQueueWhenTheProcessExits"/>: logs <see cref="ProbeEvents"/>
    /// events to a file sink that takes 100 ms per event, then returns without stopping or draining the logger.
    /// </summary>
    /// <param name="file">The file the sink appends to.</param>
    public static void RunProbe(string file)
    {
        FileSinkLogger logger = new FileSinkLogger(file);
        for (int index = 0; index < ProbeEvents; index++)
        {
            logger.AddEntry("probe {0}", LogEventType.Warning, index.ToString());
        }
    }

    /// <summary>A logger that appends each event's message to a file, slowly.</summary>
    public sealed class FileSinkLogger : Logger
    {
        private readonly string _file;

        /// <summary>Creates the logger.</summary>
        /// <param name="file">The file to append to.</param>
        public FileSinkLogger(string file)
        {
            _file = file;
            CommitCycleDelay = 0;
        }

        /// <inheritdoc />
        public override void CommitLogEvent(LogEvent logEvent)
        {
            Thread.Sleep(100);
            File.AppendAllText(_file, logEvent.Message + Environment.NewLine);
        }
    }

    private sealed record ChildOutcome(bool Exited, int ExitCode, int Lines, string Errors);

    private sealed record TimeoutRangeOutcome(string Negative, string OverMax, string AtMax, string Zero);

    private sealed record FlushOutcome(bool HeldBefore, int Committed, bool HeldAfter);

    private sealed record HeldOutcome(bool Started, bool Stopped, bool Restarted, bool StoppedAgain);

    private sealed record BoundOutcome(long Milliseconds);
}
