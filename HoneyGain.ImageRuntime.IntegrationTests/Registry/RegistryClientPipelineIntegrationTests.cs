using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Registry;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises manifest resolution and blob streaming over the real HTTP pipeline.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientPipelineIntegrationTests
    {
        private const string PlatformDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private RegistryHttpHandler handler = null!;
        private HttpClient httpClient = null!;
        private RegistryClient client = null!;
        private ImageRuntimeSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new RegistryHttpHandler();
            httpClient = new HttpClient(handler);
            client = new RegistryClient(httpClient);
            settings = new ImageRuntimeSettings();
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenAPlatformManifestAtTheTag_WhenResolving_ThenTheDigestIsReadWithAHeadRequest()
        {
            handler.AddManifest(settings.ImageTag, CreatePlatformManifest());
            handler.HeadDigestHeader = PlatformDigest;

            await client.ResolveManifestAsync(settings, "token", "arm64", CancellationToken.None);

            HttpRequestSnapshot headRequest = handler.Requests.Last();

            Assert.Multiple(() =>
            {
                Assert.That(headRequest.Method, Is.EqualTo("HEAD"));
                Assert.That(headRequest.PathAndQuery, Does.Contain("/manifests/latest"));
                Assert.That(headRequest.Authorization, Is.EqualTo("Bearer token"));
            });
        }

        [Test]
        public async Task GivenAManifestListWithAVariant_WhenResolvingTheArchitecture_ThenThePlatformIsStillSelected()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestListWithVariant());
            handler.AddManifest(PlatformDigest, CreatePlatformManifest());

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.IsPlatformSpecific, Is.True);
            });
        }

        [Test]
        public async Task GivenAManifestListWithTheLinuxOperatingSystemInUpperCase_WhenResolving_ThenItMatches()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("LINUX", "ARM64"));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest());

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "token",
                "arm64",
                CancellationToken.None);

            Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
        }

        [Test]
        public async Task GivenABlobOfSeveralMegabytes_WhenOpeningTheLayer_ThenEveryByteIsRead()
        {
            byte[] blob = new byte[1048576];
            new Random(873).NextBytes(blob);
            handler.AddBlob("sha256:large", blob);

            await using Stream stream = await client.OpenLayerAsync(
                settings,
                "token",
                "sha256:large",
                CancellationToken.None);

            using MemoryStream copy = new();
            await stream.CopyToAsync(copy);

            Assert.That(copy.Length, Is.EqualTo(blob.Length));
        }

        [Test]
        public void GivenABlobStatusOfNotFound_WhenOpeningTheLayer_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.BlobStatus = HttpStatusCode.NotFound;

            Assert.That(
                async () => await client.OpenLayerAsync(settings, "token", "sha256:missing", CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public async Task GivenABlob_WhenOpeningTheLayer_ThenTheRequestTargetsTheBlobAddress()
        {
            handler.AddBlob("sha256:layer", [1, 2, 3]);

            await using Stream stream = await client.OpenLayerAsync(
                settings,
                "anonymous-token",
                "sha256:layer",
                CancellationToken.None);

            HttpRequestSnapshot request = handler.Requests.Single();

            Assert.Multiple(() =>
            {
                Assert.That(request.PathAndQuery, Does.Contain("/v2/honeygain/honeygain/blobs/sha256:layer"));
                Assert.That(request.Authorization, Is.EqualTo("Bearer anonymous-token"));
            });
        }

        [Test]
        public async Task GivenAManifestWithSeveralLayers_WhenParsingTheLayers_ThenTheirOrderIsPreserved()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64"));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest("sha256:first", "sha256:second"));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "token",
                "arm64",
                CancellationToken.None);

            Assert.That(
                RegistryClient.ParseLayers(manifest.Payload).Select(layer => layer.Digest),
                Is.EqualTo(new[] { "sha256:first", "sha256:second" }));
        }

        [Test]
        public async Task GivenAPlatformManifest_WhenEveryRequestIsInspected_ThenEachOneCarriesABearerToken()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64"));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest("sha256:layer"));

            await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            Assert.That(
                handler.Requests.All(request => request.Authorization == "Bearer anonymous-token"),
                Is.True);
        }

        private static string CreateManifestList(string operatingSystem, string architecture)
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{PlatformDigest}}",
                      "platform": { "architecture": "{{architecture}}", "os": "{{operatingSystem}}" }
                    }
                  ]
                }
                """;

        private static string CreateManifestListWithVariant()
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{PlatformDigest}}",
                      "platform": { "architecture": "arm64", "os": "linux", "variant": "v8" }
                    }
                  ]
                }
                """;

        private static string CreatePlatformManifest(params string[] digests)
        {
            string[] entries = digests
                .Select(digest => string.Concat(
                    "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"",
                    digest,
                    "\",\"size\":613}"))
                .ToArray();

            return string.Concat("{\"schemaVersion\":2,\"layers\":[", string.Join(',', entries), "]}");
        }
    }
}
