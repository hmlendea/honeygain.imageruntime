using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;

namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Reads the name servers of the active network interfaces.
    /// </summary>
    public sealed class NetworkInterfaceNameServerSource : INameServerSource
    {
        private static readonly string[] PublicResolvers = ["1.1.1.1", "8.8.8.8"];

        /// <inheritdoc/>
        public IEnumerable<string> GetAddresses()
        {
            List<string> addresses = [];

            try
            {
                foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }

                    foreach (IPAddress address in networkInterface.GetIPProperties().DnsAddresses)
                    {
                        if (address.Equals(IPAddress.Any))
                        {
                            continue;
                        }

                        if (address.Equals(IPAddress.IPv6Any))
                        {
                            continue;
                        }

                        addresses.Add(address.ToString());
                    }
                }
            }
            catch (NetworkInformationException)
            {
                addresses.Clear();
            }
            catch (PlatformNotSupportedException)
            {
                addresses.Clear();
            }

            if (addresses.Count == 0)
            {
                addresses.AddRange(PublicResolvers);
            }

            return addresses;
        }
    }
}