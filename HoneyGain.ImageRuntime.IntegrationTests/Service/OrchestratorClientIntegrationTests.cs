using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.IntegrationTests.TestUtilities;
using HoneyGain.ImageRuntime.Service;

using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGain.ImageRuntime.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the NuciAPI orchestrator client over the real HTTP pipeline against a scripted handler.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorClientIntegrationTests
    {
        private const string AccountEmail = "test@example.com";
        private const string AccountPassword = "Parola123!";
        private const string ApiKey = "Test1234!";
        private const string OrchestratorUrl = "https://test.url.com";

        private OrchestratorHttpHandler handler = null!;
        private HttpClient httpClient = null!;
        private RecordingImageRuntimeLog log = null!;
        private OrchestratorClient client = null!;
        private ImageRuntimeSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new OrchestratorHttpHandler();
            httpClient = new HttpClient(handler);
            log = new RecordingImageRuntimeLog();
            client = new OrchestratorClient(httpClient, log);
            settings = CreateSettings();
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenTheCredentialsAreReturned()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);

            AccountCredentials account = await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(account.EmailAddress, Is.EqualTo(AccountEmail));
                Assert.That(account.Password, Is.EqualTo(AccountPassword));
            });
        }

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenTheGetRouteCarriesTheDeviceName()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);

            await client.GetAccountAsync(settings, CancellationToken.None);

            HttpRequestSnapshot request = handler.Requests.Single();

            Assert.Multiple(() =>
            {
                Assert.That(request.Method, Is.EqualTo("GET"));
                Assert.That(request.PathAndQuery, Does.Contain("/Devices/honey-gain-box"));
            });
        }

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenTheBearerTokenAndClientIdAreSent()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);

            await client.GetAccountAsync(settings, CancellationToken.None);

            HttpRequestSnapshot request = handler.Requests.Single();
            IReadOnlyDictionary<string, string> headers = handler.Headers.Single();

            Assert.Multiple(() =>
            {
                Assert.That(request.Authorization, Is.EqualTo(string.Concat("Bearer ", ApiKey)));
                Assert.That(headers["X-Client-ID"], Is.EqualTo("HoneyGainImageRuntime"));
                Assert.That(headers.ContainsKey("X-Request-ID"), Is.True);
                Assert.That(headers.ContainsKey("X-Timestamp"), Is.True);
            });
        }

        [Test]
        public async Task GivenADeviceNameWithSpecialCharacters_WhenRequestingIt_ThenTheRouteIsEscaped()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);
            settings.DeviceName = "my device/host";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests.Single().PathAndQuery, Does.Contain("/Devices/my%20device%2Fhost"));
        }

        [TestCase(HttpStatusCode.Unauthorized)]
        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public void GivenAnErrorStatus_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown(HttpStatusCode status)
        {
            handler.Status = status;
            handler.Body = "{ \"success\": false, \"message\": \"denied\", \"code\": \"Error\" }";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyEmail_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown(string email)
        {
            handler.Body = CreateSuccessfulResponse(email, AccountPassword);

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyPassword_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown(string password)
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, password);

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAnUnsuccessfulBody_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ \"success\": false, \"message\": \"not found\", \"code\": \"NotFound\" }";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenMalformedJson_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ not json";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenTheRequestAndTheOutcomeAreLogged()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(
                    log.Entries.Any(entry => entry.Operation.Name == "AccountRetrieval" &&
                        entry.Status.Name == OperationStatus.Started.Name &&
                        entry.Message.Contains("Requesting", StringComparison.Ordinal)),
                    Is.True);
                Assert.That(
                    log.Entries.Any(entry => entry.Operation.Name == "AccountRetrieval" &&
                        entry.Status.Name == OperationStatus.Success.Name &&
                        entry.Message.Contains("Retrieved", StringComparison.Ordinal)),
                    Is.True);
            });
        }

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenThePasswordIsNeverLogged()
        {
            handler.Body = CreateSuccessfulResponse(AccountEmail, AccountPassword);

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(
                log.Entries.Any(entry => entry.Message.Contains(AccountPassword, StringComparison.Ordinal)),
                Is.False,
                "The account password must never be written to the log.");
        }

        [Test]
        public void GivenAbsentSettings_WhenRequestingTheAccount_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                async () => await client.GetAccountAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);

        [Test]
        public void GivenACancelledToken_WhenRequestingTheAccount_ThenTheCancellationIsObserved()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await client.GetAccountAsync(settings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new OrchestratorClient(null!, log),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new OrchestratorClient(httpClient, null!),
                    Throws.ArgumentNullException);
            });
        }

        private static ImageRuntimeSettings CreateSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = ApiKey,
                OrchestratorUrl = OrchestratorUrl
            };

        private static string CreateSuccessfulResponse(string email, string password)
            => string.Concat(
                "{ \"success\": true, \"message\": \"OK\", \"code\": \"Success\",",
                " \"deviceId\": \"613f6133-6134-6135-6136-613761386139\",",
                " \"name\": \"honey-gain-box\",",
                " \"accountId\": \"87a087a1-87a2-87a3-87a4-87a587a687a7\",",
                " \"email\": \"", email, "\",",
                " \"password\": \"", password, "\" }");
    }
}