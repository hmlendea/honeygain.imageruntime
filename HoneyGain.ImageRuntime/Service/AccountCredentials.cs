namespace HoneyGain.ImageRuntime.Service
{
    /// <summary>
    /// Contains the HoneyGain account credentials returned for a image runtime.
    /// </summary>
    /// <remarks>
    /// Initialises a new instance of the <see cref="AccountCredentials"/> class.
    /// </remarks>
    /// <param name="emailAddress">The account e-mail address.</param>
    /// <param name="password">The account password.</param>
    public sealed class AccountCredentials(string emailAddress, string password)
    {
        /// <summary>
        /// Gets the account e-mail address.
        /// </summary>
        public string EmailAddress { get; } = emailAddress;

        /// <summary>
        /// Gets the account password.
        /// </summary>
        public string Password { get; } = password;
    }
}
