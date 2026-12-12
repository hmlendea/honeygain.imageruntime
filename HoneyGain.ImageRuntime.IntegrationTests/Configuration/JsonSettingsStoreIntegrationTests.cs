using System;
using System.IO;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises JSON settings persistence against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private ImageRuntimeSettings defaults = null!;
        private JsonSettingsStore store = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            defaults = CreateDefaults();
            store = new JsonSettingsStore(directory.Path, defaults);
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenNoSettingsFile_WhenLoading_ThenTheDefaultsAreReturnedAsACopy()
        {
            ImageRuntimeSettings loaded = store.Load();
            loaded.DeviceName = "changed-device";

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo("changed-device"));
                Assert.That(defaults.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(loaded.ImageTag, Is.EqualTo("latest"));
            });
        }

        [Test]
        public void GivenSettings_WhenSaving_ThenTheDirectoryAndFileAreCreated()
        {
            store.Save(defaults);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(store.FilePath), Is.True);
                Assert.That(File.Exists(string.Concat(store.FilePath, ".tmp")), Is.False);
            });
        }

        [Test]
        public void GivenSavedSettings_WhenLoading_ThenEveryPersistedValueIsRestored()
        {
            defaults.DeviceName = "saved-device";
            defaults.OrchestratorApiKey = "test-api-key";
            defaults.OrchestratorUrl = "https://example.com";
            defaults.ImageRepository = "owner/image";
            defaults.ImageTag = "stable";
            defaults.MaximumExtractedBytes = 1024;
            defaults.MaximumArchiveEntries = 8;
            defaults.RetryIntervalMinutes = 4;
            defaults.StorageDirectory = directory.Combine("storage");
            defaults.RegistryHost = "registry.example.com";
            defaults.RegistryAuthenticationHost = "auth.example.com";
            defaults.RegistryServiceName = "registry.example.com";

            store.Save(defaults);
            ImageRuntimeSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo("saved-device"));
                Assert.That(loaded.OrchestratorApiKey, Is.EqualTo("test-api-key"));
                Assert.That(loaded.OrchestratorUrl, Is.EqualTo("https://example.com"));
                Assert.That(loaded.ImageRepository, Is.EqualTo("owner/image"));
                Assert.That(loaded.ImageTag, Is.EqualTo("stable"));
                Assert.That(loaded.MaximumExtractedBytes, Is.EqualTo(1024));
                Assert.That(loaded.MaximumArchiveEntries, Is.EqualTo(8));
                Assert.That(loaded.RetryIntervalMinutes, Is.EqualTo(4));
                Assert.That(loaded.StorageDirectory, Is.EqualTo(directory.Combine("storage")));
                Assert.That(loaded.RegistryHost, Is.EqualTo("registry.example.com"));
                Assert.That(loaded.RegistryAuthenticationHost, Is.EqualTo("auth.example.com"));
                Assert.That(loaded.RegistryServiceName, Is.EqualTo("registry.example.com"));
            });
        }

        [Test]
        public void GivenRuntimeCredentials_WhenSavingAndLoading_ThenTheyAreNotPersisted()
        {
            defaults.EmailAddress = "test@example.com";
            defaults.Password = "Parola123!";

            store.Save(defaults);
            ImageRuntimeSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.EmailAddress, Is.Empty);
                Assert.That(loaded.Password, Is.Empty);
                Assert.That(File.ReadAllText(store.FilePath), Does.Not.Contain("Parola123!"));
            });
        }

        [Test]
        public void GivenCamelCaseSettings_WhenLoading_ThenThePropertiesAreBoundCaseInsensitively()
        {
            File.WriteAllText(
                store.FilePath,
                "{\"DEVICENAME\":\"saved-device\",\"retryIntervalMinutes\":4}");

            ImageRuntimeSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo("saved-device"));
                Assert.That(loaded.RetryIntervalMinutes, Is.EqualTo(4));
            });
        }

        [Test]
        public void GivenMalformedJson_WhenLoading_ThenTheDefaultsAreReturned()
        {
            File.WriteAllText(store.FilePath, "{ not json");

            ImageRuntimeSettings loaded = store.Load();

            Assert.That(loaded.DeviceName, Is.EqualTo(defaults.DeviceName));
        }

        [Test]
        public void GivenAnEmptySettingsFile_WhenLoading_ThenTheDefaultsAreReturned()
        {
            File.WriteAllText(store.FilePath, "   ");

            Assert.That(store.Load().DeviceName, Is.EqualTo(defaults.DeviceName));
        }

        [Test]
        public void GivenBlankOptionalRegistryValues_WhenLoading_ThenTheDefaultsAreRetained()
        {
            File.WriteAllText(
                store.FilePath,
                "{\"imageRepository\":\" \",\"imageTag\":\"\",\"registryHost\":\" \"}");

            ImageRuntimeSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.ImageRepository, Is.EqualTo(defaults.ImageRepository));
                Assert.That(loaded.ImageTag, Is.EqualTo(defaults.ImageTag));
                Assert.That(loaded.RegistryHost, Is.EqualTo(defaults.RegistryHost));
            });
        }

        [Test]
        public void GivenAbsentArguments_WhenConstructing_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => new JsonSettingsStore("  ", defaults), Throws.ArgumentException);
                Assert.That(() => new JsonSettingsStore(directory.Path, null!), Throws.ArgumentNullException);
            });
        }

        [Test]
        public void GivenAbsentSettings_WhenSaving_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(() => store.Save(null!), Throws.ArgumentNullException);

        private static ImageRuntimeSettings CreateDefaults()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://example.com"
            };
    }
}
