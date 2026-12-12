using System;

using HoneyGain.ImageRuntime.Processes;

namespace HoneyGain.ImageRuntime.UnitTests.TestUtilities
{
    /// <summary>
    /// Simulates a process launcher that fails every start request with a fixed exception.
    /// </summary>
    internal sealed class FailingProcessLauncher : IProcessLauncher
    {
        private readonly Exception failure;

        /// <summary>
        /// Initialises a new instance of the <see cref="FailingProcessLauncher"/> class.
        /// </summary>
        /// <param name="failure">The exception that every start request propagates.</param>
        internal FailingProcessLauncher(Exception failure)
        {
            this.failure = failure;
        }

        /// <inheritdoc/>
        public ILaunchedProcess Start(ProcessLaunchRequest request) => throw failure;
    }
}
