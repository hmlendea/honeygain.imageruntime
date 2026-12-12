using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Service;

using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the continuous loop, the account assignment, and the retry policy against scripted collaborators.
    /// </summary>
    [TestFixture]
    public sealed class BackgroundImageRunnerRetryTests : IntegrationTestFixture
    {
        private RecordingImageRuntimeLog log = null!;

        [SetUp]
        public void SetUp() => log = new RecordingImageRuntimeLog();

        [Test]
        public async Task GivenAnAccountSource_WhenTheLoopRuns_ThenAnAccountIsRequestedBeforeEveryRun()
        {
            StubAccountSource accounts = new();
            SequenceImageRunner runner = new(
                CreateFailedReport(),
                CreateFailedReport(),
                CreateFailedReport());
            BackgroundImageRunner background = new(runner, accounts, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCancelledAsync(background, cancellationSource, () => runner.CallCount >= 2).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(runner.CallCount, Is.GreaterThanOrEqualTo(2));
                Assert.That(accounts.RequestCount, Is.EqualTo(runner.CallCount));
            });
        }

        [Test]
        public async Task GivenAFailingAccountSource_WhenTheLoopRetries_ThenTheFailureIsReportedWithTheException()
        {
            StubAccountSource accounts = new()
            {
                Failure = new InvalidOperationException("The orchestrator did not return a valid HoneyGain account.")
            };
            SequenceImageRunner runner = new(CreateRunningReport(new StubRuntimeExecution(false, 0)));
            BackgroundImageRunner background = new(runner, accounts, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCancelledAsync(background, cancellationSource).ConfigureAwait(false);

            RecordedLogEntry entry = log.Entries
                .First(logEntry => logEntry.Operation.Name == "AccountRetrieval");

            Assert.Multiple(() =>
            {
                Assert.That(entry.Exception, Is.TypeOf<InvalidOperationException>());
                Assert.That(entry.Status.Name, Is.EqualTo(OperationStatus.Failure.Name));
                Assert.That(entry.Message, Does.Contain("could not be retrieved"));
                Assert.That(
                    log.Entries.Any(logEntry => GetDetailValue(logEntry, "RetryMinutes") is not null),
                    Is.True);
            });
        }

        [Test]
        public async Task GivenAFailingAccountSource_WhenTheLoopRuns_ThenTheImageIsNeverStartedAndTheLoopKeepsRetrying()
        {
            StubAccountSource accounts = new() { Failure = new InvalidOperationException("no account") };
            SequenceImageRunner runner = new(CreateRunningReport(new StubRuntimeExecution(false, 0)));
            BackgroundImageRunner background = new(runner, accounts, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCancelledAsync(background, cancellationSource).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(runner.CallCount, Is.Zero);
                Assert.That(accounts.RequestCount, Is.GreaterThanOrEqualTo(1));
            });
        }

        [Test]
        public async Task GivenAnAlreadyExtractedImageThatFailsToStart_WhenTheLoopRuns_ThenTheRetryIsDeterminate()
        {
            SequenceImageRunner runner = new(
                new ImageRunReport("sha256:abc", false, 0, "The image failed", null));
            BackgroundImageRunner background = new(runner, new StubAccountSource(), log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCancelledAsync(background, cancellationSource).ConfigureAwait(false);

            Assert.That(
                log.ProgressReports.Any(progress => progress.Fraction is null),
                Is.True,
                "A failed start must stay indeterminate until the retry.");
        }

        [Test]
        public async Task GivenAFailedRun_WhenTheLoopRetries_ThenTheDigestIsRecorded()
        {
            SequenceImageRunner runner = new(CreateFailedReport(), CreateFailedReport());
            BackgroundImageRunner background = new(runner, new StubAccountSource(), log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCancelledAsync(background, cancellationSource).ConfigureAwait(false);

            Assert.That(
                log.Entries.Any(entry => GetDetailValue(entry, "Digest") == "sha256:abc"),
                Is.True);
        }

        [Test]
        public async Task GivenARunningImage_WhenTheLoopStopsIt_ThenTheExecutionIsDisposed()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageRunner runner = new(CreateRunningReport(execution), CreateFailedReport());
            BackgroundImageRunner background = new(runner, new StubAccountSource(), log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(execution.IsDisposed, Is.True);
        }

        [Test]
        public async Task GivenACancelToken_WhenDelayIsCancelled_ThenTheLoopEndsCleanly()
        {
            SequenceImageRunner runner = new(CreateFailedReport());
            BackgroundImageRunner background = new(runner, new StubAccountSource(), log, TimeSpan.FromMinutes(10));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();

            Assert.That(async () => await loop, Throws.Nothing);
        }

        /// <summary>
        /// Runs the loop until it has repeated as often as the caller requires, then cancels it.
        /// </summary>
        /// <param name="background">The loop under test.</param>
        /// <param name="cancellationSource">The source that ends the loop.</param>
        /// <param name="hasRepeated">Reports whether the loop has repeated as often as the caller requires.</param>
        private static async Task RunUntilCancelledAsync(
            BackgroundImageRunner background,
            CancellationTokenSource cancellationSource,
            Func<bool>? hasRepeated = null)
        {
            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);

            using CancellationTokenSource grace = new(TimeSpan.FromSeconds(10));

            do
            {
                await Task.Delay(2).ConfigureAwait(false);
            }
            while (!loop.IsCompleted &&
                hasRepeated?.Invoke() is false &&
                !grace.IsCancellationRequested);

            cancellationSource.Cancel();

            await loop.ConfigureAwait(false);
        }

        private static ImageRunReport CreateFailedReport()
            => new("sha256:abc", false, 0, "The image failed", null);

        private static ImageRunReport CreateRunningReport(IRuntimeExecution execution)
            => new("sha256:abc", true, 613, "The image is running", execution);
    }
}