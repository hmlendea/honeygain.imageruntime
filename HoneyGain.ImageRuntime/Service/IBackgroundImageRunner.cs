using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;

namespace HoneyGain.ImageRuntime.Service
{
    /// <summary>
    /// Repeats the image runtime run and applies the retry interval.
    /// </summary>
    public interface IBackgroundImageRunner
    {
        /// <summary>
        /// Runs the image repeatedly until cancellation.
        /// </summary>
        /// <param name="settings">The settings of the image runtime.</param>
        /// <param name="cancellationToken">The token that cancels the loop.</param>
        public Task RunContinuouslyAsync(ImageRuntimeSettings settings, CancellationToken cancellationToken);
    }
}