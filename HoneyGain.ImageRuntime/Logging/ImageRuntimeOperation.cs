using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Logging
{
    /// <summary>
    /// Defines the operations that the image runtime reports.
    /// </summary>
    public sealed class ImageRuntimeOperation : Operation
    {
        /// <summary>
        /// Gets the operation of a general image-runtime step.
        /// </summary>
        public static ImageRuntimeOperation ImageRuntime => new(nameof(ImageRuntime));

        /// <summary>
        /// Gets the operation of retrieving the account of the device from the orchestrator.
        /// </summary>
        public static ImageRuntimeOperation AccountRetrieval => new(nameof(AccountRetrieval));

        /// <summary>
        /// Gets the operation of resolving the latest image manifest.
        /// </summary>
        public static ImageRuntimeOperation ImageResolution => new(nameof(ImageResolution));

        /// <summary>
        /// Gets the operation of downloading and extracting the image layers.
        /// </summary>
        public static ImageRuntimeOperation ImageDownload => new(nameof(ImageDownload));

        /// <summary>
        /// Gets the operation of starting and running the image.
        /// </summary>
        public static ImageRuntimeOperation ImageExecution => new(nameof(ImageExecution));

        /// <summary>
        /// Gets the operation of pruning the superseded image versions.
        /// </summary>
        public static ImageRuntimeOperation ImageRetention => new(nameof(ImageRetention));

        private ImageRuntimeOperation(string name)
            : base(name) { }
    }
}
