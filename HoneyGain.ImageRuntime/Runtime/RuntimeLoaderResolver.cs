using System;
using System.Collections.Generic;
using System.IO;

namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Resolves the dynamic loader and the library directories that the extracted image provides.
    /// </summary>
    public static class RuntimeLoaderResolver
    {
        private static readonly string[] LoaderRelativePaths =
        [
            "lib64/ld-linux-x86-64.so.2",
            "lib/ld-linux-x86-64.so.2",
            "lib/ld-linux-aarch64.so.1",
            "lib/aarch64-linux-gnu/ld-linux-aarch64.so.1",
            "lib/ld-linux-armhf.so.3",
            "lib/arm-linux-gnueabihf/ld-linux-armhf.so.3"
        ];

        private static readonly string[] LibraryRelativePaths =
        [
            "lib",
            "lib64",
            "lib/x86_64-linux-gnu",
            "lib/aarch64-linux-gnu",
            "lib/arm-linux-gnueabihf",
            "usr/lib",
            "usr/lib/x86_64-linux-gnu",
            "usr/lib/aarch64-linux-gnu",
            "usr/lib/arm-linux-gnueabihf"
        ];

        /// <summary>
        /// Finds the dynamic loader that the extracted image ships, if it provides one.
        /// </summary>
        /// <param name="runtimeRoot">The runtime root of the extracted image.</param>
        /// <returns>The absolute path of the loader, or <c>null</c> when the image does not provide one.</returns>
        public static string? FindLoader(string runtimeRoot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(runtimeRoot);

            foreach (string relativePath in LoaderRelativePaths)
            {
                string candidate = Path.Combine(runtimeRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Lists the library directories that the extracted image provides and that exist.
        /// </summary>
        /// <param name="runtimeRoot">The runtime root of the extracted image.</param>
        /// <returns>The absolute paths of the library directories, in search order.</returns>
        public static IEnumerable<string> GetLibraryDirectories(string runtimeRoot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(runtimeRoot);

            List<string> directories = [];

            foreach (string relativePath in LibraryRelativePaths)
            {
                string candidate = Path.Combine(runtimeRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (Directory.Exists(candidate))
                {
                    directories.Add(candidate);
                }
            }

            return directories;
        }
    }
}