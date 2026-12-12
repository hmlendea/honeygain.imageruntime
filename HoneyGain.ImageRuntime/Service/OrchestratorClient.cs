using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Logging;

using NuciAPI.Client;
using NuciAPI.Responses;
using NuciLog.Core;

namespace HoneyGain.ImageRuntime.Service
{
    /// <summary>
    /// Retrieves the HoneyGain account that the gatherers orchestrator assigns to a device.
    /// </summary>
    public sealed class OrchestratorClient : IAccountSource
    {
        private const string ClientIdentifier = "HoneyGainImageRuntime";

        private readonly HttpClient httpClient;
        private readonly IImageRuntimeLog log;

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs the request.</param>
        /// <param name="log">The log that receives the account-retrieval steps.</param>
        public OrchestratorClient(HttpClient httpClient, IImageRuntimeLog log)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            ArgumentNullException.ThrowIfNull(log);

            this.httpClient = httpClient;
            this.log = log;
        }

        /// <inheritdoc/>
        public async Task<AccountCredentials> GetAccountAsync(
            ImageRuntimeSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            log.WriteInfo(
                ImageRuntimeOperation.AccountRetrieval,
                OperationStatus.Started,
                "Requesting a HoneyGain account from the orchestrator.",
                new LogInfo(ImageRuntimeLogInfoKey.DeviceName, settings.DeviceName));

            cancellationToken.ThrowIfCancellationRequested();

            INuciApiClient apiClient = new NuciApiClient(settings.OrchestratorUrl, httpClient);

            NuciApiResponse? response;

            try
            {
                response = await apiClient
                    .SendRequestAsync<GetAccountRequest, GetAccountResponse>(
                        HttpMethod.Get,
                        new GetAccountRequest { Name = settings.DeviceName },
                        new NuciApiRequestAuthorisationInfo
                        {
                            BearerToken = settings.OrchestratorApiKey,
                            ClientId = ClientIdentifier
                        },
                        string.Concat("/Devices/", Uri.EscapeDataString(settings.DeviceName)))
                    .ConfigureAwait(false);
            }
            catch (JsonException exception)
            {
                // The orchestrator answered with a body that is not a NuciAPI response, so the
                // failure is reported as an invalid response instead of leaking the parser error.
                throw new InvalidOperationException(
                    "The orchestrator did not return a valid HoneyGain account.",
                    exception);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (response is not GetAccountResponse account ||
                !account.IsSuccessful ||
                string.IsNullOrWhiteSpace(account.Email) ||
                string.IsNullOrWhiteSpace(account.Password))
            {
                throw new InvalidOperationException("The orchestrator did not return a valid HoneyGain account.");
            }

            log.WriteInfo(
                ImageRuntimeOperation.AccountRetrieval,
                OperationStatus.Success,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(ImageRuntimeLogInfoKey.DeviceName, settings.DeviceName),
                new LogInfo(ImageRuntimeLogInfoKey.EmailAddress, account.Email));

            return new AccountCredentials(account.Email, account.Password);
        }
    }
}
