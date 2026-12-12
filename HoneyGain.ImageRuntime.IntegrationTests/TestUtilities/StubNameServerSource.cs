using System.Collections.Generic;

using HoneyGain.ImageRuntime.Runtime;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Supplies a deterministic set of name servers.
    /// </summary>
    public sealed class StubNameServerSource : INameServerSource
    {
        /// <inheritdoc/>
        public IEnumerable<string> GetAddresses()
            => ["192.0.2.1", "198.51.100.1"];
    }
}
