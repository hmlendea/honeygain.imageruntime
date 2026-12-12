using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

using HoneyGain.ImageRuntime.Processes;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Processes
{
    /// <summary>
    /// Exercises the diagnostics process wrapper against real operating-system processes.
    /// </summary>
    [TestFixture]
    public sealed class SystemProcessIntegrationTests
    {
        [Test]
        public void GivenAProcessThatExitsImmediately_WhenWaitingForTermination_ThenTheExitCodeIsReported()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("The scripted shell process requires a POSIX host.");
            }

            using Process process = StartShell("exit 42");
            using SystemProcess launchedProcess = new(process);

            bool terminated = launchedProcess.WaitForTermination(TimeSpan.FromSeconds(20));

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.True);
                Assert.That(launchedProcess.HasTerminated, Is.True);
                Assert.That(launchedProcess.ExitCode, Is.EqualTo(42));
            });
        }

        [Test]
        public void GivenAProcessThatWritesToTheStandardOutput_WhenAwaitingItsOutput_ThenTheLinesAreForwarded()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("The scripted shell process requires a POSIX host.");
            }

            using Process process = StartShell("echo image output");
            using SystemProcess launchedProcess = new(process);

            List<string> lines = [];
            using ManualResetEventSlim received = new(false);

            launchedProcess.OutputLineProduced += (sender, line) =>
            {
                lines.Add(line.Text);
                received.Set();
            };

            process.BeginOutputReadLine();
            launchedProcess.WaitForTermination(TimeSpan.FromSeconds(20));
            received.Wait(TimeSpan.FromSeconds(20));

            Assert.That(lines, Does.Contain("image output"));
        }

        [Test]
        public void GivenALongRunningProcess_WhenTerminating_ThenTheProcessStops()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("The scripted shell process requires a POSIX host.");
            }

            using Process process = StartShell("sleep 30");
            using SystemProcess launchedProcess = new(process);

            Assert.That(launchedProcess.HasTerminated, Is.False);

            launchedProcess.Terminate();

            Assert.That(launchedProcess.WaitForTermination(TimeSpan.FromSeconds(20)), Is.True);
        }

        [Test]
        public void GivenAProcessThatHasAlreadyExited_WhenTerminating_ThenNothingIsThrown()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("The scripted shell process requires a POSIX host.");
            }

            using Process process = StartShell("exit 0");
            using SystemProcess launchedProcess = new(process);

            launchedProcess.WaitForTermination(TimeSpan.FromSeconds(20));

            Assert.That(launchedProcess.Terminate, Throws.Nothing);
        }

        [Test]
        public void GivenADisposedProcess_WhenDisposingAgain_ThenTheCallIsIdempotent()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("The scripted shell process requires a POSIX host.");
            }

            Process process = StartShell("exit 0");
            SystemProcess launchedProcess = new(process);

            launchedProcess.Dispose();

            Assert.That(launchedProcess.Dispose, Throws.Nothing);
        }

        [Test]
        public void GivenAnUnstartedProcess_WhenInspectingIt_ThenTheTerminationIsReportedAndTheExitCodeIsUnknown()
        {
            using Process process = new();
            using SystemProcess launchedProcess = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(launchedProcess.HasTerminated, Is.True);
                Assert.That(launchedProcess.ExitCode, Is.EqualTo(int.MinValue));
            });
        }

        [Test]
        public void GivenAnUnstartedProcess_WhenWaitingForTermination_ThenTrueIsReported()
        {
            using Process process = new();
            using SystemProcess launchedProcess = new(process);

            Assert.That(launchedProcess.WaitForTermination(TimeSpan.FromMilliseconds(1)), Is.True);
        }

        [Test]
        public void GivenAbsentProcess_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(() => new SystemProcess(null!), Throws.ArgumentNullException);

        private static Process StartShell(string script)
        {
            Process process = new()
            {
                StartInfo = new ProcessStartInfo("/bin/sh")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.StartInfo.ArgumentList.Add("-c");
            process.StartInfo.ArgumentList.Add(script);
            process.Start();

            return process;
        }
    }
}
