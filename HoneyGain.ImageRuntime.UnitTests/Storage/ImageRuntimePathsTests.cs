using System.IO;

using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Storage
{
    /// <summary>
    /// Verifies the directory layout of the image runtime.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimePathsTests
    {
        [Test]
        public void GivenAPlatformAndDigest_WhenBuildingTheImageDirectory_ThenBothAreEncodedInTheName()
        {
            string baseDirectory = Path.Combine(Path.GetTempPath(), "app");
            ImageRuntimePaths paths = new(baseDirectory);

            string directory = paths.GetImageDirectory(
                "linux-arm64",
                "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048");

            Assert.That(
                directory,
                Is.EqualTo(Path.Combine(
                    baseDirectory,
                    "images",
                    "linux-arm64-014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048")));
        }

        [Test]
        public void GivenADigest_WhenBuildingTheImageDirectoryName_ThenThePrefixIsReplaced()
            => Assert.That(
                ImageRuntimePaths.CreateImageDirectoryName("linux-amd64", "sha256:abcdef"),
                Is.EqualTo("linux-amd64-abcdef"));

        [Test]
        public void GivenAnImageDirectory_WhenResolvingTheRuntimeRoot_ThenItIsPlacedInsideTheImageDirectory()
        {
            string imageDirectory = Path.Combine(Path.GetTempPath(), "linux-arm64-abc");

            Assert.That(
                ImageRuntimePaths.GetRuntimeRoot(imageDirectory),
                Is.EqualTo(Path.Combine(imageDirectory, "rootfs")));
        }

        [Test]
        public void GivenAFreshBaseDirectory_WhenEnsuringTheDirectories_ThenTheImagesAndLogsDirectoriesExist()
        {
            string baseDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

            try
            {
                ImageRuntimePaths paths = new(baseDirectory);

                paths.EnsureCreated();

                Assert.Multiple(() =>
                {
                    Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
                    Assert.That(Directory.Exists(paths.LogsDirectory), Is.True);
                });
            }
            finally
            {
                if (Directory.Exists(baseDirectory))
                {
                    Directory.Delete(baseDirectory, true);
                }
            }
        }
    }
}