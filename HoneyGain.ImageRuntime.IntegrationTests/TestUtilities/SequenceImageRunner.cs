using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Service;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Returns a scripted sequence of run reports and counts the calls it received.
    /// </summary>
    /// <remarks>
    /// Initialises a new instance of the <see cref="SequenceImageRunner"/> class.
    /// </remarks>
    /// <param name="reports">The reports to return, in order; the last repeats once exhausted.</param>
    public sealed class SequenceImageRunner(params ImageRunReport[] reports) : IImageRunner
    {
        private readonly Queue<ImageRunReport> reports = new(reports);

        /// <summary>
        /// Gets the number of runs that were requested.
        /// </summary>
        public int CallCount { get; private set; }

        /// <summary>
        /// Gets the last report that was returned.
        /// </summary>
        public ImageRunReport LastReport { get; } = reports[reports.Length - 1];

        /// <summary>
        /// Gets the settings that accompanied the last run.
        /// </summary>
        public ImageRuntimeSettings LastSettings { get; private set; } = new();

        /// <inheritdoc/>
        public Task<ImageRunReport> RunAsync(ImageRuntimeSettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            CallCount++;
            LastSettings = settings;

            ImageRunReport report = LastReport;

            if (reports.Count > 1)
            {
                report = reports.Dequeue();
            }

            return Task.FromResult(report);
        }
    }
}