using System;

using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises processor architecture normalisation through the runtime platform boundary.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlatformIntegrationTests
    {
        [TestCase("arm64", "arm64", "linux-arm64")]
        [TestCase("ARM64-V8A", "arm64", "linux-arm64")]
        [TestCase("aarch64", "arm64", "linux-arm64")]
        [TestCase("arm", "arm", "linux-arm")]
        [TestCase("armeabi-v7a", "arm", "linux-arm")]
        [TestCase("armv7l", "arm", "linux-arm")]
        [TestCase("x86_64", "amd64", "linux-amd64")]
        [TestCase("amd64", "amd64", "linux-amd64")]
        public void GivenASupportedArchitecture_WhenCreatingThePlatform_ThenTheCanonicalPlatformIsReturned(
            string architecture,
            string expectedArchitecture,
            string expectedLabel)
        {
            RuntimePlatform platform = RuntimePlatform.FromArchitecture(architecture);

            Assert.Multiple(() =>
            {
                Assert.That(platform.Architecture, Is.EqualTo(expectedArchitecture));
                Assert.That(platform.CreateLabel(), Is.EqualTo(expectedLabel));
            });
        }

        [Test]
        public void GivenArchitectureWhitespace_WhenCreatingThePlatform_ThenWhitespaceIsIgnored()
        {
            RuntimePlatform platform = RuntimePlatform.FromArchitecture("  arm64  ");

            Assert.That(platform.Architecture, Is.EqualTo("arm64"));
        }

        [Test]
        public void GivenAnUnsupportedArchitecture_WhenCreatingThePlatform_ThenAnArgumentOutOfRangeExceptionIsThrown()
            => Assert.That(
                () => RuntimePlatform.FromArchitecture("mips64"),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyArchitecture_WhenCreatingThePlatform_ThenAnArgumentExceptionIsThrown(string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.ArgumentException);
    }
}
