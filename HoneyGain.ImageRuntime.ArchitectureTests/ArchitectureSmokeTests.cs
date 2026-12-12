using System;
using System.IO;
using System.Linq;
using System.Reflection;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Registry;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Storage;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.ArchitectureTests
{
    /// <summary>
    /// Verifies the standalone library boundary and its principal public contracts.
    /// </summary>
    [TestFixture]
    public sealed class ArchitectureSmokeTests
    {
        [Test]
        public void GivenTheProductionAssembly_WhenLoaded_ThenItUsesTheExpectedRootNamespace()
            => Assert.That(
                typeof(ImageRuntimeSettings).Assembly.GetTypes()
                    .Where(type => type.Namespace is not null)
                    .Select(type => type.Namespace!)
                    .Distinct(StringComparer.Ordinal)
                    .All(namespaceName => namespaceName == "HoneyGain.ImageRuntime" ||
                        namespaceName.StartsWith("HoneyGain.ImageRuntime.", StringComparison.Ordinal)),
                Is.True);

        [Test]
        public void GivenTheProductionAssembly_WhenLoaded_ThenItDoesNotReferenceTestAssemblies()
            => Assert.That(
                typeof(ImageRuntimeSettings).Assembly.GetReferencedAssemblies()
                    .Select(reference => reference.Name ?? string.Empty)
                    .Where(name => name.Contains("Test", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("NUnit", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Moq", StringComparison.OrdinalIgnoreCase)),
                Is.Empty);

        [Test]
        public void GivenTheProductionAssembly_WhenInspected_ThenPublicInterfacesHaveImplementations()
        {
            Type[] interfaces = typeof(ImageRuntimeSettings).Assembly.GetTypes()
                .Where(type => type.IsInterface && type.IsPublic)
                .ToArray();
            Type[] implementations = typeof(ImageRuntimeSettings).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .ToArray();

            Assert.That(interfaces, Is.Not.Empty);
            Assert.That(
                interfaces.Where(contract => implementations.All(type => !contract.IsAssignableFrom(type))),
                Is.Empty);
        }

        [Test]
        public void GivenTheProductionAssembly_WhenInspected_ThenThePublicRuntimeContractsArePresent()
        {
            Assert.Multiple(() =>
            {
                Assert.That(typeof(IRegistryClient), Is.Not.Null);
                Assert.That(typeof(IImageExtractor), Is.Not.Null);
                Assert.That(typeof(IImageRuntimePaths), Is.Not.Null);
                Assert.That(typeof(IRuntimeExecutor), Is.Not.Null);
                Assert.That(typeof(IImageRuntimeLog), Is.Not.Null);
            });
        }

        [Test]
        public void GivenTheProductionAssembly_WhenInspected_ThenNoCustomExceptionTypesAreDeclared()
            => Assert.That(
                typeof(ImageRuntimeSettings).Assembly.GetTypes()
                    .Where(type => type.IsClass && type.Name.EndsWith("Exception", StringComparison.Ordinal)),
                Is.Empty);
    }
}
