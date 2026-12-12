namespace HoneyGain.ImageRuntime.Processes
{
    /// <summary>
    /// Creates the processes that the image runtime runs.
    /// </summary>
    public interface IProcessLauncher
    {
        /// <summary>
        /// Starts a process.
        /// </summary>
        /// <param name="request">The process to start.</param>
        /// <returns>The running process.</returns>
        public ILaunchedProcess Start(ProcessLaunchRequest request);
    }
}