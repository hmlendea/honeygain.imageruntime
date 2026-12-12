using System;
using System.IO;
using System.Linq;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Logging;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Logging
{
    /// <summary>
    /// Exercises the real NuciLog-backed image runtime log end to end.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimeLogIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private string logPath = null!;
        private ImageRuntimeLog log = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            logPath = directory.Combine("logs", "image-runtime.log");

            NuciLoggerSettings settings = new()
            {
                IsFileOutputEnabled = true,
                IsWriteFailureTolerated = true,
                LogFilePath = logPath,
                MinimumLevel = LogLevel.Info
            };

            log = new ImageRuntimeLog(new NuciLogger(settings));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnInfoLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteInfo(ImageRuntimeOperation.ImageRuntime, OperationStatus.Success, "Hello world");

            Assert.That(File.ReadAllText(logPath), Does.Contain("Hello world"));
        }

        [Test]
        public void GivenALine_WhenWritten_ThenTheFileRecordsTheOperationStatus()
        {
            log.WriteInfo(ImageRuntimeOperation.ImageRuntime, OperationStatus.Success, "Hello world");

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("OperationStatus"));
                Assert.That(content, Does.Contain("SUCCESS"));
            });
        }

        [Test]
        public void GivenAWarningLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteWarning(ImageRuntimeOperation.ImageExecution, OperationStatus.Failure, "Watch out");

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Watch out"));
                Assert.That(content, Does.Contain("ImageExecution"));
                Assert.That(content, Does.Contain("FAILURE"));
            });
        }

        [Test]
        public void GivenAnErrorLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteError(ImageRuntimeOperation.ImageRuntime, OperationStatus.Failure, "Failed");

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Failed"));
                Assert.That(content, Does.Contain("ERROR"));
            });
        }

        [Test]
        public void GivenAnErrorWithAnException_WhenWritten_ThenTheExceptionMessageIsRecorded()
        {
            log.WriteError(ImageRuntimeOperation.ImageRuntime, OperationStatus.Failure, "Failed", new InvalidOperationException("boom"));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Failed"));
                Assert.That(content, Does.Contain("boom"));
            });
        }

        [Test]
        public void GivenAnErrorWithAnExceptionAndDetails_WhenWritten_ThenEveryFieldIsRecorded()
        {
            log.WriteError(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.Failure,
                "Failed",
                new InvalidOperationException("boom"),
                new LogInfo(ImageRuntimeLogInfoKey.Digest, "sha256:abc"));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("boom"));
                Assert.That(content, Does.Contain("sha256:abc"));
            });
        }

        [Test]
        public void GivenAnErrorWithDetails_WhenWritten_ThenTheDetailsAreRecorded()
        {
            log.WriteError(
                ImageRuntimeOperation.ImageRuntime,
                OperationStatus.Failure,
                "Failed",
                new LogInfo(ImageRuntimeLogInfoKey.ExitCode, 613));

            Assert.That(File.ReadAllText(logPath), Does.Contain("613"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenBlankRuntimeOutput_WhenWritten_ThenNothingIsRecorded(string output)
        {
            log.WriteRuntimeOutput(ImageRuntimeOperation.ImageExecution, OperationStatus.InProgress, output);

            Assert.That(File.Exists(logPath), Is.False);
        }

        [Test]
        public void GivenRuntimeOutput_WhenWritten_ThenItIsRecordedAsInformation()
        {
            log.WriteRuntimeOutput(ImageRuntimeOperation.ImageExecution, OperationStatus.InProgress, "image output");

            Assert.That(File.ReadAllText(logPath), Does.Contain("image output"));
        }

        [Test]
        public void GivenAProgressReport_WhenPublished_ThenTheSubscriberReceivesTheMessage()
        {
            ImageRuntimeProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "Downloading");

            Assert.Multiple(() =>
            {
                Assert.That(received, Is.Not.Null);
                Assert.That(received!.Message, Is.EqualTo("Downloading"));
                Assert.That(received.Fraction, Is.Null);
                Assert.That(File.ReadAllText(logPath), Does.Contain("INPROGRESS"));
            });
        }

        [Test]
        public void GivenAFractionBelowZero_WhenReported_ThenTheFractionIsClampedToZero()
        {
            ImageRuntimeProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "Downloading", -8.73);

            Assert.That(received!.Fraction, Is.EqualTo(0));
        }

        [Test]
        public void GivenAFractionAboveOne_WhenReported_ThenTheFractionIsClampedToOne()
        {
            ImageRuntimeProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "Downloading", 87.3);

            Assert.That(received!.Fraction, Is.EqualTo(1));
        }

        [Test]
        public void GivenAFractionInsideTheRange_WhenReported_ThenTheFractionIsUnchanged()
        {
            ImageRuntimeProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "Downloading", 0.61);

            Assert.That(received!.Fraction, Is.EqualTo(0.61));
        }

        [Test]
        public void GivenProgressWithDetails_WhenReported_ThenTheDetailsAreRecordedAndTheFractionIsNull()
        {
            ImageRuntimeProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.InProgress,
                "Downloading",
                new LogInfo(ImageRuntimeLogInfoKey.LayerCount, 8));

            Assert.That(received!.Fraction, Is.Null);
            Assert.That(File.ReadAllText(logPath), Does.Contain("LayerCount"));
        }

        [Test]
        public void GivenSeveralProgressReports_WhenPublished_ThenEverySubscriberReceivesEachReport()
        {
            int count = 0;
            log.ProgressChanged += (sender, progress) => count++;

            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "One");
            log.ReportProgress(ImageRuntimeOperation.ImageDownload, OperationStatus.InProgress, "Two");

            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void GivenAbsentLogger_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new ImageRuntimeLog(null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenACustomOperation_WhenWritten_ThenTheOperationNameIsRecorded()
            => Assert.That(
                ImageRuntimeOperation.ImageRetention.Name,
                Is.EqualTo("ImageRetention"));

        [Test]
        public void GivenTheDocumentedOperations_WhenInspected_ThenEveryNameIsPresent()
        {
            string[] names =
            [
                ImageRuntimeOperation.ImageRuntime.Name,
                ImageRuntimeOperation.ImageResolution.Name,
                ImageRuntimeOperation.ImageDownload.Name,
                ImageRuntimeOperation.ImageExecution.Name,
                ImageRuntimeOperation.ImageRetention.Name
            ];

            Assert.Multiple(() =>
            {
                Assert.That(names, Has.All.Not.Empty);
                Assert.That(names.Distinct().Count(), Is.EqualTo(5));
            });
        }

        [Test]
        public void GivenTheDocumentedInfoKeys_WhenInspected_ThenTheirNamesMatchTheProperties()
        {
            Assert.Multiple(() =>
            {
                Assert.That(ImageRuntimeLogInfoKey.Repository.Name, Is.EqualTo("Repository"));
                Assert.That(ImageRuntimeLogInfoKey.Tag.Name, Is.EqualTo("Tag"));
                Assert.That(ImageRuntimeLogInfoKey.Platform.Name, Is.EqualTo("Platform"));
                Assert.That(ImageRuntimeLogInfoKey.Digest.Name, Is.EqualTo("Digest"));
                Assert.That(ImageRuntimeLogInfoKey.Reference.Name, Is.EqualTo("Reference"));
                Assert.That(ImageRuntimeLogInfoKey.LayerCount.Name, Is.EqualTo("LayerCount"));
                Assert.That(ImageRuntimeLogInfoKey.LayerNumber.Name, Is.EqualTo("LayerNumber"));
                Assert.That(ImageRuntimeLogInfoKey.ByteCount.Name, Is.EqualTo("ByteCount"));
                Assert.That(ImageRuntimeLogInfoKey.ExitCode.Name, Is.EqualTo("ExitCode"));
                Assert.That(ImageRuntimeLogInfoKey.RetryMinutes.Name, Is.EqualTo("RetryMinutes"));
                Assert.That(ImageRuntimeLogInfoKey.RemovedCount.Name, Is.EqualTo("RemovedCount"));
            });
        }
    }
}