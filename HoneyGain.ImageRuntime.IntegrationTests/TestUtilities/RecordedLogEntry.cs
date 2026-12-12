using System.Collections.Generic;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records one line that the image runtime log accepted.
    /// </summary>
    /// <remarks>
    /// Initialises a new instance of the <see cref="RecordedLogEntry"/> class.
    /// </remarks>
    /// <param name="operation">The operation that produced the line.</param>
    /// <param name="status">The status of the operation that produced the line.</param>
    /// <param name="message">The text of the line.</param>
    /// <param name="details">The structured details of the line.</param>
    /// <param name="exception">The exception that accompanied the line, when present.</param>
    public sealed class RecordedLogEntry(
        Operation operation,
        OperationStatus status,
        string message,
        IReadOnlyList<LogInfo> details,
        System.Exception? exception)
    {

        /// <summary>
        /// Gets the operation that produced the line.
        /// </summary>
        public Operation Operation { get; } = operation;

        /// <summary>
        /// Gets the status of the operation that produced the line.
        /// </summary>
        public OperationStatus Status { get; } = status;

        /// <summary>
        /// Gets the text of the line.
        /// </summary>
        public string Message { get; } = message;

        /// <summary>
        /// Gets the structured details of the line.
        /// </summary>
        public IReadOnlyList<LogInfo> Details { get; } = details;

        /// <summary>
        /// Gets the exception that accompanied the line, when present.
        /// </summary>
        public System.Exception? Exception { get; } = exception;
    }
}