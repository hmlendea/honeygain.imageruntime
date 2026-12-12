using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.ImageRuntime.Configuration;
using HoneyGain.ImageRuntime.Service;

namespace HoneyGain.ImageRuntime.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Serves a scripted account assignment and records every request it received.
    /// </summary>
    public sealed class StubAccountSource : IAccountSource
    {
        private readonly AccountCredentials credentials;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubAccountSource"/> class.
        /// </summary>
        /// <param name="credentials">The account that every request returns.</param>
        internal StubAccountSource(AccountCredentials credentials)
        {
            ArgumentNullException.ThrowIfNull(credentials);

            this.credentials = credentials;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="StubAccountSource"/> class that always succeeds.
        /// </summary>
        internal StubAccountSource()
            : this(new AccountCredentials("test@example.com", "Parola123!")) { }

        /// <summary>
        /// Gets the number of requests that were received.
        /// </summary>
        internal int RequestCount { get; private set; }

        /// <summary>
        /// Gets or sets an exception that the request raises instead of returning an account.
        /// </summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public Task<AccountCredentials> GetAccountAsync(
            ImageRuntimeSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            cancellationToken.ThrowIfCancellationRequested();
            RequestCount++;

            if (Failure is not null)
            {
                return Task.FromException<AccountCredentials>(Failure);
            }

            return Task.FromResult(credentials);
        }
    }
}