using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;

namespace HoneyGain.ImageRuntime.Service
{
    /// <summary>
    /// Retrieves the HoneyGain account that the orchestrator assigns to a device.
    /// </summary>
    public interface IAccountSource
    {
        /// <summary>
        /// Retrieves the account assigned to the configured device.
        /// </summary>
        /// <param name="settings">The settings that hold the endpoint, the API key, and the device name.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The retrieved account credentials.</returns>
        public Task<AccountCredentials> GetAccountAsync(ImageRuntimeSettings settings, CancellationToken cancellationToken);
    }
}