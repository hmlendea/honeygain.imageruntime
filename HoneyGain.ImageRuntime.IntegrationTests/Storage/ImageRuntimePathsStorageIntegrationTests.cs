using System;
using System.IO;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises the configurable storage directory against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ImageRuntimePathsStorageIntegrationTests
    {
        private TemporaryDirectory directory = null!;

        [SetUp]
        public void SetUp() => directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenARelativeStorageDirectory_WhenResolvingTheLayout_ThenItIsRootedAtTheBaseDirectory()
        {
            ImageRuntimePaths paths = new(directory.Path, "storage");

            Assert.Multiple(() =>
            {
                Assert.That(paths.ImagesDirectory, Is.EqualTo(Path.Combine(directory.Path, "storage", "images")));
                Assert.That(paths.LogsDirectory, Is.EqualTo(Path.Combine(directory.Path, "storage", "logs")));
                Assert.That(
                    paths.CurrentImagePointerPath,
                    Is.EqualTo(Path.Combine(directory.Path, "storage", "images", "current-image")));
            });
        }

        [Test]
        public void GivenAnAbsoluteStorageDirectory_WhenResolvingTheLayout_ThenItOverridesTheBaseDirectory()
        {
            string storageDirectory = directory.Combine("elsewhere");

            ImageRuntimePaths paths = new(directory.Path, storageDirectory);

            Assert.That(paths.ImagesDirectory, Is.EqualTo(Path.Combine(storageDirectory, "images")));
        }

        [Test]
        public void GivenAWhitespaceStorageDirectory_WhenResolvingTheLayout_ThenTheBaseDirectoryIsUsed()
        {
            ImageRuntimePaths paths = new(directory.Path, "   ");

            Assert.That(paths.ImagesDirectory, Is.EqualTo(Path.Combine(directory.Path, "images")));
        }

        [Test]
        public void GivenACustomStorageDirectory_WhenEnsuring_ThenTheOverrideDirectoriesAreCreated()
        {
            ImageRuntimePaths paths = new(directory.Path, directory.Combine("storage"));

            paths.EnsureCreated();

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
                Assert.That(Directory.Exists(paths.LogsDirectory), Is.True);
            });
        }

        [Test]
        public void GivenAPlatformAndDigest_WhenNamingTheImage_ThenTheNameCarriesNoPathSeparators()
        {
            string name = ImageRuntimePaths.CreateImageDirectoryName("linux-arm64", "sha256:abcdef");

            Assert.Multiple(() =>
            {
                Assert.That(name, Does.Not.Contain("/"));
                Assert.That(name, Does.Not.Contain("\\"));
            });
        }
    }
}
