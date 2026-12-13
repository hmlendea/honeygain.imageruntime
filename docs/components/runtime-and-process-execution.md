# Runtime and process execution

`RuntimePlanBuilder` verifies `app/honeygain`, builds the launch plan, applies host-supplied runtime credentials, creates proot arguments, and writes `resolv.conf`. `ProotRuntimeExecutor` starts the packaged proot libraries, injects loader and temporary-directory configuration, forwards output to `IImageRuntimeLog`, and returns an `IRuntimeExecution`.

`AndroidProcessLauncher` converts a `ProcessLaunchRequest` into a redirected .NET process. `SystemProcess` normalises output, termination, exit-code, and disposal behaviour. The runtime contract intentionally keeps process mechanics behind interfaces for integration tests.
