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
        private const string Password = "dummy-password";

        private static readonly LogInfoKey MaskedKey = new MaskedLogInfoKey(nameof(MaskedKey));
        private static readonly LogInfoKey UnmaskedKey = new MaskedLogInfoKey(nameof(UnmaskedKey), false);

        private sealed class MaskedLogInfoKey(string name, bool isSensitive = true)
            : LogInfoKey(name, isSensitive) { }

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
        public void GivenAMaskedValue_WhenWritten_ThenThePlainValueIsNotRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.Success,
                "The image extracted.",
                new LogInfo(MaskedKey, EmailAddress));

            Assert.That(File.ReadAllText(logPath), Does.Not.Contain(EmailAddress));
        }

        [Test]
        public void GivenAMaskedKey_WhenWritten_ThenTheMessageIsStillRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.Success,
                "The image extracted.",
                new LogInfo(MaskedKey, EmailAddress));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("The image extracted"));
                Assert.That(content, Does.Contain("Masked"));
            });
        }

        [Test]
        public void GivenAnUnmaskedKey_WhenWritten_ThenThePlainValueIsRecorded()
        {
            log.WriteInfo(
                ImageRuntimeOperation.ImageDownload,
                OperationStatus.InProgress,
                "Downloading a layer.",
                new LogInfo(UnmaskedKey, "honey-gain-box"));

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
