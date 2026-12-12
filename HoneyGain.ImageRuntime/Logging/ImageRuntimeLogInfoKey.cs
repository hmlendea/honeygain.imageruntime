using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Logging
{
    /// <summary>
    /// Defines the structured fields that the image runtime records.
    /// </summary>
    public sealed class ImageRuntimeLogInfoKey : LogInfoKey
    {
        /// <summary>
        /// Gets the key of the device name.
        /// </summary>
        public static ImageRuntimeLogInfoKey DeviceName => new(nameof(DeviceName));

        /// <summary>
        /// Gets the key of the e-mail address of the retrieved account.
        /// </summary>
        public static ImageRuntimeLogInfoKey EmailAddress => new(nameof(EmailAddress), true);

        /// <summary>
        /// Gets the key of the image repository.
        /// </summary>
        public static ImageRuntimeLogInfoKey Repository => new(nameof(Repository));

        /// <summary>
        /// Gets the key of the image tag.
        /// </summary>
        public static ImageRuntimeLogInfoKey Tag => new(nameof(Tag));

        /// <summary>
        /// Gets the key of the image platform.
        /// </summary>
        public static ImageRuntimeLogInfoKey Platform => new(nameof(Platform));

        /// <summary>
        /// Gets the key of the image digest.
        /// </summary>
        public static ImageRuntimeLogInfoKey Digest => new(nameof(Digest));

        /// <summary>
        /// Gets the key of the referenced layer or image.
        /// </summary>
        public static ImageRuntimeLogInfoKey Reference => new(nameof(Reference));

        /// <summary>
        /// Gets the key of the layer count.
        /// </summary>
        public static ImageRuntimeLogInfoKey LayerCount => new(nameof(LayerCount));

        /// <summary>
        /// Gets the key of the current layer number.
        /// </summary>
        public static ImageRuntimeLogInfoKey LayerNumber => new(nameof(LayerNumber));

        /// <summary>
        /// Gets the key of a byte count.
        /// </summary>
        public static ImageRuntimeLogInfoKey ByteCount => new(nameof(ByteCount));

        /// <summary>
        /// Gets the key of a process exit code.
        /// </summary>
        public static ImageRuntimeLogInfoKey ExitCode => new(nameof(ExitCode));

        /// <summary>
        /// Gets the key of the retry interval, in minutes.
        /// </summary>
        public static ImageRuntimeLogInfoKey RetryMinutes => new(nameof(RetryMinutes));

        /// <summary>
        /// Gets the key of the number of removed image versions.
        /// </summary>
        public static ImageRuntimeLogInfoKey RemovedCount => new(nameof(RemovedCount));

        private ImageRuntimeLogInfoKey(string name)
            : base(name) { }

        private ImageRuntimeLogInfoKey(string name, bool isSensitive)
            : base(name, isSensitive) { }
    }
}
