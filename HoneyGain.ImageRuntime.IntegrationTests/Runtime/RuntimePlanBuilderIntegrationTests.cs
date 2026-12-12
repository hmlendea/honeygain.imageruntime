using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Processes;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises the runtime launch plan against real extracted image directories.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlanBuilderIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;

        [SetUp]
        public void SetUp() => directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnImageWithABundledLoader_WhenBuildingTheProcessRequest_ThenTheLoaderStartsTheEntryPoint()
        {
            string runtimeRoot = CreateImageDirectory();
            string loaderPath = Path.Combine(runtimeRoot, "lib", "ld-linux-aarch64.so.1");
            Directory.CreateDirectory(Path.GetDirectoryName(loaderPath)!);
            File.WriteAllText(loaderPath, "loader");
            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.EqualTo(loaderPath));
                Assert.That(request.Arguments[0], Is.EqualTo(Path.Combine(runtimeRoot, "app", "honeygain")));
                Assert.That(request.Arguments, Does.Contain("-tou-accept"));
            });
        }

        [Test]
        public void GivenExistingLibraryDirectories_WhenBuildingTheProcessRequest_ThenTheLibraryPathListsThemInOrder()
        {
            string runtimeRoot = CreateImageDirectory();
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "lib"));
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "usr", "lib"));
            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            string libraryPath = request.EnvironmentVariables[RuntimeEnvironmentVariables.LibraryPath];

            Assert.Multiple(() =>
            {
                Assert.That(libraryPath, Does.Contain(Path.Combine(runtimeRoot, "lib")));
                Assert.That(libraryPath, Does.Contain(Path.Combine(runtimeRoot, "usr", "lib")));
                Assert.That(libraryPath, Does.EndWith(Path.Combine(runtimeRoot, "lib")));
            });
        }

        [Test]
        public void GivenAnImageWithoutLibraryDirectories_WhenBuildingTheProcessRequest_ThenTheLibraryPathStillNamesTheLibFolder()
        {
            string runtimeRoot = CreateImageDirectory();
            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            Assert.That(
                request.EnvironmentVariables[RuntimeEnvironmentVariables.LibraryPath],
                Does.EndWith(Path.Combine(runtimeRoot, "lib")));
        }

        [Test]
        public void GivenNoNameServers_WhenWritingResolverConfig_ThenTheFileIsEmpty()
        {
            string runtimeRoot = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, []);

            string content = File.ReadAllText(Path.Combine(runtimeRoot, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content.Trim(), Is.Empty);
                Assert.That(content, Does.EndWith(Environment.NewLine));
            });
        }

        [Test]
        public void GivenSeveralNameServers_WhenWritingResolverConfigTwice_ThenTheSecondWriteReplacesTheFirst()
        {
            string runtimeRoot = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, ["192.0.2.1"]);
            RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, ["198.51.100.1"]);

            string content = File.ReadAllText(Path.Combine(runtimeRoot, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
                Assert.That(content, Does.Not.Contain("192.0.2.1"));
            });
        }

        [Test]
        public void GivenAnAbsentRuntimeRoot_WhenBuildingTheProcessRequest_ThenAnArgumentExceptionIsThrown()
        {
            RuntimeLaunchPlan plan = new();

            Assert.That(() => RuntimePlanBuilder.BuildProcessRequest(plan), Throws.ArgumentException);
        }

        [Test]
        public void GivenAbsentArguments_WhenBuildingTheProcessRequest_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(() => RuntimePlanBuilder.BuildProcessRequest(null!), Throws.ArgumentNullException);

        [Test]
        public void GivenAbsentNameServers_WhenWritingResolverConfig_ThenAnArgumentNullExceptionIsThrown()
        {
            string runtimeRoot = directory.Combine("rootfs");
            Directory.CreateDirectory(runtimeRoot);

            Assert.That(() => RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, null!), Throws.ArgumentNullException);
        }

        [Test]
        public void GivenAnEmptyRuntimeRoot_WhenWritingResolverConfig_ThenAnArgumentExceptionIsThrown()
            => Assert.That(() => RuntimePlanBuilder.WriteResolverConfig("  ", []), Throws.ArgumentException);

        [Test]
        public void GivenAbsentDependencies_WhenApplyingCredentials_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => RuntimePlanBuilder.ApplyCredentials(null!, ValidSettings), Throws.ArgumentNullException);
                Assert.That(() => RuntimePlanBuilder.ApplyCredentials(new RuntimeLaunchPlan(), null!), Throws.ArgumentNullException);
            });
        }

        private string CreateImageDirectory()
        {
            string imageDirectory = directory.Combine("image");
            string runtimeRoot = ImageRuntimePaths.GetRuntimeRoot(imageDirectory);
            string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");

            return runtimeRoot;
        }
    }
}
