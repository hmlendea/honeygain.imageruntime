using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Processes;
using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the resolution of the dynamic loader and the library directories of an extracted image.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeLoaderResolverTests
    {
        private string runtimeRoot = null!;

        [SetUp]
        public void SetUp()
        {
            runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(runtimeRoot);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(runtimeRoot, true);

        [Test]
        public void GivenAnImageWithoutALoader_WhenFindingTheLoader_ThenNullIsReturned()
            => Assert.That(RuntimeLoaderResolver.FindLoader(runtimeRoot), Is.Null);

        [Test]
        public void GivenAnImageWithAnArm64Loader_WhenFindingTheLoader_ThenTheLoaderPathIsReturned()
        {
            string loaderDirectory = Path.Combine(runtimeRoot, "lib");
            Directory.CreateDirectory(loaderDirectory);
            string loader = Path.Combine(loaderDirectory, "ld-linux-aarch64.so.1");
            File.WriteAllText(loader, "loader");

            Assert.That(RuntimeLoaderResolver.FindLoader(runtimeRoot), Is.EqualTo(loader));
        }

        [Test]
        public void GivenAnImageWithAnX64Loader_WhenFindingTheLoader_ThenTheLoaderPathIsReturned()
        {
            string loaderDirectory = Path.Combine(runtimeRoot, "lib64");
            Directory.CreateDirectory(loaderDirectory);
            string loader = Path.Combine(loaderDirectory, "ld-linux-x86-64.so.2");
            File.WriteAllText(loader, "loader");

            Assert.That(RuntimeLoaderResolver.FindLoader(runtimeRoot), Is.EqualTo(loader));
        }

        [Test]
        public void GivenAnEmptyRuntimeRoot_WhenListingTheLibraryDirectories_ThenTheResultIsEmpty()
            => Assert.That(RuntimeLoaderResolver.GetLibraryDirectories(runtimeRoot), Is.Empty);

        [Test]
        public void GivenAnImageWithSeveralLibraryDirectories_WhenListingThem_ThenLibraryDirectoriesAreOrdered()
        {
            string multiarchDirectory = Path.Combine(runtimeRoot, "lib", "aarch64-linux-gnu");
            string plainDirectory = Path.Combine(runtimeRoot, "lib");

            Directory.CreateDirectory(multiarchDirectory);
            Directory.CreateDirectory(plainDirectory);

            List<string> directories = new(RuntimeLoaderResolver.GetLibraryDirectories(runtimeRoot));

            Assert.Multiple(() =>
            {
                Assert.That(directories, Does.Contain(plainDirectory));
                Assert.That(directories, Does.Contain(multiarchDirectory));
                Assert.That(directories.Count, Is.EqualTo(2));
            });
        }

        [Test]
        public void GivenAnImageWithALoader_WhenBuildingTheProcessRequest_ThenTheLoaderStartsTheEntrypoint()
        {
            string loaderDirectory = Path.Combine(runtimeRoot, "lib");
            string appDirectory = Path.Combine(runtimeRoot, "app");

            Directory.CreateDirectory(loaderDirectory);
            Directory.CreateDirectory(appDirectory);

            string loader = Path.Combine(loaderDirectory, "ld-linux-aarch64.so.1");
            string entrypoint = Path.Combine(appDirectory, "honeygain");
            File.WriteAllText(loader, "loader");
            File.WriteAllText(entrypoint, "binary");

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(new RuntimeLaunchPlan
            {
                RuntimeRoot = runtimeRoot
            });

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.EqualTo(loader));
                Assert.That(request.Arguments[0], Is.EqualTo(entrypoint));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Does.StartWith(loaderDirectory));
            });
        }

        [Test]
        public void GivenAnImageWithoutALoader_WhenBuildingTheProcessRequest_ThenTheEntrypointIsStartedDirectly()
        {
            string appDirectory = Path.Combine(runtimeRoot, "app");
            Directory.CreateDirectory(appDirectory);

            string entrypoint = Path.Combine(appDirectory, "honeygain");
            File.WriteAllText(entrypoint, "binary");

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(new RuntimeLaunchPlan
            {
                RuntimeRoot = runtimeRoot
            });

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.EqualTo(entrypoint));
                Assert.That(request.Arguments, Is.Empty);
            });
        }

        [Test]
        public void GivenCredentials_WhenBuildingTheProcessRequest_ThenTheAccountArgumentsFollowTheEntrypoint()
        {
            string loaderDirectory = Path.Combine(runtimeRoot, "lib");
            string appDirectory = Path.Combine(runtimeRoot, "app");

            Directory.CreateDirectory(loaderDirectory);
            Directory.CreateDirectory(appDirectory);

            File.WriteAllText(Path.Combine(loaderDirectory, "ld-linux-aarch64.so.1"), "loader");
            File.WriteAllText(Path.Combine(appDirectory, "honeygain"), "binary");

            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };
            RuntimePlanBuilder.ApplyCredentials(plan, new ImageRuntimeSettings
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com",
                EmailAddress = "test@example.com",
                Password = "Parola123!"
            });

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            Assert.Multiple(() =>
            {
                Assert.That(request.Arguments[1], Is.EqualTo("-tou-accept"));
                Assert.That(request.Arguments[^1], Is.EqualTo("honey-gain-box"));
            });
        }
    }
}
