using System;
using System.Formats.Tar;
using System.IO;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Storage;
using HoneyGain.ImageRuntime.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Storage
{
    /// <summary>
    /// Verifies the entry shapes, the Unix modes, and the bounds that the extractor accepts.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorEntryTests
    {
        private string runtimeRoot = string.Empty;

        [SetUp]
        public void SetUp()
            => runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(runtimeRoot))
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        [SupportedOSPlatform("linux")]
        public async Task GivenAnExecutableEntry_WhenExtracting_ThenTheExecutableModeIsApplied()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry(
                "app/honeygain",
                "#!/bin/sh\n",
                Mode: ExecutableMode));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            UnixFileMode mode = File.GetUnixFileMode(Path.Combine(runtimeRoot, "app", "honeygain"));

            Assert.That(mode & UnixFileMode.UserExecute, Is.EqualTo(UnixFileMode.UserExecute));
        }

        [Test]
        [SupportedOSPlatform("linux")]
        public async Task GivenARegularEntry_WhenExtracting_ThenTheExecutableBitIsNotSet()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/data", "content"));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            UnixFileMode mode = File.GetUnixFileMode(Path.Combine(runtimeRoot, "app", "data"));

            Assert.That(mode & UnixFileMode.UserExecute, Is.EqualTo(UnixFileMode.None));
        }

        [Test]
        public async Task GivenARelativeSymbolicLinkInsideTheRoot_WhenExtracting_ThenTheLinkIsCreated()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(
                new LayerEntry("app/honeygain", "binary"),
                new LayerEntry(
                    "app/honeygain-link",
                    string.Empty,
                    TarEntryType.SymbolicLink,
                    "honeygain"));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            FileInfo link = new(Path.Combine(runtimeRoot, "app", "honeygain-link"));

            Assert.Multiple(() =>
            {
                Assert.That(link.Exists, Is.True);
                Assert.That(link.LinkTarget, Is.EqualTo("honeygain"));
            });
        }

        [Test]
        public async Task GivenAnAbsoluteSymbolicLink_WhenExtracting_ThenTheAbsoluteTargetIsRetained()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry(
                "usr/bin/honeygain",
                string.Empty,
                TarEntryType.SymbolicLink,
                "/app/honeygain"));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            FileInfo link = new(Path.Combine(runtimeRoot, "usr", "bin", "honeygain"));

            Assert.That(link.LinkTarget, Is.EqualTo("/app/honeygain"));
        }

        [Test]
        public async Task GivenARelativeSymbolicLinkThatEscapesTheRoot_WhenExtracting_ThenTheLinkIsNotCreated()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry(
                "app/escape",
                string.Empty,
                TarEntryType.SymbolicLink,
                "../../outside"));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "escape")), Is.False);
        }

        [Test]
        public async Task GivenADirectoryEntry_WhenExtracting_ThenTheDirectoryIsCreated()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry(
                "app/nested/deep",
                string.Empty,
                TarEntryType.Directory));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(Directory.Exists(Path.Combine(runtimeRoot, "app", "nested", "deep")), Is.True);
        }

        [Test]
        public async Task GivenTwoEntries_WhenExtracting_ThenTheExtractedBytesAreSummed()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(
                new LayerEntry("a", "12345"),
                new LayerEntry("b", "6789"));

            ImageExtractor extractor = new(1048576, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(extracted, Is.EqualTo(9));
        }

        [Test]
        public async Task GivenAnEmptyLayer_WhenExtracting_ThenNothingIsExtracted()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer();

            ImageExtractor extractor = new(1048576, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(extracted, Is.Zero);
                Assert.That(Directory.EnumerateFileSystemEntries(runtimeRoot), Is.Empty);
            });
        }

        [Test]
        public async Task GivenAnEntryCountExactlyAtTheLimit_WhenExtracting_ThenTheLayerIsAccepted()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(
                new LayerEntry("a", "1"),
                new LayerEntry("b", "2"));

            ImageExtractor extractor = new(1048576, 2);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(extracted, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenASizeExactlyAtTheLimit_WhenExtracting_ThenTheLayerIsAccepted()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("a", new string('x', 16)));

            ImageExtractor extractor = new(16, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(extracted, Is.EqualTo(16));
        }

        [Test]
        public async Task GivenARepeatedExtraction_WhenTheSamePathIsUnpackedTwice_ThenTheFileIsReplaced()
        {
            byte[] first = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "first"));
            byte[] second = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "second"));

            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(
                new MemoryStream(first),
                first.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            await extractor.ExtractLayerAsync(
                new MemoryStream(second),
                second.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(
                File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")),
                Is.EqualTo("second"));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task GivenANonPositiveCompressedSize_WhenExtracting_ThenTheRatioCheckIsSkipped(long compressedSize)
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "binary"));

            ImageExtractor extractor = new(1048576, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(extracted, Is.EqualTo(6));
        }

        [Test]
        public void GivenAnEmptyRuntimeRoot_WhenExtracting_ThenAnArgumentExceptionIsThrown()
        {
            ImageExtractor extractor = new(1048576, 1000);
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("a", "1"));

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    "  ",
                    CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenAbsentStream_WhenExtracting_ThenAnArgumentNullExceptionIsThrown()
        {
            ImageExtractor extractor = new(1048576, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    null!,
                    1,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.ArgumentNullException);
        }

        [Test]
        public void GivenLimits_WhenFormattingTheExtractor_ThenBothLimitsAreReported()
        {
            ImageExtractor extractor = new(4096, 613);

            string description = extractor.ToString();

            Assert.Multiple(() =>
            {
                Assert.That(description, Does.Contain("4096"));
                Assert.That(description, Does.Contain("613"));
            });
        }

        private static UnixFileMode ExecutableMode
            => UnixFileMode.UserRead |
                UnixFileMode.UserWrite |
                UnixFileMode.UserExecute |
                UnixFileMode.GroupRead |
                UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead |
                UnixFileMode.OtherExecute;
    }
}