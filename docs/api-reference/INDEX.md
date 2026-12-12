# API reference

HoneyGain Image Runtime exposes its public API through the `HoneyGain.ImageRuntime` assembly.

| Area | Principal contracts |
|------|---------------------|
| Configuration | `ImageRuntimeSettings`, `ISettingsStore` |
| Logging | `IImageRuntimeLog`, `ImageRuntimeOperation`, `ImageRuntimeLogInfoKey` |
| Processes | `IProcessLauncher`, `ILaunchedProcess`, `ProcessLaunchRequest` |
| Registry | `IRegistryClient`, `RegistryClient` |
| Runtime | `IRuntimeExecutor`, `IRuntimeExecution`, `RuntimeLaunchPlan` |
| Services | `IImageRunner`, `IBackgroundImageRunner`, `IAccountSource` |
| Storage | `IImageExtractor`, `IImageRuntimePaths`, `ILocalImageInventory` |
