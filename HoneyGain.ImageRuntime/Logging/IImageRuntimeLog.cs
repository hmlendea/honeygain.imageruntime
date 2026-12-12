using System;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Logging
{
    /// <summary>
    /// Records the progress, the output, and the failures of the image runtime.
    /// </summary>
    public interface IImageRuntimeLog
    {
        /// <summary>
        /// Occurs after the progress of the image runtime changes.
        /// </summary>
        public event EventHandler<ImageRuntimeProgress>? ProgressChanged;

        /// <summary>
        /// Records an informational line.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="status">The status of the operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        public void WriteInfo(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details);

        /// <summary>
        /// Records a warning line.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="status">The status of the operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        public void WriteWarning(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details);

        /// <summary>
        /// Records an error line.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="status">The status of the operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        public void WriteError(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details);

        /// <summary>
        /// Records an error line that carries an exception.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="status">The status of the operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="exception">The exception that terminated the step.</param>
        public void WriteError(ImageRuntimeOperation operation, OperationStatus status, string message, Exception exception);

        /// <summary>
        /// Records an error line that carries an exception and structured details.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="status">The status of the operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="exception">The exception that terminated the step.</param>
        /// <param name="details">The structured details of the line.</param>
        public void WriteError(
            ImageRuntimeOperation operation,
            OperationStatus status,
            string message,
            Exception exception,
            params LogInfo[] details);

        /// <summary>
        /// Records the output of the running image.
        /// </summary>
        /// <param name="operation">The operation that produced the output.</param>
        /// <param name="status">The status of the operation that produced the output.</param>
        /// <param name="message">The text of the line.</param>
        public void WriteRuntimeOutput(ImageRuntimeOperation operation, OperationStatus status, string message);

        /// <summary>
        /// Reports the current progress of the image runtime.
        /// </summary>
        /// <param name="operation">The operation that is in progress.</param>
        /// <param name="status">The status of the operation that is in progress.</param>
        /// <param name="message">A human-readable description of the current step.</param>
        public void ReportProgress(ImageRuntimeOperation operation, OperationStatus status, string message);

        /// <summary>
        /// Reports progress without a determinate completion fraction and with structured details.
        /// </summary>
        /// <param name="operation">The operation that is in progress.</param>
        /// <param name="status">The status of the operation that is in progress.</param>
        /// <param name="message">A human-readable description of the current step.</param>
        /// <param name="details">The structured details of the step.</param>
        public void ReportProgress(ImageRuntimeOperation operation, OperationStatus status, string message, params LogInfo[] details);

        /// <summary>
        /// Reports progress with a determinate completion fraction.
        /// </summary>
        /// <param name="operation">The operation that is in progress.</param>
        /// <param name="status">The status of the operation that is in progress.</param>
        /// <param name="message">A human-readable description of the current step.</param>
        /// <param name="fraction">The completion fraction.</param>
        /// <param name="details">The structured details of the step.</param>
        public void ReportProgress(
            ImageRuntimeOperation operation,
            OperationStatus status,
            string message,
            double fraction,
            params LogInfo[] details);
    }
}