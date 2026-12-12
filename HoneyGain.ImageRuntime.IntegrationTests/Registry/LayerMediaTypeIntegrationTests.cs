using System;

using HoneyGain.ImageRuntime.Registry;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises registry layer media type classification.
    /// </summary>
    [TestFixture]
    public sealed class LayerMediaTypeIntegrationTests
    {
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip")]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar.gzip")]
        public void GivenAGzipMediaType_WhenClassifyingIt_ThenItIsRecognisedAsCompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.True);

        [TestCase("application/vnd.oci.image.layer.v1.tar")]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar")]
        public void GivenATarMediaType_WhenClassifyingIt_ThenItIsRecognisedAsUncompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.True);

        [TestCase("")]
        [TestCase("application/json")]
        [TestCase(null)]
        public void GivenANonLayerMediaType_WhenClassifyingIt_ThenItIsNotExtractable(string? mediaType)
        {
            Assert.Multiple(() =>
            {
                Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);
                Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.False);
            });
        }
    }
}
