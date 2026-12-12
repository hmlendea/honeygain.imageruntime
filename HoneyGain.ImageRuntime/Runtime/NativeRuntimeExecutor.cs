using System;
using System.IO;

using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Processes;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Starts the extracted image as a native Linux process.
    /// </summary>
    public sealed class NativeRuntimeExecutor : IRuntimeExecutor
    {
        private readonly IProcessLauncher processLauncher;
        private readonly IImageRuntimeLog log;
        private readonly INameServerSource nameServerSource;

        /// <inheritdoc/>
        public string Description => "the native Linux process environment";

        /// <summary>
        /// Initialises a new instance of the <see cref="NativeRuntimeExecutor"/> class.
        /// </summary>
        /// <param name="processLauncher">The launcher that starts the image.</param>
        /// <param name="log">The log that receives the output of the image.</param>
        /// <param name="nameServerSource">The source of the name servers that the image resolves DNS with.</param>
        public NativeRuntimeExecutor(
            IProcessLauncher processLauncher,
            IImageRuntimeLog log,
            INameServerSource nameServerSource)
        {
            ArgumentNullException.ThrowIfNull(processLauncher);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentNullException.ThrowIfNull(nameServerSource);

            this.processLauncher = processLauncher;
            this.log = log;
            this.nameServerSource = nameServerSource;
        }

        /// <inheritdoc/>
        public IRuntimeExecution Start(RuntimeLaunchPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);

            RuntimePlanBuilder.WriteResolverConfig(plan.RuntimeRoot, nameServerSource.GetAddresses());

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            log.WriteInfo(
                ImageRuntimeOperation.ImageExecution,
                OperationStatus.Started,
                "Starting the image as a native Linux process.");

            IRuntimeExecution execution = new LaunchedProcessExecution(processLauncher.Start(request));

            execution.OutputLineProduced += OnOutputLineProduced;

            return execution;
        }

        private void OnOutputLineProduced(object? sender, ProcessOutputLine line)
            => log.WriteRuntimeOutput(ImageRuntimeOperation.ImageExecution, OperationStatus.InProgress, line.Text);
    }
}