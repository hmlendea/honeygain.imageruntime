namespace HoneyGain.ImageRuntime.Configuration
{
    /// <summary>
    /// Persists and retrieves the settings of the image runtime.
    /// </summary>
    public interface ISettingsStore
    {
        /// <summary>
        /// Gets the path of the file in which the settings are persisted.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Loads the settings, falling back to the defaults for values that have not been persisted.
        /// </summary>
        /// <returns>The effective settings.</returns>
        public ImageRuntimeSettings Load();

        /// <summary>
        /// Persists the supplied settings.
        /// </summary>
        /// <param name="settings">The settings to persist.</param>
        public void Save(ImageRuntimeSettings settings);
    }
}