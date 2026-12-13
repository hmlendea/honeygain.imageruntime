# Concurrency and scheduling

The foreground service creates one runtime and starts `RunContinuouslyAsync`. Its coordinator uses a single-entry semaphore so repeated start requests cannot create concurrent image runtimes.

`BackgroundImageRunner` performs one image run, waits for child-process termination, and delays for the configured retry interval before starting again. It catches a failed run, logs it, and schedules the next attempt instead of ending the loop. Both the delay and core operations observe cancellation.

Registry downloads are asynchronous and stream each layer. Tar extraction runs through a task because `TarReader` is synchronous. Process output is raised from process callbacks and forwarded to the logger. Shared progress state is protected by a lock.
