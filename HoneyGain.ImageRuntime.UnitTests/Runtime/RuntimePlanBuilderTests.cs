using System;
using System.Collections.Generic;
using System.IO;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Processes;
using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the plan that starts the extracted image.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlanBuilderTests
    {
        private static string CreateImageDirectory()
        {
            string imageDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string appDirectory = Path.Combine(imageDirectory, "rootfs", "app");
            string libraryDirectory = Path.Combine(imageDirectory, "rootfs", "lib");

            Directory.CreateDirectory(appDirectory);
            Directory.CreateDirectory(libraryDirectory);
            File.WriteAllText(Path.Combine(appDirectory, "honeygain"), "binary");

            return imageDirectory;
        }

        [Test]
        public void GivenAnExtractedImage_WhenBuildingThePlan_ThenThePlanPointsAtTheRuntimeRoot()
        {
            string imageDirectory = CreateImageDirectory();

            try
            {
                RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(imageDirectory);

                Assert.Multiple(() =>
                {
                    Assert.That(plan.RuntimeRoot, Does.EndWith("rootfs"));
                    Assert.That(plan.Arguments, Is.Empty);
                    Assert.That(plan.EnvironmentVariables, Is.Empty);
                });
            }
            finally
            {
                Directory.Delete(imageDirectory, true);
            }
        }

        [Test]
        public void GivenAnImageWithoutAnEntrypoint_WhenBuildingThePlan_ThenAnInvalidOperationExceptionIsThrown()
        {
            string missingImageDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

            Assert.That(
                () => RuntimePlanBuilder.Build(missingImageDirectory),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenSettings_WhenApplyingTheCredentials_ThenTheContainerArgumentsAndEnvironmentAreAdded()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(
                plan,
                new ImageRuntimeSettings
                {
                    DeviceName = "honey-gain-box",
                    OrchestratorApiKey = "Test1234!",
                    OrchestratorUrl = "https://test.url.com",
                    EmailAddress = "test@example.com",
                    Password = "Parola123!"
                });

            Assert.Multiple(() =>
            {
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
                Assert.That(plan.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(plan.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));

                Assert.That(plan.Arguments, Is.EqualTo(new[]
                {
                    "-tou-accept",
                    "-email",
                    "test@example.com",
                    "-pass",
                    "Parola123!",
                    "-device",
                    "honey-gain-box"
                }));
            });
        }

        [Test]
        public void GivenAPlan_WhenBuildingTheProcessRequest_ThenTheEntrypointAndLibraryPathAreSet()
        {
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = Path.Combine(Path.GetTempPath(), "rootfs")
            };

            RuntimePlanBuilder.ApplyCredentials(
                plan,
                new ImageRuntimeSettings
                {
                    DeviceName = "honey-gain-box",
                    OrchestratorApiKey = "Test1234!",
                    OrchestratorUrl = "https://test.url.com",
                    EmailAddress = "test@example.com",
                    Password = "Parola123!"
                });

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);
            List<string> arguments = new(request.Arguments);

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Does.EndWith(Path.Combine("app", "honeygain")));
                Assert.That(request.WorkingDirectory, Does.EndWith("app"));
                Assert.That(arguments, Does.Contain("-device"));
                Assert.That(arguments[^1], Is.EqualTo("honey-gain-box"));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Does.EndWith("lib"));
                Assert.That(request.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenNameServers_WhenWritingTheResolverConfig_ThenTheyAreRecordedInTheRuntimeRoot()
        {
            string runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));

            try
            {
                RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, ["192.0.2.1", "198.51.100.1"]);

                string content = File.ReadAllText(Path.Combine(runtimeRoot, "etc", "resolv.conf"));

                Assert.Multiple(() =>
                {
                    Assert.That(content, Does.Contain("nameserver 192.0.2.1"));
                    Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
                });
            }
            finally
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        public void GivenARuntimeRootWithoutAnEtcDirectory_WhenWritingTheResolverConfig_ThenNothingIsWritten()
        {
            string runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(runtimeRoot);

            try
            {
                RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, ["1.1.1.1"]);

                Assert.That(File.Exists(Path.Combine(runtimeRoot, "etc", "resolv.conf")), Is.False);
            }
            finally
            {
                Directory.Delete(runtimeRoot, true);
            }
        }
    }
}
