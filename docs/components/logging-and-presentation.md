# Logging and presentation

`Image RuntimeLog` adapts NuciLog and publishes progress events. `AndroidImage RuntimeRuntime` stores the latest progress in `Image RuntimeProgressState`. `Image RuntimeLogReader` reads newest-first records and clears current and rotated files. `Image RuntimeLogEntry` converts NuciLog field records into a short summary while retaining the raw line. `LogEntryAdapter` renders summaries with the Android log-row layout.

The presentation layer must not transform or display passwords, API keys, or other credentials. Raw-log access should remain limited to the local device owner.
