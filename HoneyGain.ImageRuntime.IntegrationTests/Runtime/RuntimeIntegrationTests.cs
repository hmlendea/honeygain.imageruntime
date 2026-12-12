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
    /// Exercises the runtime plan and the native Linux process-launch boundary.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;
        private RecordingImageRuntimeLog log = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            log = new RecordingImageRuntimeLog();
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnExtractedEntrypoint_WhenBuildingThePlan_ThenThePlanUsesTheRuntimeRoot()
        {
            string imageDirectory = CreateImageDirectory();

            RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(imageDirectory);

            Assert.Multiple(() =>
            {
                Assert.That(plan.RuntimeRoot, Is.EqualTo(ImageRuntimePaths.GetRuntimeRoot(imageDirectory)));
                Assert.That(plan.Arguments, Is.Empty);
                Assert.That(plan.EnvironmentVariables, Is.Empty);
            });
        }

        [Test]
        public void GivenAnImageWithoutAnEntrypoint_WhenBuildingThePlan_ThenAnInvalidOperationExceptionIsThrown()
        {
            string imageDirectory = directory.Combine("missing");
            Directory.CreateDirectory(imageDirectory);

            Assert.That(
                () => RuntimePlanBuilder.Build(imageDirectory),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenCredentials_WhenApplyingThem_ThenArgumentsAndEnvironmentVariablesAreConsistent()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Is.EqualTo([
                    "-tou-accept",
                    "-email",
                    "test@example.com",
                    "-pass",
                    "Parola123!",
                    "-device",
                    "honey-gain-box"]));
                Assert.That(plan.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(plan.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenAPlanWithArguments_WhenBuildingTheProcessRequest_ThenTheEntrypointAndLibraryPathArePresent()
        {
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            ProcessLaunchRequest request = RuntimePlanBuilder.BuildProcessRequest(plan);

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Does.EndWith(Path.Combine("app", "honeygain")));
                Assert.That(request.WorkingDirectory, Does.EndWith("app"));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Does.EndWith("lib"));
                Assert.That(request.Arguments[^1], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenAPlanWithoutAnEtcDirectory_WhenWritingResolverConfig_ThenNoFileIsCreated()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(root);

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1"]);

            Assert.That(File.Exists(Path.Combine(root, "etc", "resolv.conf")), Is.False);
        }

        [Test]
        public void GivenNameServers_WhenWritingResolverConfig_ThenTheFileContainsEveryServer()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(root, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1", "198.51.100.1"]);

            string content = File.ReadAllText(Path.Combine(root, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("nameserver 192.0.2.1"));
                Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
                Assert.That(content, Does.EndWith(Environment.NewLine));
            });
        }

        [Test]
        public void GivenANativeExecutor_WhenStarting_ThenTheProcessRequestContainsTheRuntimeEnvironment()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, log, new StubNameServerSource());
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Does.EndWith(Path.Combine("app", "honeygain")));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Does.EndWith("lib"));
                Assert.That(request.Arguments, Does.Contain("-device"));
                Assert.That(execution.IsRunning, Is.True);
            });

            execution.Dispose();
        }

        [Test]
        public void GivenANativeProcessOutputLine_WhenProduced_ThenTheLineIsLogged()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, log, new StubNameServerSource());
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));

            IRuntimeExecution execution = executor.Start(plan);
            launcher.LastProcess!.EmitOutput("runtime output");

            Assert.That(log.Entries.Any(entry => entry.Message == "runtime output"), Is.True);
            execution.Dispose();
        }

        [Test]
        public void GivenAProcessThatTerminatesDuringStartup_WhenWaiting_ThenTheTerminationIsReported()
        {
            RecordingProcessLauncher launcher = new(true, 613);
            RecordingLaunchedProcess process = (RecordingLaunchedProcess)launcher.Start(new ProcessLaunchRequest());

            bool terminated = process.WaitForTermination(TimeSpan.FromSeconds(20));

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.True);
                Assert.That(process.LastTimeout, Is.EqualTo(TimeSpan.FromSeconds(20)));
            });
        }

        [Test]
        public void GivenAProcessThatDoesNotTerminateDuringStartup_WhenWaiting_ThenFalseIsReturned()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            RecordingLaunchedProcess process = (RecordingLaunchedProcess)launcher.Start(new ProcessLaunchRequest());

            Assert.That(process.WaitForTermination(TimeSpan.FromMilliseconds(1)), Is.False);
        }

        [Test]
        public void GivenAnExecution_WhenStopped_ThenTheProcessReceivesTerminationAndDisposal()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, log, new StubNameServerSource());
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));

            IRuntimeExecution execution = executor.Start(plan);
            execution.Stop();
            execution.Dispose();

            Assert.Multiple(() =>
            {
                Assert.That(launcher.LastProcess!.IsTerminationRequested, Is.True);
                Assert.That(launcher.LastProcess.IsDisposed, Is.True);
            });
        }

        private string CreateImageDirectory()
        {
            string imageDirectory = directory.Combine("image");
            string entrypoint = Path.Combine(ImageRuntimePaths.GetRuntimeRoot(imageDirectory), "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");

            return imageDirectory;
        }
    }
}
