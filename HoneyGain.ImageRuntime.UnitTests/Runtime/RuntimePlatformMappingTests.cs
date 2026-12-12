using System;

using HoneyGain.ImageRuntime.Runtime;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the mapping between processor architectures and registry architectures.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlatformMappingTests
    {
        [TestCase("arm64-v8a", ExpectedResult = "arm64")]
        [TestCase("ARM64-V8A", ExpectedResult = "arm64")]
        [TestCase("  aarch64  ", ExpectedResult = "arm64")]
        [TestCase("armeabi-v7a", ExpectedResult = "arm")]
        [TestCase("armv7l", ExpectedResult = "arm")]
        [TestCase("ARM", ExpectedResult = "arm")]
        [TestCase("amd64", ExpectedResult = "amd64")]
        [TestCase("X86_64", ExpectedResult = "amd64")]
        public string GivenAProcessorArchitecture_WhenMappingIt_ThenTheRegistryArchitectureResults(string architecture)
            => RuntimePlatform.FromArchitecture(architecture).Architecture;

        [TestCase("arm64")]
        [TestCase("arm")]
        [TestCase("amd64")]
        public void GivenARegistryArchitecture_WhenLabellingIt_ThenTheLinuxPrefixIsApplied(string architecture)
            => Assert.That(
                RuntimePlatform.FromArchitecture(architecture).CreateLabel(),
                Is.EqualTo(string.Concat("linux-", architecture)));

        [TestCase("mips")]
        [TestCase("riscv64")]
        [TestCase("ia64")]
        public void GivenAnUnsupportedArchitecture_WhenMappingIt_ThenAnArgumentOutOfRangeExceptionIsThrown(string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankArchitecture_WhenMappingIt_ThenAnArgumentExceptionIsThrown(string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.ArgumentException);

        [Test]
        public void GivenAbsentArchitecture_WhenMappingIt_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(null!),
                Throws.ArgumentNullException);
    }
}