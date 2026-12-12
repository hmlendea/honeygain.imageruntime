using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;

namespace HoneyGain.ImageRuntime.Registry
{
    /// <summary>
    /// Reads the manifests and the layers of an image from a Docker registry.
    /// </summary>
    public interface IRegistryClient
    {
        /// <summary>
        /// Obtains an anonymous access token that allows the image to be pulled.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The anonymous access token.</returns>
        public Task<string> RequestAccessTokenAsync(ImageRuntimeSettings settings, CancellationToken cancellationToken);

        /// <summary>
        /// Resolves the platform-specific manifest of the configured image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="accessToken">The token that authorises the request.</param>
        /// <param name="architecture">The required architecture, such as <c>arm64</c>.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The resolved manifest and its digest.</returns>
        public Task<ResolvedImageManifest> ResolveManifestAsync(
            ImageRuntimeSettings settings,
            string accessToken,
            string architecture,
            CancellationToken cancellationToken);

        /// <summary>
        /// Opens a stream over a layer blob of the image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="accessToken">The token that authorises the request.</param>
        /// <param name="digest">The digest of the layer blob.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The stream over the compressed layer.</returns>
        public Task<Stream> OpenLayerAsync(
            ImageRuntimeSettings settings,
            string accessToken,
            string digest,
            CancellationToken cancellationToken);
    }
}