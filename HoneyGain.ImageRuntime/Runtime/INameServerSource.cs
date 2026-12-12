using System.Collections.Generic;

namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Supplies the name servers that the extracted image resolves DNS with.
    /// </summary>
    public interface INameServerSource
    {
        /// <summary>
        /// Gets the address of every available name server.
        /// </summary>
        /// <returns>The addresses of the name servers.</returns>
        public IEnumerable<string> GetAddresses();
    }
}