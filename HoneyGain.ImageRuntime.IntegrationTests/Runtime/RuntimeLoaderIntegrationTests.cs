using System;
using System.IO;
using System.Linq;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises runtime loader discovery against extracted image directories.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeLoaderIntegrationTests
    {
        private TemporaryDirectory directory = null!;

        [SetUp]
        public void SetUp() => directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => directory.Dispose();

        [TestCase("lib64/ld-linux-x86-64.so.2")]
        [TestCase("lib/ld-linux-aarch64.so.1")]
        [TestCase("lib/aarch64-linux-gnu/ld-linux-aarch64.so.1")]
        public void GivenAKnownLoaderPath_WhenFindingTheLoader_ThenTheAbsolutePathIsReturned(string relativePath)
        {
            string loaderPath = directory.Combine(relativePath.Split('/'));
            Directory.CreateDirectory(Path.GetDirectoryName(loaderPath)!);
            File.WriteAllText(loaderPath, "loader");

            Assert.That(RuntimeLoaderResolver.FindLoader(directory.Path), Is.EqualTo(loaderPath));
        }

        [Test]
        public void GivenSeveralLoaderPaths_WhenFindingTheLoader_ThenTheCanonicalPathWins()
        {
            string firstPath = directory.Combine("lib64", "ld-linux-x86-64.so.2");
            string secondPath = directory.Combine("lib", "ld-linux-aarch64.so.1");
            Directory.CreateDirectory(Path.GetDirectoryName(firstPath)!);
            Directory.CreateDirectory(Path.GetDirectoryName(secondPath)!);
            File.WriteAllText(firstPath, "loader");
            File.WriteAllText(secondPath, "loader");

            Assert.That(RuntimeLoaderResolver.FindLoader(directory.Path), Is.EqualTo(firstPath));
        }

        [Test]
        public void GivenNoLoader_WhenFindingTheLoader_ThenNullIsReturned()
            => Assert.That(RuntimeLoaderResolver.FindLoader(directory.Path), Is.Null);

        [Test]
        public void GivenExistingLibraryDirectories_WhenListingLibraries_ThenTheyAreReturnedInSearchOrder()
        {
            string firstDirectory = directory.Combine("lib");
            string secondDirectory = directory.Combine("usr", "lib");
            Directory.CreateDirectory(firstDirectory);
            Directory.CreateDirectory(secondDirectory);

            Assert.That(
                RuntimeLoaderResolver.GetLibraryDirectories(directory.Path),
                Is.EqualTo(new[] { firstDirectory, secondDirectory }));
        }

        [Test]
        public void GivenDuplicateLibraryDirectories_WhenListingLibraries_ThenEachPathIsReturnedOnce()
        {
            Directory.CreateDirectory(directory.Combine("lib"));
            Directory.CreateDirectory(directory.Combine("lib64"));

            string[] libraries = RuntimeLoaderResolver.GetLibraryDirectories(directory.Path).ToArray();

            Assert.Multiple(() =>
            {
                Assert.That(libraries, Has.Length.EqualTo(2));
                Assert.That(libraries.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(2));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyRuntimeRoot_WhenFindingTheLoader_ThenAnArgumentExceptionIsThrown(string runtimeRoot)
            => Assert.That(() => RuntimeLoaderResolver.FindLoader(runtimeRoot), Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyRuntimeRoot_WhenListingLibraries_ThenAnArgumentExceptionIsThrown(string runtimeRoot)
            => Assert.That(() => RuntimeLoaderResolver.GetLibraryDirectories(runtimeRoot), Throws.ArgumentException);
    }
}
