using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Registry;
using HoneyGain.ImageRuntime.Service;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises the settings validation boundary through the real image runtime entry point.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimeSettingsIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;
        private ImageRunner runner = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            runner = new ImageRunner(
                new StubRegistryClient(
                    "token",
                    CreateManifest(
                        "sha256:abc",
                        "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:layer\",\"size\":1}]}"),
                    [1]),
                new StubImageExtractor("app/honeygain", 1, null),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                new ImageRuntimePaths(directory.Path),
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenCompleteCredentials_WhenValidating_ThenNoExceptionIsThrown()
            => Assert.That(() => ValidSettings.Validate(), Throws.Nothing);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankDeviceName_WhenValidating_ThenAnArgumentExceptionIsThrown(string deviceName)
            => Validate(settings => settings.DeviceName = deviceName, nameof(ImageRuntimeSettings.DeviceName));

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("http://example.com")]
        public void GivenAnInvalidOrchestratorUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string orchestratorUrl)
            => Validate(settings => settings.OrchestratorUrl = orchestratorUrl, nameof(ImageRuntimeSettings.OrchestratorUrl));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankOrchestratorApiKey_WhenValidating_ThenAnArgumentExceptionIsThrown(string orchestratorApiKey)
            => Validate(settings => settings.OrchestratorApiKey = orchestratorApiKey, nameof(ImageRuntimeSettings.OrchestratorApiKey));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankRegistryHost_WhenValidating_ThenAnArgumentExceptionIsThrown(string registryHost)
            => Validate(settings => settings.RegistryHost = registryHost, nameof(ImageRuntimeSettings.RegistryHost));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankRepository_WhenValidating_ThenAnArgumentExceptionIsThrown(string repository)
            => Validate(settings => settings.ImageRepository = repository, nameof(ImageRuntimeSettings.ImageRepository));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankTag_WhenValidating_ThenAnArgumentExceptionIsThrown(string tag)
            => Validate(settings => settings.ImageTag = tag, nameof(ImageRuntimeSettings.ImageTag));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenAMaximumExtractedBytesThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(long maximumExtractedBytes)
            => ValidateOutOfRange(settings => settings.MaximumExtractedBytes = maximumExtractedBytes, nameof(ImageRuntimeSettings.MaximumExtractedBytes));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenAMaximumArchiveEntriesThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(int maximumArchiveEntries)
            => ValidateOutOfRange(settings => settings.MaximumArchiveEntries = maximumArchiveEntries, nameof(ImageRuntimeSettings.MaximumArchiveEntries));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenARetryIntervalThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(int retryIntervalMinutes)
            => ValidateOutOfRange(settings => settings.RetryIntervalMinutes = retryIntervalMinutes, nameof(ImageRuntimeSettings.RetryIntervalMinutes));

        [Test]
        public void GivenCompleteCredentials_WhenCheckingHasCredentials_ThenTrueIsReturned()
            => Assert.That(ValidSettings.HasCredentials, Is.True);

        [TestCase("")]
        [TestCase("   ")]
        public async Task GivenABlankDeviceName_WhenRunning_ThenTheValidationErrorStopsTheRun(string deviceName)
        {
            ImageRuntimeSettings settings = ValidSettings;
            settings.DeviceName = deviceName;

            Assert.That(
                async () => await runner.RunAsync(settings, CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenTheShippedSettings_WhenBoundingTheConfiguration_ThenThePlaceholdersAndDefaultsAreLoaded()
        {
            ConfigurationBuilder builder = new();
            builder.SetBasePath(TestContext.CurrentContext.TestDirectory);
            builder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
            IConfiguration configuration = builder.Build();

            ImageRuntimeSettings settings = new();
            configuration.GetSection(ImageRuntimeSettings.SectionName).Bind(settings);

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.EqualTo("my-linux-host"));
                Assert.That(settings.OrchestratorUrl, Is.EqualTo("[[HONEYGAIN_GATHERERS_ORCHESTRATOR_BASE_URL]]"));
                Assert.That(settings.OrchestratorApiKey, Is.EqualTo("[[HONEYGAIN_GATHERERS_ORCHESTRATOR_API_KEY]]"));
                Assert.That(settings.RetryIntervalMinutes, Is.EqualTo(10));
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
                Assert.That(settings.StorageDirectory, Is.Empty);
            });
        }

        private static void Validate(Action<ImageRuntimeSettings> change, string expectedParameterName)
        {
            ImageRuntimeSettings settings = ValidSettings;
            change(settings);

            ArgumentException exception = Assert.Throws<ArgumentException>(() => settings.Validate())!;

            Assert.That(exception.ParamName, Is.EqualTo(expectedParameterName));
        }

        private static void ValidateOutOfRange(Action<ImageRuntimeSettings> change, string expectedParameterName)
        {
            ImageRuntimeSettings settings = ValidSettings;
            change(settings);

            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate())!;

            Assert.That(exception.ParamName, Is.EqualTo(expectedParameterName));
        }
    }
}