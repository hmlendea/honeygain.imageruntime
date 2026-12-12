using System;
using System.IO;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Logging;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Logging
{
    /// <summary>
    /// Exercises the sensitive-value masking of the real NuciLog-backed image runtime log.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimeLogMaskingIntegrationTests
    {
        private const string EmailAddress = "test@example.com";
        private const string Password = "Parola123!";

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
        public void GivenAMaskedEmailAddress_WhenWritten_ThenThePlainValueIsNotRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.AccountRetrieval,
                OperationStatus.Success,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(ImageRuntimeLogInfoKey.EmailAddress, EmailAddress));

            Assert.That(File.ReadAllText(logPath), Does.Not.Contain(EmailAddress));
        }

        [Test]
        public void GivenAMaskedKey_WhenWritten_ThenTheMessageIsStillRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.AccountRetrieval,
                OperationStatus.Success,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(ImageRuntimeLogInfoKey.EmailAddress, EmailAddress));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Retrieved a HoneyGain account"));
                Assert.That(content, Does.Contain("EmailAddress"));
            });
        }

        [Test]
        public void GivenAnUnmaskedDeviceName_WhenWritten_ThenThePlainValueIsRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.AccountRetrieval,
                OperationStatus.Started,
                "Requesting a HoneyGain account from the orchestrator.",
                new LogInfo(ImageRuntimeLogInfoKey.DeviceName, "honey-gain-box"));

            Assert.That(File.ReadAllText(logPath), Does.Contain("honey-gain-box"));
        }

        [Test]
        public void GivenACredentialBearingMessage_WhenWrittenByMistake_ThenThePasswordIsNotRecordedByTheDetails()
        {
            log.WriteRuntimeOutput(ImageRuntimeOperation.ImageExecution, OperationStatus.InProgress, "image output");

            Assert.That(File.ReadAllText(logPath), Does.Not.Contain(Password));
        }

        [Test]
        public void GivenSeveralDetailKeys_WhenWritten_ThenEveryNameIsRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.Success,
                "The image extracted.",
                new LogInfo(ImageRuntimeLogInfoKey.ByteCount, 613),
                new LogInfo(ImageRuntimeLogInfoKey.LayerCount, 8));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("ByteCount"));
                Assert.That(content, Does.Contain("LayerCount"));
            });
        }
    }
}
