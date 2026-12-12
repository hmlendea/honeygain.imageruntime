using System;
using System.Linq;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.ArchitectureTests
{
    /// <summary>
    /// Verifies the package dependencies and networking boundaries of the library.
    /// </summary>
    [TestFixture]
    public sealed class NuGetUsageConventionTests
    {
        [Test]
        public void GivenProductionProject_WhenCheckingNetworking_ThenTheNuciApiClientIsReferenced()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGain.ImageRuntime/HoneyGain.ImageRuntime.csproj");

            Assert.That(
                project.Contains("NuciAPI.Client", StringComparison.Ordinal),
                Is.True,
                "The library must depend on NuciAPI.Client for orchestrator requests.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingHttpClients_ThenTheyAreInjected()
        {
            string[] createdClients = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains("new HttpClient(", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                createdClients,
                Is.Empty,
                "HttpClient instances must be supplied by the host, not created by the library.");
        }

        [Test]
        public void GivenProductionProject_WhenCheckingPackages_ThenNoRawHttpLibraryIsReferenced()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGain.ImageRuntime/HoneyGain.ImageRuntime.csproj");

            string[] forbidden = ["System.Net.Http.Json", "RestSharp", "Flurl"];

            Assert.That(
                forbidden.Where(project.Contains).ToArray(),
                Is.Empty,
                "Raw HTTP libraries must not bypass the supported client abstractions.");
        }
    }
}
