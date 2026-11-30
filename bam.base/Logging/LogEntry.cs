/*
	Copyright © Bryan Apellanes 2015  
*/

namespace Bam.Logging
{
    [Serializable]
    public class LogEntry
    {
		public string Source
		{
			get;
			set;
		} = null!;

		public string Message
		{
			get;
			set;
		} = null!;

		public string Computer
		{
			get;
			set;
		} = null!;

		public Severity Severity
		{
			get;
			set;
		}

		public string Category
		{
			get;
			set;
		} = null!;

		public int EventID
		{
			get;
			set;
		}

		public string User
		{
			get;
			set;
		} = null!;

		public DateTime Time
		{
			get;
			set;
		}

        public string MessageSignature { get; set; } = null!;

        public string[] MessageVariableValues { get; set; } = null!;

        public string StackTrace { get; set; } = null!;

        /// <summary>
        /// Gets or sets the id of the process that wrote the entry; 0 when not known (bam.base#34).
        /// </summary>
        public int ProcessId { get; set; }

        /// <summary>
        /// Gets or sets the managed thread id of the thread that wrote the entry; 0 when not known (bam.base#34).
        /// </summary>
        public int ThreadId { get; set; }

        /// <summary>
        /// Gets or sets the version of the application that wrote the entry; null when not known (bam.base#34).
        /// </summary>
        public string? ApplicationVersion { get; set; }
    }
}
