using System.Collections.Generic;

namespace HoneyGain.ImageRuntime.Processes
{
    /// <summary>
    /// Describes a process that the image runtime starts.
    /// </summary>
    public sealed class ProcessLaunchRequest
    {
        /// <summary>
        /// Gets or sets the executable to start.
        /// </summary>
        public string ExecutablePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the working directory of the process.
        /// </summary>
        public string WorkingDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Gets the arguments that the process receives, in order.
        /// </summary>
        public List<string> Arguments { get; } = [];

        /// <summary>
        /// Gets the environment variables that the process receives.
        /// </summary>
        public Dictionary<string, string> EnvironmentVariables { get; } = [];
    }
}