namespace HoneyGain.ImageRuntime.Runtime
{
    /// <summary>
    /// Names the environment variables that the Linux process environment reads.
    /// </summary>
    public static class RuntimeEnvironmentVariables
    {
        /// <summary>
        /// Gets the name of the variable that holds the shared library search path.
        /// </summary>
        public static string LibraryPath
            => "LD_LIBRARY_PATH";
    }
}