using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Serves a scripted orchestrator conversation and records every request that it received.
    /// </summary>
    public sealed class OrchestratorHttpHandler : HttpMessageHandler
    {
        /// <summary>
        /// Gets the requests that were received, in order.
        /// </summary>
        internal List<HttpRequestSnapshot> Requests { get; } = [];

        /// <summary>
        /// Gets the additional headers of the requests that were received, in order.
        /// </summary>
        internal List<IReadOnlyDictionary<string, string>> Headers { get; } = [];

        /// <summary>
        /// Gets or sets the status that the response carries.
        /// </summary>
        internal HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>
        /// Gets or sets the JSON body that the response carries.
        /// </summary>
        internal string Body { get; set; } = string.Empty;

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string pathAndQuery = string.Empty;

            if (request.RequestUri is not null)
            {
                pathAndQuery = request.RequestUri.PathAndQuery;
            }

            Requests.Add(new HttpRequestSnapshot(
                request.Method.Method,
                pathAndQuery,
                request.Headers.Authorization?.ToString(),
                GetHeader(request, "Accept")));

            Headers.Add(CaptureHeaders(request));

            HttpResponseMessage response = new(Status)
            {
                Content = new StringContent(Body, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }

        private static string? GetHeader(HttpRequestMessage request, string name)
        {
            if (request.Headers.TryGetValues(name, out IEnumerable<string>? values))
            {
                return string.Join(", ", values);
            }

            return null;
        }

        private static IReadOnlyDictionary<string, string> CaptureHeaders(HttpRequestMessage request)
        {
            Dictionary<string, string> headers = [];

            foreach (KeyValuePair<string, IEnumerable<string>> header in request.Headers)
            {
                headers[header.Key] = string.Join(", ", header.Value);
            }

            return headers;
        }
    }
}