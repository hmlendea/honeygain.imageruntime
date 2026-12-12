# HoneyGain Image Runtime Architecture

This document describes the current architecture of HoneyGain Image Runtime, a platform-independent .NET library that retrieves, extracts, persists, and executes OCI/Docker image content on behalf of HoneyGain client applications. It covers the library itself and the boundary that each consuming host must satisfy; it does not describe any specific collector or gatherer host.

## 📑 Table of Contents

- [Purpose](#purpose)
- [System Context](#system-context)
- [Architectural Style](#architectural-style)
- [Runtime Process](#runtime-process)
- [Components](#components)
- [Architectural Areas](#architectural-areas)
  - [Configuration](#configuration)
  - [Registry](#registry)
  - [Storage](#storage)
  - [Runtime](#runtime)
  - [Service](#service)
  - [Logging and Processes](#logging-and-processes)
- [Data Architecture](#data-architecture)
- [Interfaces and Integrations](#interfaces-and-integrations)
- [Key Processes](#key-processes)
  - [Image Resolution and Extraction](#image-resolution-and-extraction)
  - [Image Execution](#image-execution)
- [Cross-Cutting Concerns](#cross-cutting-concerns)
  - [Security and Privacy](#security-and-privacy)
  - [Error Handling](#error-handling)
  - [Observability](#observability)
  - [Configuration](#configuration)
  - [Concurrency and Resource Use](#concurrency-and-resource-use)
- [Dependency Direction and Rules](#dependency-direction-and-rules)
- [External Dependencies](#external-dependencies)
- [Deployment and Operations](#deployment-and-operations)
- [Compatibility Contracts](#compatibility-contracts)
- [Testing and Verification](#testing-and-verification)
- [Design Constraints](#design-constraints)
- [Extension Points](#extension-points)
  - [Runtime Executor](#runtime-executor)
  - [Process Launcher](#process-launcher)
  - [Logging](#logging)
- [Source Map](#source-map)
- [Related Documentation](#related-documentation)

## 🎯 Purpose

HoneyGain Image Runtime supplies the shared image pipeline used by HoneyGain clients: registry authentication and manifest resolution, bounded layer extraction, local image storage, launch planning, and process execution. The document records the boundaries that keep the library host-independent and testable so that every consuming application can reuse the same behaviour while supplying its own platform composition.

## 🌐 System Context

The library is consumed in-process by a host application. It exchanges data with a Docker registry over HTTPS, streams layer blobs, writes image and log artefacts to a host-provided directory, and starts an extracted program through a host-supplied process launcher. The host owns configuration, the `HttpClient`, storage composition, and platform execution.

```mermaid
graph LR
    Host[Consuming host] -->|configuration, HttpClient, launcher| Library[HoneyGain Image Runtime]
    Library -->|anonymous token, manifest, layers| Registry[Docker registry]
    Library -->|starts extracted image| Program[Extracted HoneyGain program]
    Program -->|account traffic| HoneyGain[HoneyGain service]
    Library -->|writes| Images[(images/ runtime roots)]
    Library -->|writes| Logs[(logs)]
    Library -->|reports progress| Host
```

The principal external boundaries are:
- **Docker registry:** The library requests an anonymous pull token, resolves the platform manifest, and downloads the layers. The registry is owned by the image distributor.
- **Extracted program:** The library starts the program from the runtime root through a host launcher and forwards its output. The program is owned by its publisher.
- **HoneyGain service:** The extracted program contacts HoneyGain with the account details. The library forwards that traffic but does not inspect it.
- **Consuming host:** The host supplies configuration, HTTP transport, storage paths, logging, and platform execution.

## 🏗️ Architectural Style

The repository implements a hexagonal, port-and-adapter style. A single platform-independent library declares the ports for registry access, extraction, storage, process launching, logging, and execution, and each consuming host supplies the adapters at its own composition root.

```mermaid
graph TB
    subgraph Library["HoneyGain.ImageRuntime"]
        SVC[ImageRunner / BackgroundImageRunner]
        RC[RegistryClient]
        EX[ImageExtractor]
        PB[RuntimePlanBuilder]
        NR[NativeRuntimeExecutor]
        PR[ProotRuntimeExecutor]
        LOG[ImageRuntimeLog]
    end
    subgraph Host["Consuming host"]
        LAUNCH[IProcessLauncher]
        LOGHOST[IImageRuntimeLog]
        PATHS[IImageRuntimePaths]
    end
    SVC --> RC
    SVC --> EX
    SVC --> PB
    PB --> NR
    PB --> PR
    NR -.uses.-> LAUNCH
    PR -.uses.-> LAUNCH
    SVC -.uses.-> LOGHOST
    SVC -.uses.-> PATHS
```

The principal architecture boundaries are:
- **Library:** Holds the image pipeline and depends only on the .NET runtime, `NuciAPI.Client`, and `NuciLog.Core`. It must not reference a host application or a platform API.
- **Host:** Supplies the process launcher, storage paths, and logging, and depends on the library.
- **Composition root:** The host wires the concrete port implementations into the library services, so no library type resolves a host dependency.

## 🔄 Runtime Process

A host composes the library services and runs them continuously until cancellation.

```mermaid
flowchart TD
    Start[Host composition] --> Loop[BackgroundImageRunner.RunContinuouslyAsync]
    Loop --> Account[Retrieve a fresh account]
    Account --> Gather[ImageRunner.RunAsync]
    Gather --> Resolve[Resolve manifest and digest]
    Resolve --> Reuse{Digest already extracted?}
    Reuse -->|yes| Start[Start the image]
    Reuse -->|no| Extract[Download and extract layers]
    Extract --> Start
    Start --> Done{Running or failed?}
    Done -->|failed| Delay[Wait for the retry interval]
    Done -->|running| Observe[Wait for the image to exit]
    Observe --> Delay
    Delay --> Loop
```

The principal runtime sequence is:
1. The host composes settings, an `HttpClient`, a process launcher, an `IImageRuntimeLog`, and an `IImageRuntimePaths`.
2. `BackgroundImageRunner` retrieves a fresh account and invokes `ImageRunner` for every attempt.
3. `ImageRunner` resolves the latest digest, extracts layers only when the digest changed, builds a launch plan, and starts an executor, then waits for the image to exit and retries after the configured interval.

## 🧩 Components

| Component | Responsibility | Principal Dependencies | Lifetime or Ownership |
|-----------|----------------|------------------------|-----------------------|
| `ImageRunner` | Resolves, extracts, and starts one image, as `IImageRunner` | `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, `IImageRuntimePaths` | Created per run |
| `BackgroundImageRunner` | Retrieves a fresh account, repeats the run, and applies the retry interval, as `IBackgroundImageRunner` | `IImageRunner`, `IAccountSource`, `IImageRuntimeLog` | Created per host |
| `RegistryClient` | Speaks the Docker Registry HTTP API v2, as `IRegistryClient` | `HttpClient` | Created per host |
| `ImageExtractor` | Unpacks a layer into the runtime root with bounds, as `IImageExtractor` | `System.Formats.Tar` | Created per host |
| `RuntimePlanBuilder` | Builds the account arguments, the native request, the proot arguments, and the resolver configuration | `ImageRuntimePaths`, `RuntimeLoaderResolver` | Static |
| `NativeRuntimeExecutor` | Starts the image as a native Linux process, as `IRuntimeExecutor` | `IProcessLauncher`, `IImageRuntimeLog`, `INameServerSource` | Created per host |
| `ProotRuntimeExecutor` | Starts the image through a user-space chroot, as `IRuntimeExecutor` | `IProcessLauncher`, `IImageRuntimeLog` | Created per host |
| `ImageRuntimeLog` | Records structured lines and publishes progress, as `IImageRuntimeLog` | `ILogger` | Created per host |
| `LocalImageInventory` | Lists and removes stored image versions, as `ILocalImageInventory` | `IImageRuntimePaths` | Created per run |
| `JsonSettingsStore` | Persists settings in a JSON file, as `ISettingsStore` | File system | Created per host |
| `OrchestratorClient` | Retrieves the assigned account, as `IAccountSource` | `HttpClient`, `IImageRuntimeLog` | Created per host |

## 🗂️ Architectural Areas

### Configuration

Paths:
- `HoneyGain.ImageRuntime/Configuration`

Responsibilities:
- Hold the validated settings.
- Load and persist settings through a JSON store.

Boundary rules:
- The area must not reference a host or platform API.
- The store falls back to defaults for absent values.

### Registry

Paths:
- `HoneyGain.ImageRuntime/Registry`

Responsibilities:
- Build registry addresses.
- Resolve the platform manifest and stream layer blobs.

Boundary rules:
- The area depends only on the BCL and the supplied `HttpClient`.
- Every request is issued over HTTPS.

### Storage

Paths:
- `HoneyGain.ImageRuntime/Storage`

Responsibilities:
- Extract layers into the runtime root with bounds.
- List, resolve, and remove stored images.

Boundary rules:
- Extraction must reject entries that escape the runtime root.
- The area must not reference a host.

### Runtime

Paths:
- `HoneyGain.ImageRuntime/Runtime`

Responsibilities:
- Build the launch plan and arguments.
- Start the image natively or through proot.

Boundary rules:
- The area obtains processes only through `IProcessLauncher`.
- The area must not reference a host.

### Service

Paths:
- `HoneyGain.ImageRuntime/Service`

Responsibilities:
- Orchestrate one run and the continuous retry.
- Retrieve the assigned account.

Boundary rules:
- The area depends on the library ports.
- The area must not reference a host.

### Logging and Processes

Paths:
- `HoneyGain.ImageRuntime/Logging`
- `HoneyGain.ImageRuntime/Processes`

Responsibilities:
- Declare the logging, process, and execution ports.
- Implement the NuciLog-backed log and the diagnostics process wrapper.

Boundary rules:
- Logging types live in the `Logging` namespace.
- The process wrapper forwards output and termination.

## 💾 Data Architecture

The library owns three artefact kinds: the settings file, the extracted images, and the activity log. Images are keyed by the platform manifest digest so that an unchanged digest is reused.

```mermaid
flowchart LR
    Registry[Docker registry] -->|manifest| Digest[Platform digest]
    Digest -->|names| Directory[images/linux-ARCH-DIGEST]
    Registry -->|layers| Extract[ImageExtractor]
    Extract -->|files| Root[images/DIGEST/rootfs]
    Settings[image-runtime-settings.json] -->|arguments| Launch[RuntimePlanBuilder]
    Root --> Launch
    Launch -->|child process| Program[Extracted program]
    Program -->|output| Log[logs]
    Digest -->|recorded in| Pointer[images/current-image]
```

| Data or Store | Owner | Representation and Storage | Lifecycle or Consistency |
|---------------|-------|----------------------------|--------------------------|
| `ImageRuntimeSettings` | `JsonSettingsStore` | A camelCase JSON file in the configured directory | Written atomically through a temporary file; read on every run |
| Extracted image | `Storage` | A file tree under `images/ARCH-DIGEST/rootfs` | Created once per digest and reused while the digest is unchanged |
| Current image pointer | `ImageRunner` | A text file that holds the active image directory | Overwritten after each successful start |
| Activity log | `ImageRuntimeLog` | Host-configured `ILogger` destination | Appended per record |

## 🔌 Interfaces and Integrations

| Interface or Integration | Direction | Contract | Owner | Failure Semantics |
|--------------------------|-----------|----------|-------|-------------------|
| Docker Registry HTTP API v2 | Outbound | HTTPS token, manifest, and blob requests | `RegistryClient` | A non-success status raises an exception, which the loop retries |
| Extracted program | Outbound | A child process with the documented account arguments | `IRuntimeExecutor` | A start-up failure is reported and retried |
| Settings file | Bidirectional | A camelCase JSON document | `ISettingsStore` | A malformed file is ignored and the defaults apply |
| Activity log | Outbound | Structured records and progress events | `IImageRuntimeLog` | Logging never interrupts a run |
| Image extraction | Inbound | A layer stream plus its declared size | `IImageExtractor` | A bound violation aborts extraction |
| Registry access | Outbound | A token, a resolved manifest, and a layer stream | `IRegistryClient` | A non-success status raises an exception |
| Account retrieval | Outbound | A typed orchestrator request and a typed response | `IAccountSource` | An invalid response raises an exception |
| Process launch | Inbound | `IProcessLauncher.Start` with a `ProcessLaunchRequest` | `IProcessLauncher` | A launch failure propagates to the caller |
| Directory layout | Inbound | `IImageRuntimePaths`: image, log, and pointer locations | `IImageRuntimePaths` | A missing directory is created on demand |

## 🔀 Key Processes

### Image Resolution and Extraction

```mermaid
sequenceDiagram
    participant G as ImageRunner
    participant R as RegistryClient
    participant E as ImageExtractor
    participant F as FileSystem
    G->>R: RequestAccessTokenAsync
    R-->>G: Anonymous token
    G->>R: ResolveManifestAsync(architecture)
    R-->>G: Platform manifest and digest
    G->>F: Is the digest already extracted?
    alt New digest
        G->>R: OpenLayerAsync per layer
        R-->>G: Layer stream
        G->>E: ExtractLayerAsync
        E->>F: Files under the runtime root
    end
    G->>F: Write the current image pointer
```

The digest is resolved before the file system is inspected, so an unchanged digest skips the download, and the extraction writes into a directory named after the digest, so a partial extraction never damages the previous image.

### Image Execution

```mermaid
sequenceDiagram
    participant G as ImageRunner
    participant P as RuntimePlanBuilder
    participant X as IRuntimeExecutor
    participant C as Child process
    G->>P: Build(image directory)
    P-->>G: Runtime root
    G->>P: ApplyCredentials
    G->>X: Start(plan)
    X->>C: Spawn with arguments
    G->>C: WaitForStartup(20 seconds)
    alt Exited during start-up
        G->>G: Log the exit code and retry
    else Running
        G->>C: Observe until exit
    end
```

## 🧵 Cross-Cutting Concerns

### Security and Privacy

The trust boundary runs between the host and the Docker registry, and between the extracted program and HoneyGain. The library downloads over HTTPS only, bounds the manifest size, the extracted size, the entry count, and the compression ratio, canonicalises every archive entry against the runtime root, and rejects traversal. Credentials are passed to the program as arguments and environment variables and are never written to the activity log.

### Error Handling

Failures originate in the network, the account retrieval, the archive, the process launch, and the program itself. A network or orchestrator failure raises an exception that the background loop reports and retries after the interval. An archive violation aborts the extraction and leaves the previous image intact. A program that exits during the start-up window is reported with its exit code and retried. A cancellation request ends the loop cleanly.

### Observability

The library emits one signal: the activity log, through `IImageRuntimeLog`. It records the resolved digest, the per-layer progress, the extracted size, the selected execution mode, and the output of the program. It never records the credentials.

### Configuration

| Configuration Area | Source | Responsibility | Supersede or Secret Policy |
|--------------------|--------|----------------|---------------------------|
| Account and device | `ImageRuntimeSettings` | The device name and the orchestrator endpoint that yield the account | Supplied by the host; never logged |
| Registry endpoints | `ImageRuntimeSettings` | The registry host, the authentication host, the service name, the repository, and the tag | Defaults are compiled in |
| Scheduling | `ImageRuntimeSettings` | The retry interval | Supplied by the host |
| Extraction bounds | `ImageRuntimeSettings` | The largest extracted size and the largest entry count | Defaults are compiled in |

### Concurrency and Resource Use

The retry loop runs asynchronously and honours cancellation. The process output arrives on pool threads and is serialised by the log. The extractor runs on a pool thread because the tar reader is synchronous. The download stream is held open only for the duration of one layer.

## 🧭 Dependency Direction and Rules

The library is the stable centre, and every host depends on it. Ports declare what the library needs, and each host supplies the implementations at its composition root.

```mermaid
graph LR
    Host[Consuming host] --> Library[HoneyGain.ImageRuntime]
    Host --> Ports[Library ports]
    Ports -.implemented by.-> Host
    Library --> BCL[.NET Base Class Library]
```

The principal dependency rules are:
- `HoneyGain.ImageRuntime` must not reference a host application or a platform API.
- A host may reference `HoneyGain.ImageRuntime`.
- A library service receives its host dependency only through a constructor interface.

## 📦 External Dependencies

| Dependency | Responsibility | Integration Boundary | Architectural Consequence |
|------------|----------------|----------------------|--------------------------|
| `NuciAPI.Client` | Sends typed orchestrator requests and receives typed responses | `OrchestratorClient` | Keeps API request metadata and bearer authentication consistent |
| `NuciLog.Core` | Supplies the structured logging primitives | `ImageRuntimeLog`, logging keys and operations | Keeps the log compatible with the HoneyGain logging pipeline |
| `System.Formats.Tar` | Reads the layer archives | `ImageExtractor` | Avoids a third-party archive dependency |
| Docker Registry HTTP API v2 | Supplies the manifests and the layers | `RegistryClient` | The protocol is implemented directly because no container runtime is assumed |

## 🚀 Deployment and Operations

The library ships as a NuGet package that each host references and composes.

| Concern | Current Design | Architectural Consequence |
|---------|----------------|---------------------------|
| Process topology | In-process library plus a child process of the extracted program | The host supervises the program and owns the retry policy |
| Persistent state | The settings file, the image directory, and the activity log inside a host-supplied directory | Clearing that directory resets the stored images |
| Start-up | On demand by the host | The host decides when the retry loop runs |

## 🛡️ Compatibility Contracts

| Contract | Owner | Invariant | Verification | Change Policy |
|----------|-------|-----------|--------------|---------------|
| Settings shape | `JsonSettingsStore` | camelCase keys, including the device, account, registry, scheduling, and bounds keys | Round-trip and partial-file integration tests | A rename requires a migration, because the persisted file is user data |
| Container invocation | `RuntimePlanBuilder` | `tou-accept -email <address> -pass <password> -device <name>`, matching the published image | Unit tests that assert the exact argument order | A change follows a change in the published image |
| Digest directory name | `ImageRuntimePaths` | `linux-<architecture>-<digest>` | Unit tests | A change invalidates the stored images, which are then re-downloaded |

## ✅ Testing and Verification

`HoneyGain.ImageRuntime.UnitTests` verifies the deterministic behaviour: registry addressing, extraction, launch planning, and process abstractions. `HoneyGain.ImageRuntime.IntegrationTests` verifies configuration, registry handlers, extraction, persistence, logging, services, and end-to-end flows. `HoneyGain.ImageRuntime.ArchitectureTests` verifies package boundaries, public contracts, source conventions, project metadata, and structural security rules. A consuming host verifies its own platform composition separately.

Execute the principal automated verification with:

```bash
dotnet test HoneyGain.ImageRuntime.slnx
```

## ⚠️ Design Constraints

- **Host composition:** The library cannot start an image without a host-supplied process launcher and storage layout.
- **Platform execution:** Native and proot execution depend on host-provided binaries and paths, so their verification occurs in a consuming host.
- **Untrusted content:** Downloaded image content is untrusted input and must remain bounded during extraction.
- **Public contract:** The public types are consumed by external applications, so changes must preserve compatibility or follow a versioned migration.

## 🔧 Extension Points

### Runtime Executor

1. Implement `IRuntimeExecutor` for a new execution strategy.
2. Register the implementation at the host composition root.
3. Add unit tests that preserve the launch-plan contract.

A new executor must accept a `RuntimeLaunchPlan` and return an `IRuntimeExecution` that reports the output and the exit code.

### Process Launcher

1. Implement `IProcessLauncher` for a new process mechanism.
2. Supply it to the executor at the host composition root.
3. Preserve the `ProcessLaunchRequest` contract, including the argument order and the environment variables.

### Logging

1. Implement `IImageRuntimeLog` for a new logging backend.
2. Supply it to the services at the host composition root.
3. Preserve the progress-event and sensitive-key semantics.

## 🗺️ Source Map

| Area | Path |
|------|------|
| Library | `HoneyGain.ImageRuntime` |
| Unit tests | `HoneyGain.ImageRuntime.UnitTests` |
| Integration tests | `HoneyGain.ImageRuntime.IntegrationTests` |
| Architecture tests | `HoneyGain.ImageRuntime.ArchitectureTests` |
| Continuous integration | `.github/workflows` |

## 📚 Related Documentation

- [README.md](./README.md)
- [SECURITY.md](./SECURITY.md)
- [PRIVACY.md](./PRIVACY.md)
- [ROADMAP.md](./ROADMAP.md)
- [CONTRIBUTING.md](./CONTRIBUTING.md)
- [Documentation index](./docs/INDEX.md)
