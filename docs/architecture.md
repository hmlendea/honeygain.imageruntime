# Architecture

This document complements the root [architecture document](../ARCHITECTURE.md) with implementation-oriented navigation.

## Boundary

`HoneyGain.ImageRuntime.Core` depends on the base class library and declares interfaces for settings, registry access, extraction, process launching, runtime execution, and logging. `HoneyGain.ImageRuntime` supplies Android implementations and composes the graph in `HoneyGain.ImageRuntime.Platform.AndroidImage RuntimeRuntime`.

```text
Android activities and service
        |
        v
AndroidImage RuntimeRuntime
        |
        v
BackgroundImage Runtime -> ImageImage Runtime -> RegistryClient
                         |              |
                         v              v
                   ImageExtractor   Docker Registry
                         |
                         v
                   ProotRuntimeExecutor -> AndroidProcessLauncher
```

## Composition

`AndroidImage RuntimeRuntime` creates the HTTP client, `OrchestratorClient`, `RegistryClient`, `ImageExtractor`, `ProotRuntimeExecutor`, `ImageImage Runtime`, and `BackgroundImage Runtime`. The service owns the runtime until cancellation or an unrecoverable exception, and re-creates it while the owner's gathering intent remains enabled.

## Ownership

- Activities own user interaction and never perform the continuous loop themselves.
- The foreground service owns cancellation and the runtime lifetime.
- The core owns image and process semantics, but not Android APIs.
- `Image RuntimeRunCoordinator` serialises starts within one application process.

## Extension points

Implement `ISettingsStore`, `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, or `IProcessLauncher` at a composition boundary. Preserve the contracts in [invariants](./invariants.md) and add unit or integration coverage before changing the platform host.
