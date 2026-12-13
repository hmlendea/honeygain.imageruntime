# Failure and retry

A registry, manifest, extraction, or startup failure produces a log entry and a failed run report. `BackgroundImageRunner` waits for `retryIntervalMinutes` and tries again. A running image is monitored until it exits; its exit code is logged and the same retry delay applies.

The retry is continuous and does not change the owner's gathering intent. A failed or stopped run is retried while gathering remains enabled; the owner controls that intent.

Cancellation is distinct from failure. It interrupts network and extraction operations, ends delay and process waits, disposes the runtime, and does not create an additional failure report.

A failed new extraction remains isolated in its digest directory. The previous active image is not removed until the new image has been successfully prepared.
