using System.Diagnostics;
using System.Reflection;
using Bam.CommandLine;

namespace Bam
{
    /// <summary>
    /// Provides information about the current process.
    /// </summary>
    public class ProcessInfo
    {
        private readonly Process _currentProcess;
        public ProcessInfo()
        {
            _currentProcess = Process.GetCurrentProcess();
            MachineName = Environment.MachineName;
            ProcessId = _currentProcess.Id;
            StartTime = _currentProcess.StartTime;
            if (_currentProcess.MainModule != null)
            {
                FilePath = new FileInfo(_currentProcess.MainModule.FileName).FullName;
            }
            EntryAssembly = Assembly.GetEntryAssembly()?.GetFilePath();
            CommandLineArgs = Environment.GetCommandLineArgs();
            CommandLine = Environment.CommandLine;
        }

        private static ProcessInfo? _current;
        static readonly object _currentLock = new object();
        public static ProcessInfo? Current
        {
            get { return _currentLock.DoubleCheckLock(ref _current, () => new ProcessInfo()); }
        }

        private static readonly Lazy<string?> _applicationVersion = new Lazy<string?>(() => GetApplicationVersion(Assembly.GetEntryAssembly()));

        /// <summary>
        /// Gets the running application's version: the entry assembly's informational version (which carries a
        /// <c>&lt;Version&gt;</c> suffix and source commit), else its assembly version; null when there is no entry
        /// assembly. Read once per process. Log events (bam.base#34) and log batches use this one value.
        /// </summary>
        public static string? ApplicationVersion => _applicationVersion.Value;

        /// <summary>
        /// Gets an assembly's version for display: its <see cref="AssemblyInformationalVersionAttribute"/> when set,
        /// else <see cref="AssemblyName.Version"/>. Hosts that never set <c>&lt;Version&gt;</c> all share an assembly
        /// version of 1.0.0.0, but the SDK still stamps the informational version with the source commit, so that
        /// is the value that tells builds apart.
        /// </summary>
        /// <param name="assembly">The assembly, or null.</param>
        /// <returns>The version, or null when <paramref name="assembly"/> is null or carries neither.</returns>
        public static string? GetApplicationVersion(Assembly? assembly)
        {
            if (assembly is null)
            {
                return null;
            }
            string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informational))
            {
                return informational;
            }
            return assembly.GetName().Version?.ToString();
        }

        public string MachineName { get; set; }
        public int ProcessId { get; set; }
        public DateTime StartTime { get; set; }
        public string? FilePath { get; set; }
        public string? EntryAssembly { get; set; }
        public string CommandLine { get; set; }

        public string[] CommandLineArgs { get; set; }

        public ProcessStartInfo ToStartInfo()
        {
            return ToStartInfo(CommandLineArgs);
        }

        public ProcessStartInfo ToStartInfo(params string[] commandLineArgs)
        {
            commandLineArgs = commandLineArgs ?? CommandLineArgs;
            ProcessStartInfo startInfo = _currentProcess.GetStartInfo(commandLineArgs);
            startInfo.FileName = FilePath;
            startInfo.Arguments = string.Join(" ", commandLineArgs);
            return startInfo;
        }

        public ProcessOutput ReStart()
        {
            ProcessInfo copy = this.CopyAs<ProcessInfo>();
            return copy.Run();
        }

        public ProcessOutput ReStart(params string[] newCommandLineArgs)
        {
            ProcessInfo copy = this.CopyAs<ProcessInfo>();
            copy.CommandLineArgs = newCommandLineArgs;
            return copy.Run();
        }

        public ProcessOutput Run()
        {
            return ToStartInfo().Run();
        }

        public ProcessOutput Run(params string[] commandLineArgs)
        {
            return ToStartInfo(commandLineArgs).Run();
        }
    }
}
