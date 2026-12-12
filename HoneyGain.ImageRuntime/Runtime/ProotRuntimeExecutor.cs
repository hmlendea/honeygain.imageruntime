using System;
using System.Collections.Generic;
using System.IO;

using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Processes;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Starts the extracted image through proot, a user-space chroot that needs no superuser access.
    /// </summary>
    public sealed class ProotRuntimeExecutor : IRuntimeExecutor
    {
        private readonly IProcessLauncher processLauncher;
        private readonly IImageRuntimeLog log;
        private readonly string prootPath;
        private readonly string prootLoaderPath;
        private readonly string prootTemporaryDirectory;
        private readonly IEnumerable<string> nameServers;

        /// <inheritdoc/>
        public string Description => "proot, a user-space chroot that needs no superuser access";

        /// <summary>
        /// Initialises a new instance of the <see cref="ProotRuntimeExecutor"/> class.
        /// </summary>
        /// <param name="processLauncher">The launcher that starts proot.</param>
        /// <param name="log">The log that receives the output of the image.</param>
        /// <param name="prootPath">The path of the proot executable.</param>
        /// <param name="prootLoaderPath">The path of the proot loader.</param>
        /// <param name="prootTemporaryDirectory">The writable proot temporary directory.</param>
        /// <param name="nameServers">The name servers that the guest file system uses.</param>
        public ProotRuntimeExecutor(
            IProcessLauncher processLauncher,
            IImageRuntimeLog log,
            string prootPath,
            string prootLoaderPath,
            string prootTemporaryDirectory,
            IEnumerable<string> nameServers)
        {
            ArgumentNullException.ThrowIfNull(processLauncher);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootLoaderPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootTemporaryDirectory);
            ArgumentNullException.ThrowIfNull(nameServers);

            this.processLauncher = processLauncher;
            this.log = log;
            this.prootPath = prootPath;
            this.prootLoaderPath = prootLoaderPath;
            this.prootTemporaryDirectory = prootTemporaryDirectory;
            this.nameServers = nameServers;
        }

        /// <inheritdoc/>
        public IRuntimeExecution Start(RuntimeLaunchPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);

            RuntimePlanBuilder.WriteResolverConfig(plan.RuntimeRoot, nameServers);
            Directory.CreateDirectory(prootTemporaryDirectory);

            string? prootDirectory = Path.GetDirectoryName(prootPath);

            ProcessLaunchRequest request = new()
            {
                ExecutablePath = prootPath,
                WorkingDirectory = string.Empty
            };

            if (prootDirectory is not null)
            {
                request.WorkingDirectory = prootDirectory;
            }

            foreach (KeyValuePair<string, string> variable in plan.EnvironmentVariables)
            {
                request.EnvironmentVariables[variable.Key] = variable.Value;
            }

            request.EnvironmentVariables["PROOT_LOADER"] = prootLoaderPath;
            request.EnvironmentVariables["PROOT_TMP_DIR"] = prootTemporaryDirectory;

            if (Path.GetDirectoryName(prootPath) is string libraryDirectory)
            {
                request.EnvironmentVariables[RuntimeEnvironmentVariables.LibraryPath] = libraryDirectory;
            }

            foreach (string argument in RuntimePlanBuilder.BuildProotArguments(plan))
            {
                request.Arguments.Add(argument);
            }

            log.WriteInfo(
                ImageRuntimeOperation.ImageExecution,
                OperationStatus.Started,
                "Starting the image through proot, the user-space chroot.");

            IRuntimeExecution execution = new LaunchedProcessExecution(processLauncher.Start(request));
            execution.OutputLineProduced += OnOutputLineProduced;

            return execution;
        }

        private void OnOutputLineProduced(object? sender, ProcessOutputLine line)
            => log.WriteRuntimeOutput(ImageRuntimeOperation.ImageExecution, OperationStatus.InProgress, line.Text);
    }
}
