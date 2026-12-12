using System;
using System.Collections.Generic;
using System.Linq;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Logging;
using HoneyGain.ImageRuntime.Registry;
using HoneyGain.ImageRuntime.Runtime;
using HoneyGain.ImageRuntime.Storage;

using NuciLog.Core;

namespace HoneyGain.ImageRuntime.IntegrationTests
{
    /// <summary>
    /// Provides the shared fixtures of the integration-test suite.
    /// </summary>
    public abstract class IntegrationTestFixture
    {
        /// <summary>
        /// Gets a settings instance that passes validation with the canonical fixture values.
        /// </summary>
        protected static ImageRuntimeSettings ValidSettings
            => new()
            {
                DeviceName = "honey-gain-box",
                EmailAddress = "test@example.com",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com",
                Password = "Parola123!"
            };

        /// <summary>
        /// Gets the canonical platform description.
        /// </summary>
        protected static RuntimePlatform ArmPlatform
            => RuntimePlatform.FromArchitecture("arm64");

        /// <summary>
        /// Gets the platform label that names an image directory.
        /// </summary>
        protected static string PlatformLabel
            => ArmPlatform.CreateLabel();

        /// <summary>
        /// Builds a resolved manifest with the given digest and layer payload.
        /// </summary>
        /// <param name="digest">The digest of the manifest.</param>
        /// <param name="payload">The JSON payload of the manifest.</param>
        /// <returns>The resolved manifest.</returns>
        protected static ResolvedImageManifest CreateManifest(string digest, string payload)
            => new(digest, digest, payload, true);

        /// <summary>
        /// Builds a settings instance whose retry interval is the given number of minutes.
        /// </summary>
        /// <param name="retryMinutes">The retry interval, in minutes.</param>
        /// <returns>The settings.</returns>
        protected static ImageRuntimeSettings CreateSettingsWithRetry(int retryMinutes)
        {
            ImageRuntimeSettings settings = ValidSettings;
            settings.RetryIntervalMinutes = retryMinutes;

            return settings;
        }

        /// <summary>
        /// Finds the recorded detail that carries the given key name.
        /// </summary>
        /// <param name="entry">The recorded entry.</param>
        /// <param name="keyName">The structured key name to look for.</param>
        /// <returns>The detail value, or <c>null</c> when the key is absent.</returns>
        protected static string? GetDetailValue(RecordedLogEntry entry, string keyName)
        {
            LogInfo? detail = entry.Details.FirstOrDefault(candidate =>
                string.Equals(candidate.Key.Name, keyName, StringComparison.Ordinal));

            if (detail is null)
            {
                return null;
            }

            return detail.Value;
        }

        /// <summary>
        /// Gets every message that was logged through the real NuciLog pipeline.
        /// </summary>
        /// <param name="log">The recording log.</param>
        /// <returns>The messages, in order.</returns>
        protected static IReadOnlyList<string> GetMessages(IImageRuntimeLog log)
            => log is RecordingImageRuntimeLog recording
                ? recording.Entries.Select(entry => entry.Message).ToArray()
                : [];
    }
}