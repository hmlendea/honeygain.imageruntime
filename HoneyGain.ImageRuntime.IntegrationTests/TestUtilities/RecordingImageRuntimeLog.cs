using System;
using System.Collections.Generic;

using HoneyGain.ImageRuntime.Logging;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records every line and every progress report without writing to disk.
    /// </summary>
    public sealed class RecordingImageRuntimeLog : IImageRuntimeLog
    {
        private readonly List<RecordedLogEntry> entries = [];
        private readonly List<ImageRuntimeProgress> progressReports = [];

        /// <inheritdoc/>
        public event EventHandler<ImageRuntimeProgress>? ProgressChanged;

        /// <summary>
        /// Gets every recorded line, in order.
        /// </summary>
        public IReadOnlyList<RecordedLogEntry> Entries => entries;

        /// <summary>
        /// Gets every recorded progress report, in order.
        /// </summary>
        public IReadOnlyList<ImageRuntimeProgress> ProgressReports => progressReports;

        /// <inheritdoc/>
        public void WriteInfo(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, status, message, details, null));

        /// <inheritdoc/>
        public void WriteWarning(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, status, message, details, null));

        /// <inheritdoc/>
        public void WriteError(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, status, message, details, null));

        /// <inheritdoc/>
        public void WriteError(ImageRuntimeOperation operation, OperationStatus status, string message, Exception exception)
            => entries.Add(new RecordedLogEntry(operation, status, message, [], exception));

        /// <inheritdoc/>
        public void WriteError(
            ImageRuntimeOperation operation,
            OperationStatus status,
            string message,
            Exception exception,
            params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, status, message, details, exception));

        /// <inheritdoc/>
        public void WriteRuntimeOutput(ImageRuntimeOperation operation, OperationStatus status, string message)
            => entries.Add(new RecordedLogEntry(operation, status, message, [], null));

        /// <inheritdoc/>
        public void ReportProgress(ImageRuntimeOperation operation, OperationStatus status, string message)
            => ReportProgress(operation, status, message, [], null);

        /// <inheritdoc/>
        public void ReportProgress(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details)
            => ReportProgress(operation, status, message, details, null);

        /// <inheritdoc/>
        public void ReportProgress(
            ImageRuntimeOperation operation,
            OperationStatus status,
            string message,
            double fraction,
            params LogInfo[] details)
            => ReportProgress(operation, status, message, details, fraction);

        private void ReportProgress(
            ImageRuntimeOperation operation,
            OperationStatus status,
            string message,
            LogInfo[] details,
            double? fraction)
        {
            entries.Add(new RecordedLogEntry(operation, status, message, details, null));

            ImageRuntimeProgress progress = new(message, fraction);
            progressReports.Add(progress);

            ProgressChanged?.Invoke(this, progress);
        }
    }
}