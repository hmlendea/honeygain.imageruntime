using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Runtime;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Service
{
    /// <summary>
    /// Starts the image once, leaves it running, and restarts it after a configurable delay when it terminates.
    /// </summary>
    public sealed class BackgroundImageRunner : IBackgroundImageRunner
    {
        private readonly IImageRunner runner;
        private readonly IAccountSource accountSource;
        private readonly IImageRuntimeLog log;
        private readonly TimeSpan retryInterval;

        /// <summary>
        /// Initialises a new instance of the <see cref="BackgroundImageRunner"/> class.
        /// </summary>
        /// <param name="runner">The runner that starts one image run.</param>
        /// <param name="accountSource">The source that assigns an account to the device before every run.</param>
        /// <param name="log">The log that receives every step.</param>
        /// <param name="retryInterval">The interval between retries after a failure.</param>
        public BackgroundImageRunner(
            IImageRunner runner,
            IAccountSource accountSource,
            IImageRuntimeLog log,
            TimeSpan retryInterval)
        {
            ArgumentNullException.ThrowIfNull(runner);
            ArgumentNullException.ThrowIfNull(accountSource);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(retryInterval.TotalMinutes);

            this.runner = runner;
            this.accountSource = accountSource;
            this.log = log;
            this.retryInterval = retryInterval;
        }

        /// <summary>
        /// Runs the image repeatedly until cancellation.
        /// </summary>
        /// <param name="settings">The settings of the image runtime.</param>
        /// <param name="cancellationToken">The token that cancels the loop.</param>
        public async Task RunContinuouslyAsync(
            ImageRuntimeSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            while (!cancellationToken.IsCancellationRequested)
            {
                ImageRunReport? report;

                try
                {
                    // The account is assigned before every attempt so that a retry always runs with a
                    // freshly assigned account rather than the values of the first attempt.
                    AccountCredentials account = await accountSource
                        .GetAccountAsync(settings, cancellationToken)
                        .ConfigureAwait(false);

                    settings.EmailAddress = account.EmailAddress;
                    settings.Password = account.Password;

                    report = await runner
                        .RunAsync(settings, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Cancellation ends the background loop.
                    break;
                }
                catch (Exception exception)
                {
                    // A failed attempt never ends the loop or changes the owner's intent; the run is
                    // retried until it succeeds or the owner stops the runtime.
                    report = null;

                    string failure = string.Create(
                        CultureInfo.InvariantCulture,
                        $"The account could not be retrieved. Retrying in {retryInterval.TotalMinutes} minutes.");

                    log.WriteError(
                        ImageRuntimeOperation.AccountRetrieval,
                        OperationStatus.Failure,
                        failure,
                        exception);

                    log.ReportProgress(
                        ImageRuntimeOperation.ImageRuntime,
                        OperationStatus.Failure,
                        failure,
                        new LogInfo(ImageRuntimeLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));
                }

                if (report is null)
                {
                    await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);

                    continue;
                }

                // A running image reports a complete, determinate step so that the interface stops
                // indicating an indeterminate start-up; a failed one stays indeterminate until the retry.
                if (report.Execution is null)
                {
                    log.ReportProgress(
                        ImageRuntimeOperation.ImageRuntime,
                        OperationStatus.Failure,
                        report.Message,
                        new LogInfo(ImageRuntimeLogInfoKey.Digest, report.ImageDigest));

                    log.ReportProgress(
                        ImageRuntimeOperation.ImageRuntime,
                        OperationStatus.Failure,
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"{report.Message} Retrying in {retryInterval.TotalMinutes} minutes."),
                        new LogInfo(ImageRuntimeLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                    await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);

                    continue;
                }

                log.ReportProgress(
                    ImageRuntimeOperation.ImageRuntime,
                    OperationStatus.Success,
                    report.Message,
                    1d,
                    new LogInfo(ImageRuntimeLogInfoKey.Digest, report.ImageDigest));

                IRuntimeExecution execution = report.Execution;

                bool exited = await WaitForExitOrCancelAsync(
                        execution,
                        cancellationToken)
                    .ConfigureAwait(false);

                execution.Dispose();

                if (!exited)
                {
                    break;
                }

                log.ReportProgress(
                    ImageRuntimeOperation.ImageRuntime,
                    OperationStatus.Success,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The image exited with code {execution.ExitCode}. Restarting in {retryInterval.TotalMinutes} minutes."),
                    new LogInfo(ImageRuntimeLogInfoKey.ExitCode, execution.ExitCode),
                    new LogInfo(ImageRuntimeLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<bool> WaitForExitOrCancelAsync(
            IRuntimeExecution execution,
            CancellationToken cancellationToken)
        {
            TaskCompletionSource<bool> completionSource = new();

            void handler(object? sender, int exitCode) => completionSource.TrySetResult(true);

            execution.Terminated += handler;

            try
            {
                await Task.WhenAny(
                        completionSource.Task,
                        Task.Delay(Timeout.Infinite, cancellationToken))
                    .ConfigureAwait(false);

                return !cancellationToken.IsCancellationRequested && completionSource.Task.IsCompleted;
            }
            finally
            {
                execution.Terminated -= handler;
            }
        }

        private static async Task DelayOrCancel(TimeSpan delay, CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                // Cancellation ends the background loop.
                return;
            }
        }
    }
}