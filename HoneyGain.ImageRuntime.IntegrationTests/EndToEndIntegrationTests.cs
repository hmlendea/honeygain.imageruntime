using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Registry;
using HoneyGain.ImageRuntime.Service;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests
{
    /// <summary>
    /// Exercises the complete pipeline with the real HTTP pipeline, the real extractor, and the real file system.
    /// </summary>
    [TestFixture]
    public sealed class EndToEndIntegrationTests : IntegrationTestFixture
    {
        private const string ManifestDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string LayerDigest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";

        private TemporaryDirectory directory = null!;
        private RegistryHttpHandler handler = null!;
        private HttpClient httpClient = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            handler = new RegistryHttpHandler();
            httpClient = new HttpClient(handler);
        }

        [TearDown]
        public void TearDown()
        {
            httpClient.Dispose();
            directory.Dispose();
        }

        [Test]
        public async Task GivenAContainerImage_WhenRunningTheWholePipeline_ThenTheImageIsExtractedAndStarted()
        {
            byte[] layer = CreateGzipLayer(("app/honeygain", "binary"));
            ArrangeRegistry(layer);

            ImageRuntimePaths paths = new(directory.Path);
            RecordingImageRuntimeLog log = new();
            StubRuntimeExecutor executor = new(false, 0, null);

            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            ImageRunReport report = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.ImageDigest, Is.EqualTo(ManifestDigest));
                Assert.That(report.IsUpdate, Is.True);
                Assert.That(report.Execution, Is.Not.Null);
                Assert.That(
                    File.ReadAllText(Path.Combine(
                        ImageRuntimePaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest)),
                        "app",
                        "honeygain")),
                    Is.EqualTo("binary"));
                Assert.That(handler.Requests.Count, Is.EqualTo(4));
                Assert.That(handler.Requests[0].PathAndQuery, Does.StartWith("/token"));
                Assert.That(handler.Requests[1].PathAndQuery, Does.Contain("/manifests/"));
                Assert.That(handler.Requests[2].PathAndQuery, Does.Contain("/manifests/"));
                Assert.That(handler.Requests[3].PathAndQuery, Does.Contain(string.Concat("/blobs/", LayerDigest)));
            });
        }

        [Test]
        public async Task GivenAnUncompressedContainerImage_WhenRunningTheWholePipeline_ThenTheImageIsExtracted()
        {
            byte[] layer = CreateTarLayer(("app/honeygain", "binary"));
            ArrangeRegistry(layer, "application/vnd.oci.image.layer.v1.tar");

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            ImageRunReport report = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.ExtractedBytes, Is.GreaterThan(0));
                Assert.That(
                    File.Exists(Path.Combine(
                        ImageRuntimePaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest)),
                        "app",
                        "honeygain")),
                    Is.True);
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunningTwice_ThenTheSecondRunSkipsTheDownload()
        {
            ArrangeRegistry(CreateGzipLayer(("app/honeygain", "binary")));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            await runner.RunAsync(ValidSettings, CancellationToken.None);
            int requestsAfterFirstRun = handler.Requests.Count;

            ImageRunReport second = await runner.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(second.IsUpdate, Is.False);
                Assert.That(handler.Requests.Count, Is.EqualTo(requestsAfterFirstRun + 3));
                Assert.That(handler.Requests.Last().PathAndQuery, Does.Contain("/manifests/"), "The layer must not be downloaded again.");
            });
        }

        [Test]
        public void GivenAnImageThatEscapesTheRoot_WhenRunningTheWholePipeline_ThenTheExtractionIsRejected()
        {
            ArrangeRegistry(CreateGzipLayer(("../escaped", "malicious")));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAnImageThatExceedsTheSizeBound_WhenRunningTheWholePipeline_ThenTheExtractionIsRejected()
        {
            ArrangeRegistry(CreateGzipLayer(("app/honeygain", new string('x', 4096))));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(1024, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenARegistryThatFails_WhenRunningTheWholePipeline_ThenTheFailurePropagates()
        {
            handler.TokenStatus = HttpStatusCode.Unauthorized;

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public async Task GivenAPullWithSeveralLayers_WhenRunningTheWholePipeline_ThenEveryLayerIsApplied()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest(
                "latest",
                CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(
                ManifestDigest,
                CreatePlatformManifest(("sha256:layer-one", 4), ("sha256:layer-two", 5)));
            handler.AddBlob("sha256:layer-one", CreateGzipLayer(("app/honeygain", "binary")));
            handler.AddBlob("sha256:layer-two", CreateGzipLayer(("etc/issue", "linux")));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            await runner.RunAsync(ValidSettings, CancellationToken.None);

            string runtimeRoot = ImageRuntimePaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest));

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("binary"));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "etc", "issue")), Is.EqualTo("linux"));
            });
        }

        [Test]
        public async Task GivenAnOrchestratorAccount_WhenTheWholeLoopRuns_ThenTheAssignedCredentialsReachTheImage()
        {
            byte[] layer = CreateGzipLayer(("app/honeygain", "binary"));
            ArrangeRegistry(layer);

            ImageRuntimePaths paths = new(directory.Path);
            RecordingImageRuntimeLog log = new();
            StubAccountSource accounts = new(new AccountCredentials("test@example.com", "Parola123!"));
            StubRuntimeExecutor executor = new(false, 0, null);

            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            BackgroundImageRunner background = new(runner, accounts, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(40);
            cancellationSource.Cancel();
            await loop;

            Assert.Multiple(() =>
            {
                Assert.That(accounts.RequestCount, Is.GreaterThanOrEqualTo(1));
                Assert.That(executor.StartCount, Is.GreaterThanOrEqualTo(1));
                Assert.That(
                    executor.LastPlan!.Arguments,
                    Does.Contain("test@example.com"));
            });
        }

        [Test]
        public async Task GivenAWholePipeline_WhenTheImageRuns_ThenThePointerRecordsTheImageDirectory()
        {
            ArrangeRegistry(CreateGzipLayer(("app/honeygain", "binary")));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            await runner.RunAsync(ValidSettings, CancellationToken.None);

            string imageDirectory = paths.GetImageDirectory(PlatformLabel, ManifestDigest);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.True);
                Assert.That(File.ReadAllText(paths.CurrentImagePointerPath), Is.EqualTo(imageDirectory));
            });
        }

        [Test]
        public async Task GivenAWholePipeline_WhenTheManifestOmitsTheArchitecture_ThenTheFailurePropagates()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "amd64", ManifestDigest));

            ImageRuntimePaths paths = new(directory.Path);
            ImageRunner runner = new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingImageRuntimeLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

            Assert.That(
                async () => await runner.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        private void ArrangeRegistry(byte[] layer, string mediaType = "application/vnd.oci.image.layer.v1.tar+gzip")        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, layer.Length), mediaType));
            handler.AddBlob(LayerDigest, layer);
        }

        private static string CreateManifestList(string operatingSystem, string architecture, string digest)
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{digest}}",
                      "platform": { "architecture": "{{architecture}}", "os": "{{operatingSystem}}" }
                    }
                  ]
                }
                """;

        private static string CreatePlatformManifest((string Digest, long Size) layer, string mediaType)
            => string.Concat(
                "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"",
                mediaType,
                "\",\"digest\":\"",
                layer.Digest,
                "\",\"size\":",
                layer.Size,
                "}]}");

        private static string CreatePlatformManifest(params (string Digest, long Size)[] layers)
        {
            string[] entries = layers
                .Select(layer => string.Concat(
                    "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"",
                    layer.Digest,
                    "\",\"size\":",
                    layer.Size,
                    "}"))
                .ToArray();

            return string.Concat("{\"schemaVersion\":2,\"layers\":[", string.Join(',', entries), "]}");
        }

        private static byte[] CreateTarLayer(params (string Name, string Content)[] entries)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                foreach ((string name, string content) in entries)
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
                    });
                }
            }

            return stream.ToArray();
        }

        private static byte[] CreateGzipLayer(params (string Name, string Content)[] entries)
        {
            byte[] archive = CreateTarLayer(entries);

            using MemoryStream compressed = new();

            using (GZipStream gzip = new(compressed, CompressionMode.Compress, true))
            {
                gzip.Write(archive);
            }

            return compressed.ToArray();
        }
    }
}