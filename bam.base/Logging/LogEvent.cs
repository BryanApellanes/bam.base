/*
	Copyright © Bryan Apellanes 2015  
*/

namespace Bam.Logging
{
    [Serializable]
    public class LogEvent
    {
        string source= null!;
        string category= null!;
        int eventid;
        string user= null!;
        DateTime timeOccurred;
        string message= null!;
        string computer= null!;
        LogEventType type;

        public string Source
        {
            get => this.source;
            set => this.source = value;
        }

        public string Message
        {
            get => this.message;
            set => this.message = value;
        }

        public string Computer
        {
            get => this.computer;
            set => this.computer = value;
        }

        public LogEventType Severity
        {
            get => type;
            set => type = value;
        }
        
        public string Category
        {
            get => this.category;
            set => this.category = value;
        }

        public int EventID
        {
            get => this.eventid;
            set => this.eventid = value;
        }

        public string User
        {
            get => this.user;
            set => this.user = value;
        }

        public DateTime Time
        {
            get => this.timeOccurred;
            set => this.timeOccurred = value;
        }

        public string MessageSignature { get; set; } = null!;

        public string?[] MessageVariableValues { get; set; } = null!;

        public string StackTrace { get; set; } = null!;

        /// <summary>
        /// Gets or sets the id of the process that raised the event; 0 when not known (bam.base#34).
        /// <see cref="Message"/> still carries it as text, so existing readers are unaffected.
        /// </summary>
        public int ProcessId { get; set; }

        /// <summary>
        /// Gets or sets the managed thread id of the thread that raised the event; 0 when not known (bam.base#34).
        /// </summary>
        public int ThreadId { get; set; }

        /// <summary>
        /// Gets or sets the version of the application that raised the event (<see cref="ProcessInfo.ApplicationVersion"/>:
        /// the entry assembly's informational version, else its assembly version); null when not known (bam.base#34).
        /// </summary>
        public string? ApplicationVersion { get; set; }
    }
}
