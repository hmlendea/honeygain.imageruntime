namespace HoneyGain.ImageRuntime.Storage
{
    /// <summary>
    /// Resolves the directories in which the image runtime stores images and logs.
    /// </summary>
    public interface IImageRuntimePaths
    {
        /// <summary>
        /// Gets the directory that holds the downloaded images.
        /// </summary>
        public string ImagesDirectory { get; }

        /// <summary>
        /// Gets the directory that holds the log files.
        /// </summary>
        public string LogsDirectory { get; }

        /// <summary>
        /// Gets the path of the file that records the active image directory.
        /// </summary>
        public string CurrentImagePointerPath { get; }

        /// <summary>
        /// Builds the directory that holds the files of one image version.
        /// </summary>
        /// <param name="platform">The platform of the image, such as <c>linux-arm64</c>.</param>
        /// <param name="digest">The digest of the platform manifest.</param>
        /// <returns>The absolute directory of the image version.</returns>
        public string GetImageDirectory(string platform, string digest);

        /// <summary>
        /// Ensures that the directories that the image runtime writes to exist.
        /// </summary>
        public void EnsureCreated();
    }
}