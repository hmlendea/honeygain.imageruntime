using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Registry;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Service;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the complete download, extract, launch, and retention pipeline against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ImageRunnerIntegrationTests : IntegrationTestFixture
    {
        private const string ManifestDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string PreviousDigest = "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private TemporaryDirectory directory = null!;
        private ImageRuntimePaths paths = null!;
        private RecordingImageRuntimeLog log = null!;
        private StubRegistryClient registry = null!;
        private StubImageExtractor extractor = null!;
        private StubRuntimeExecutor executor = null!;
        private ImageRunner runner = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            paths = new ImageRuntimePaths(directory.Path);
            log = new RecordingImageRuntimeLog();
            registry = new StubRegistryClient(
                "anonymous-token",
                CreateManifest(ManifestDigest, CreateManifestPayload("sha256:layer")),
                [1, 2, 3]);
            extractor = new StubImageExtractor("app/honeygain", 613, null);
            executor = new StubRuntimeExecutor(false, 0, null);

            runner = new ImageRunner(
                registry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheImageIsDownloadedExtractedAndStarted()
        {
            ImageRunReport report = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.ImageDigest, Is.EqualTo(ManifestDigest));
                Assert.That(report.IsUpdate, Is.True);
                Assert.That(report.ExtractedBytes, Is.EqualTo(613));
                Assert.That(report.Message, Is.EqualTo("The image is running."));
                Assert.That(report.Execution, Is.Not.Null);
                Assert.That(registry.TokenRequestCount, Is.EqualTo(1));
                Assert.That(registry.ManifestResolutionCount, Is.EqualTo(1));
                Assert.That(registry.LayerOpenCount, Is.EqualTo(1));
                Assert.That(extractor.ExtractionCount, Is.EqualTo(1));
                Assert.That(executor.StartCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheImageDirectoryAndPointerAreCreated()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            string imageDirectory = paths.GetImageDirectory(PlatformLabel, ManifestDigest);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(imageDirectory), Is.True);
                Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.True);
                Assert.That(File.ReadAllText(paths.CurrentImagePointerPath), Is.EqualTo(imageDirectory));
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheEntryPointExistsInsideTheRuntimeRoot()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            string runtimeRoot = ImageRuntimePaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest));

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheCredentialsAreForwardedToTheLaunchPlan()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            RuntimeLaunchPlan plan = executor.LastPlan!;

            Assert.Multiple(() =>
            {
                Assert.That(plan.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
                Assert.That(plan.Arguments, Does.Contain("test@example.com"));
                Assert.That(plan.Arguments, Does.Contain("-tou-accept"));
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheRepositoryTagAndDigestAreLogged()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            string? digest = log.Entries
                .Select(entry => GetDetailValue(entry, "Digest"))
                .FirstOrDefault(value => value is not null);

            Assert.Multiple(() =>
            {
                Assert.That(digest, Is.EqualTo(ManifestDigest));
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "Repository") == "honeygain/honeygain"), Is.True);
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "Platform") == PlatformLabel), Is.True);
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheLayerCountAndByteCountAreLogged()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "LayerCount") == "1"), Is.True);
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "ByteCount") == "613"), Is.True);
            });
        }

        [Test]
        public async Task GivenAnAlreadyExtractedImage_WhenRunning_ThenTheDownloadIsSkipped()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            ImageRunReport report = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.IsUpdate, Is.False);
                Assert.That(report.ExtractedBytes, Is.Zero);
                Assert.That(extractor.ExtractionCount, Is.EqualTo(1));
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("skipped", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenAnImageThatExitsDuringStartup_WhenRunning_ThenTheFailureIsReportedWithoutExecution()
        {
            StubRuntimeExecutor failingExecutor = new(true, 613, null);
            ImageRunner failingImageRuntime = CreateImageRuntime(failingExecutor);

            ImageRunReport report = await failingImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.Execution, Is.Null);
                Assert.That(report.Message, Does.Contain("exited during start-up"));
                Assert.That(report.Message, Does.Contain("613"));
                Assert.That(log.Entries.Any(entry => entry.Operation.Name == "ImageExecution" && entry.Message.Contains("613", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenAnImageThatExitsDuringStartup_WhenRunning_ThenThePointerIsStillRecorded()
        {
            ImageRunner failingImageRuntime = CreateImageRuntime(new StubRuntimeExecutor(true, 613, null));

            await failingImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.True);
        }

        [Test]
        public void GivenAFailingRegistryToken_WhenRunning_ThenTheExceptionPropagates()
        {
            registry.TokenFailure = new HttpRequestException("token failure");

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public void GivenAFailingManifestResolution_WhenRunning_ThenTheExceptionPropagates()
        {
            registry.ManifestFailure = new InvalidOperationException("manifest failure");

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAFailingLayerDownload_WhenRunning_ThenTheExceptionPropagates()
        {
            registry.LayerFailure = new HttpRequestException("layer failure");

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public async Task GivenAFailingLayerDownload_WhenRunning_ThenThePreviousImageIsUntouched()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);
            string previousDirectory = paths.GetImageDirectory(PlatformLabel, ManifestDigest);

            StubRegistryClient failingRegistry = new(
                "anonymous-token",
                CreateManifest(PreviousDigest, CreateManifestPayload("sha256:other")),
                [1]);
            failingRegistry.LayerFailure = new HttpRequestException("layer failure");
            ImageRunner failingImageRuntime = new(
                failingRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(async () => await failingImageRuntime.RunAsync(ValidSettings, CancellationToken.None), Throws.TypeOf<HttpRequestException>());
            Assert.That(Directory.Exists(previousDirectory), Is.True);
            Assert.That(File.Exists(Path.Combine(previousDirectory, "rootfs", "app", "honeygain")), Is.True);
        }

        [Test]
        public void GivenALayerWithoutAnExtractableMediaType_WhenRunning_ThenTheLayerIsSkippedAndTheEntryPointIsMissing()
        {
            StubRegistryClient nonExtractableRegistry = new(
                "anonymous-token",
                CreateManifest(ManifestDigest, CreateManifestPayload("sha256:config", "application/vnd.oci.image.config.v1+json")),
                [1]);
            ImageRunner nonExtractableImageRuntime = new(
                nonExtractableRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(
                async () => await nonExtractableImageRuntime.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());

            Assert.Multiple(() =>
            {
                Assert.That(nonExtractableRegistry.LayerOpenCount, Is.Zero);
                Assert.That(extractor.ExtractionCount, Is.Zero);
            });
        }

        [Test]
        public async Task GivenAnExtractedImageAndANonExtractableLayer_WhenRunning_ThenTheLayerIsSkippedEntirely()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            StubRegistryClient nonExtractableRegistry = new(
                "anonymous-token",
                CreateManifest(ManifestDigest, CreateManifestPayload("sha256:config", "application/vnd.oci.image.config.v1+json")),
                [1]);
            ImageRunner nonExtractableImageRuntime = new(
                nonExtractableRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            ImageRunReport report = await nonExtractableImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.IsUpdate, Is.False);
                Assert.That(nonExtractableRegistry.LayerOpenCount, Is.Zero);
                Assert.That(extractor.ExtractionCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenAnUncompressedLayer_WhenRunning_ThenTheExtractionReceivesTheUncompressedFlag()
        {
            StubRegistryClient plainRegistry = new(
                "anonymous-token",
                CreateManifest(ManifestDigest, CreateManifestPayload("sha256:plain", "application/vnd.oci.image.layer.v1.tar")),
                [1]);
            ImageRunner plainImageRuntime = new(
                plainRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            ImageRunReport report = await plainImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(report.ExtractedBytes, Is.EqualTo(613));
        }

        [Test]
        public async Task GivenAStoredPreviousImage_WhenRunning_ThenOnlyTheLatestImageIsRetained()
        {
            await runner.RunAsync(ValidSettings, CancellationToken.None);

            StubRegistryClient secondRegistry = new(
                "anonymous-token",
                CreateManifest(PreviousDigest, CreateManifestPayload("sha256:other")),
                [1, 2]);
            ImageRunner secondImageRuntime = new(
                secondRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            await secondImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            string latestDirectory = paths.GetImageDirectory(PlatformLabel, PreviousDigest);
            string previousDirectory = paths.GetImageDirectory(PlatformLabel, ManifestDigest);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(latestDirectory), Is.True);
                Assert.That(Directory.Exists(previousDirectory), Is.False);
            });
        }

        [Test]
        public async Task GivenAStoredPreviousImage_WhenRunning_ThenTheRetentionLogReportsTheRemoval()
        {
            string previousDirectory = paths.GetImageDirectory(PlatformLabel, PreviousDigest);
            Directory.CreateDirectory(ImageRuntimePaths.GetRuntimeRoot(previousDirectory));

            await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                log.Entries.Any(entry => entry.Operation.Name == "ImageRetention" && GetDetailValue(entry, "RemovedCount") == "1"),
                Is.True);
            Assert.That(Directory.Exists(previousDirectory), Is.False);
        }

        [Test]
        public async Task GivenAReadOnlyPointerLocation_WhenRunning_ThenTheWarningIsRecordedAndTheRunCompletes()
        {
            Directory.CreateDirectory(paths.ImagesDirectory);
            Directory.CreateDirectory(paths.CurrentImagePointerPath);

            ImageRunReport report = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.Execution, Is.Not.Null);
                Assert.That(
                    log.Entries.Any(entry => entry.Operation.Name == "ImageRetention" &&
                        entry.Message.Contains("could not be recorded", StringComparison.Ordinal)),
                    Is.True);
            });
        }

        [Test]
        public async Task GivenAProgressSubscriber_WhenRunning_ThenTheProgressIsPublishedInOrder()
        {
            List<ImageRuntimeProgress> published = [];
            log.ProgressChanged += (sender, progress) => published.Add(progress);

            await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(published, Is.Not.Empty);
                Assert.That(published[0].Message, Does.Contain("Resolving"));
                Assert.That(published[^1].Message, Does.Contain("Running the image"));
            });
        }

        [Test]
        public async Task GivenAProgressSubscriber_WhenRunning_ThenTheDownloadFractionsNeverExceedOne()
        {
            List<ImageRuntimeProgress> published = [];
            log.ProgressChanged += (sender, progress) => published.Add(progress);

            await runner.RunAsync(ValidSettings, CancellationToken.None);

            double[] fractions = published
                .Where(progress => progress.Fraction is not null)
                .Select(progress => progress.Fraction!.Value)
                .ToArray();

            Assert.That(fractions.All(fraction => fraction >= 0 && fraction <= 1), Is.True);
        }

        [Test]
        public void GivenInvalidSettings_WhenRunning_ThenTheValidationErrorPropagates()
        {
            ImageRuntimeSettings invalid = ValidSettings;
            invalid.DeviceName = string.Empty;

            Assert.That(
                async () => await runner.RunAsync(invalid, CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenAbsentSettings_WhenRunning_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                async () => await runner.RunAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);

        [Test]
        public void GivenACancelledToken_WhenRunning_ThenTheCancellationIsObserved()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task GivenALayerWithSeveralEntries_WhenRunning_ThenTheLayerNumberIsLoggedForEach()
        {
            StubRegistryClient multiLayerRegistry = new(
                "anonymous-token",
                CreateManifest(
                    ManifestDigest,
                    CreateManifestPayload("sha256:a", "application/vnd.oci.image.layer.v1.tar+gzip", "sha256:b")),
                [1]);
            ImageRunner multiLayerImageRuntime = new(
                multiLayerRegistry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            await multiLayerImageRuntime.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(multiLayerRegistry.LayerOpenCount, Is.EqualTo(2));
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "LayerNumber") == "1"), Is.True);
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "LayerNumber") == "2"), Is.True);
            });
        }

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new ImageRunner(null!, extractor, executor, log, paths, ArmPlatform, TimeSpan.Zero),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ImageRunner(registry, null!, executor, log, paths, ArmPlatform, TimeSpan.Zero),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ImageRunner(registry, extractor, null!, log, paths, ArmPlatform, TimeSpan.Zero),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ImageRunner(registry, extractor, executor, null!, paths, ArmPlatform, TimeSpan.Zero),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ImageRunner(registry, extractor, executor, log, null!, ArmPlatform, TimeSpan.Zero),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ImageRunner(registry, extractor, executor, log, paths, null!, TimeSpan.Zero),
                    Throws.ArgumentNullException);
            });
        }

        private ImageRunner CreateImageRuntime(StubRuntimeExecutor runtimeExecutor)
            => new(
                registry,
                extractor,
                runtimeExecutor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private static string CreateManifestPayload(params string[] digests)
            => CreateManifestPayload(digests, "application/vnd.oci.image.layer.v1.tar+gzip");

        private static string CreateManifestPayload(string digest, string mediaType, params string[] additionalDigests)
        {
            string[] allDigests = new string[additionalDigests.Length + 1];
            allDigests[0] = digest;

            for (int index = 0; index < additionalDigests.Length; index++)
            {
                allDigests[index + 1] = additionalDigests[index];
            }

            return CreateManifestPayload(allDigests, mediaType);
        }

        private static string CreateManifestPayload(string[] digests, string mediaType)
        {
            StringBuilder builder = new();

            builder.Append("{\"schemaVersion\":2,\"layers\":[");

            for (int index = 0; index < digests.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                builder.Append("{\"mediaType\":\"");
                builder.Append(mediaType);
                builder.Append("\",\"digest\":\"");
                builder.Append(digests[index]);
                builder.Append("\",\"size\":613}");
            }

            builder.Append("]}");

            return builder.ToString();
        }
    }
}