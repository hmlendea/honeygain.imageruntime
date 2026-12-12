using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Processes;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the native runtime executor and the execution wrapper around a launched process.
    /// </summary>
    [TestFixture]
    public sealed class NativeRuntimeExecutorTests
    {
        private string runtimeRoot = string.Empty;

        [SetUp]
        public void SetUp()
        {
            runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(runtimeRoot))
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            RecordingImageRuntimeLog log = new();

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new NativeRuntimeExecutor(null!, log, new StubNameServerSource()),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new NativeRuntimeExecutor(launcher, null!, new StubNameServerSource()),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new NativeRuntimeExecutor(launcher, log, null!),
                    Throws.ArgumentNullException);
            });
        }

        [Test]
        public void GivenAPlan_WhenStarting_ThenTheEntryPointAndWorkingDirectoryAreRequested()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, new RecordingImageRuntimeLog(), new StubNameServerSource());

            executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot }).Dispose();

            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Does.EndWith(Path.Combine("app", "honeygain")));
                Assert.That(request.WorkingDirectory, Does.EndWith("app"));
                Assert.That(request.EnvironmentVariables, Contains.Key("LD_LIBRARY_PATH"));
            });
        }

        [Test]
        public void GivenARunningProcess_WhenWaitingForStartup_ThenFalseIsReturned()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, new RecordingImageRuntimeLog(), new StubNameServerSource());

            IRuntimeExecution execution = executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot });

            try
            {
                Assert.Multiple(() =>
                {
                    Assert.That(execution.IsRunning, Is.True);
                    Assert.That(execution.WaitForStartup(TimeSpan.FromMilliseconds(1)), Is.False);
                });
            }
            finally
            {
                execution.Dispose();
            }
        }

        [Test]
        public void GivenAProcessThatExitsDuringStartup_WhenWaiting_ThenTheTerminationIsReported()
        {
            RecordingProcessLauncher launcher = new(true, 613);
            NativeRuntimeExecutor executor = new(launcher, new RecordingImageRuntimeLog(), new StubNameServerSource());

            IRuntimeExecution execution = executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot });

            try
            {
                Assert.Multiple(() =>
                {
                    Assert.That(execution.WaitForStartup(TimeSpan.FromMilliseconds(1)), Is.True);
                    Assert.That(execution.ExitCode, Is.EqualTo(613));
                });
            }
            finally
            {
                execution.Dispose();
            }
        }

        [Test]
        public void GivenAProcessOutputLine_WhenProduced_ThenItIsForwardedToTheLog()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            RecordingImageRuntimeLog log = new();
            NativeRuntimeExecutor executor = new(launcher, log, new StubNameServerSource());

            IRuntimeExecution execution = executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot });

            try
            {
                launcher.LastProcess!.EmitOutput("runtime output");

                Assert.That(log.Messages, Has.Some.EqualTo("runtime output"));
            }
            finally
            {
                execution.Dispose();
            }
        }

        [Test]
        public void GivenAProcessLauncher_WhenStarting_ThenTheResolverConfigurationIsWritten()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            NativeRuntimeExecutor executor = new(launcher, new RecordingImageRuntimeLog(), new StubNameServerSource());

            executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot }).Dispose();

            string resolverPath = Path.Combine(runtimeRoot, "etc", "resolv.conf");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(resolverPath), Is.True);
                Assert.That(File.ReadAllText(resolverPath), Does.Contain("nameserver 192.0.2.1"));
            });
        }

        [Test]
        public void GivenAnExecutor_WhenInspecting_ThenItDescribesTheNativeEnvironment()
            => Assert.That(
                new NativeRuntimeExecutor(new RecordingProcessLauncher(false, 0), new RecordingImageRuntimeLog(), new StubNameServerSource()).Description,
                Does.Contain("Linux"));

        [Test]
        public void GivenAnExecution_WhenStopped_ThenTheProcessReceivesTermination()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            LaunchedProcessExecution execution = new(launcher.Start(new ProcessLaunchRequest()));

            execution.Stop();

            Assert.That(launcher.LastProcess!.IsTerminationRequested, Is.True);
        }

        [Test]
        public void GivenAnExecution_WhenDisposedTwice_ThenDisposalIsIdempotent()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            LaunchedProcessExecution execution = new(launcher.Start(new ProcessLaunchRequest()));

            execution.Dispose();
            execution.Dispose();

            Assert.That(launcher.LastProcess!.IsDisposed, Is.True);
        }

        [Test]
        public void GivenAnAbsentProcess_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new LaunchedProcessExecution(null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenAFailingProcessLaunch_WhenStarting_ThenTheFailurePropagates()
        {
            FailingProcessLauncher launcher = new(new HttpRequestException("cannot execute"));
            NativeRuntimeExecutor executor = new(launcher, new RecordingImageRuntimeLog(), new StubNameServerSource());

            Assert.That(
                () => executor.Start(new RuntimeLaunchPlan { RuntimeRoot = runtimeRoot }),
                Throws.TypeOf<HttpRequestException>());
        }
    }
}