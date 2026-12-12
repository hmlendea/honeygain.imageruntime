using System;
using System.Collections.Generic;

using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Processes;
using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Processes
{
    /// <summary>
    /// Exercises the running-image wrapper that adapts a launched process to the runtime contract.
    /// </summary>
    [TestFixture]
    public sealed class LaunchedProcessExecutionIntegrationTests
    {
        [Test]
        public void GivenARunningProcess_WhenInspectingTheExecution_ThenItReportsRunningWithoutAnExitCode()
        {
            RecordingLaunchedProcess process = new(false, 0);
            using LaunchedProcessExecution execution = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsRunning, Is.True);
                Assert.That(execution.ExitCode, Is.EqualTo(0));
            });
        }

        [Test]
        public void GivenAProcessThatExited_WhenInspectingTheExecution_ThenItReportsTheExitCodeAndStopsRunning()
        {
            RecordingLaunchedProcess process = new(true, 42);
            using LaunchedProcessExecution execution = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsRunning, Is.False);
                Assert.That(execution.ExitCode, Is.EqualTo(42));
            });
        }

        [Test]
        public void GivenAProcessThatTerminatesDuringStartup_WhenWaitingForStartup_ThenTrueIsReturned()
        {
            RecordingLaunchedProcess process = new(true, 42);
            using LaunchedProcessExecution execution = new(process);

            bool terminated = execution.WaitForStartup(TimeSpan.FromMilliseconds(8));

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.True);
                Assert.That(process.LastTimeout, Is.EqualTo(TimeSpan.FromMilliseconds(8)));
            });
        }

        [Test]
        public void GivenAProcessThatKeepsRunning_WhenWaitingForStartup_ThenFalseIsReturned()
        {
            RecordingLaunchedProcess process = new(false, 0);
            using LaunchedProcessExecution execution = new(process);

            Assert.That(execution.WaitForStartup(TimeSpan.FromMilliseconds(1)), Is.False);
        }

        [Test]
        public void GivenAProcessOutputLine_WhenTheExecutionForwardsIt_ThenTheSubscriberReceivesIt()
        {
            RecordingLaunchedProcess process = new(false, 0);
            using LaunchedProcessExecution execution = new(process);

            List<ProcessOutputLine> lines = [];
            execution.OutputLineProduced += (sender, line) => lines.Add(line);

            process.EmitOutput("image output");

            Assert.Multiple(() =>
            {
                Assert.That(lines, Has.Count.EqualTo(1));
                Assert.That(lines[0].Text, Is.EqualTo("image output"));
            });
        }

        [Test]
        public void GivenAProcessOutputSubscriber_WhenItUnsubscribes_ThenItStopsReceivingLines()
        {
            RecordingLaunchedProcess process = new(false, 0);
            using LaunchedProcessExecution execution = new(process);

            List<ProcessOutputLine> lines = [];
            EventHandler<ProcessOutputLine> handler = (sender, line) => lines.Add(line);

            execution.OutputLineProduced += handler;
            execution.OutputLineProduced -= handler;
            process.EmitOutput("image output");

            Assert.That(lines, Is.Empty);
        }

        [Test]
        public void GivenARunningExecution_WhenStoppingIt_ThenTheProcessIsTerminatedAndTheSubscriberIsNotified()
        {
            RecordingLaunchedProcess process = new(false, 0);
            using LaunchedProcessExecution execution = new(process);

            int terminationCode = int.MinValue;
            execution.Terminated += (sender, exitCode) => terminationCode = exitCode;

            execution.Stop();

            Assert.Multiple(() =>
            {
                Assert.That(process.IsTerminationRequested, Is.True);
                Assert.That(terminationCode, Is.EqualTo(0));
            });
        }

        [Test]
        public void GivenARunningExecution_WhenDisposingIt_ThenTheProcessIsStoppedAndDisposed()
        {
            RecordingLaunchedProcess process = new(false, 0);

            using (LaunchedProcessExecution execution = new(process))
            {
                Assert.That(process.IsDisposed, Is.False);
            }

            Assert.Multiple(() =>
            {
                Assert.That(process.IsTerminationRequested, Is.True);
                Assert.That(process.IsDisposed, Is.True);
            });
        }

        [Test]
        public void GivenAbsentProcess_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(() => new LaunchedProcessExecution(null!), Throws.ArgumentNullException);
    }
}
