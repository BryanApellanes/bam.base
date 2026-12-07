using Bam.Console;

namespace Bam.Application
{
    [Serializable]
    class Program
    {
        static void Main(string[] args)
        {
            // The child process of LoggerExitShould (bam.base#67): log, then exit without stopping the logger.
            string? probeFile = Environment.GetEnvironmentVariable(Bam.Tests.LoggerExitShould.ProbeVariable);
            if (!string.IsNullOrEmpty(probeFile))
            {
                Bam.Tests.LoggerExitShould.RunProbe(probeFile);
                return;
            }
            BamConsoleContext.StaticMain(args);
        }
    }
}
