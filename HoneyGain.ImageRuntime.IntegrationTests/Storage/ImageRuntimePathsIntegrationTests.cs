using System;
using System.IO;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises the directory layout against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimePathsIntegrationTests
    {
        private TemporaryDirectory directory = null!;

        [SetUp]
        public void SetUp() => directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenACompleteImage_WhenTheRuntimeRootExists_ThenTheLayoutIsStableAcrossInstances()
        {
            ImageRuntimePaths first = new(directory.Path);
            ImageRuntimePaths second = new(directory.Path);

            Assert.Multiple(() =>
            {
                Assert.That(second.ImagesDirectory, Is.EqualTo(first.ImagesDirectory));
                Assert.That(second.LogsDirectory, Is.EqualTo(first.LogsDirectory));
                Assert.That(second.CurrentImagePointerPath, Is.EqualTo(first.CurrentImagePointerPath));
            });
        }

        [Test]
        public void GivenAFreshDirectory_WhenEnsuring_ThenBothDirectoriesExist()
        {
            ImageRuntimePaths paths = new(directory.Path);

            paths.EnsureCreated();

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
                Assert.That(Directory.Exists(paths.LogsDirectory), Is.True);
            });
        }

        [Test]
        public void GivenAnExistingDirectory_WhenEnsuring_ThenTheCallIsIdempotent()
        {
            ImageRuntimePaths paths = new(directory.Path);

            paths.EnsureCreated();
            paths.EnsureCreated();

            Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
        }

        [Test]
        public void GivenACompleteImage_WhenBuildingTheImageDirectory_ThenTheLayoutBelongsToTheBaseDirectory()
        {
            ImageRuntimePaths paths = new(directory.Path);

            string imageDirectory = paths.GetImageDirectory("linux-arm64", "sha256:abcdef");

            Assert.Multiple(() =>
            {
                Assert.That(imageDirectory, Is.EqualTo(Path.Combine(paths.ImagesDirectory, "linux-arm64-abcdef")));
                Assert.That(
                    ImageRuntimePaths.GetRuntimeRoot(imageDirectory),
                    Is.EqualTo(Path.Combine(imageDirectory, "rootfs")));
            });
        }

        [TestCase("sha256:abcdef")]
        [TestCase("sha256:00112233445566778899aabbccddeeff")]
        public void GivenADigest_WhenBuildingTheImageDirectoryName_ThenThePrefixIsRemovedExactlyOnce(string digest)
        {
            string name = ImageRuntimePaths.CreateImageDirectoryName("linux-amd64", digest);

            Assert.Multiple(() =>
            {
                Assert.That(name, Does.Not.Contain(":"));
                Assert.That(name, Does.Not.Contain("sha256"));
                Assert.That(name, Does.StartWith("linux-amd64-"));
            });
        }

        [Test]
        public void GivenADigestWithoutAPrefix_WhenBuildingTheImageDirectoryName_ThenItIsRetained()
            => Assert.That(
                ImageRuntimePaths.CreateImageDirectoryName("linux-arm64", "abcdef"),
                Is.EqualTo("linux-arm64-abcdef"));

        [Test]
        public void GivenADigestThatRepeatsThePrefix_WhenBuildingTheImageDirectoryName_ThenEveryOccurrenceIsRemoved()
            => Assert.That(
                ImageRuntimePaths.CreateImageDirectoryName("linux-arm64", "sha256:sha256:abcdef"),
                Is.EqualTo("linux-arm64-abcdef"));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyPlatform_WhenBuildingTheImageDirectory_ThenAnArgumentExceptionIsThrown(string platform)
            => Assert.That(
                () => new ImageRuntimePaths(directory.Path).GetImageDirectory(platform, "sha256:abcdef"),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyDigest_WhenBuildingTheImageDirectory_ThenAnArgumentExceptionIsThrown(string digest)
            => Assert.That(
                () => new ImageRuntimePaths(directory.Path).GetImageDirectory("linux-arm64", digest),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyImageDirectory_WhenResolvingTheRuntimeRoot_ThenAnArgumentExceptionIsThrown(string imageDirectory)
            => Assert.That(
                () => ImageRuntimePaths.GetRuntimeRoot(imageDirectory),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyBaseDirectory_WhenConstructing_ThenAnArgumentExceptionIsThrown(string baseDirectory)
            => Assert.That(
                () => new ImageRuntimePaths(baseDirectory),
                Throws.ArgumentException);
    }
}