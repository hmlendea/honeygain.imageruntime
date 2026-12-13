[![Donate](https://img.shields.io/badge/-%E2%99%A5%20Donate-%23ff69b4)](https://hmlendea.go.ro/funding)
[![Latest Release](https://img.shields.io/github/v/release/hmlendea/honeygain.imageruntime)](https://github.com/hmlendea/honeygain.imageruntime/releases/latest)
[![Build Status](https://github.com/hmlendea/honeygain.imageruntime/actions/workflows/dotnet.yml/badge.svg)](https://github.com/hmlendea/honeygain.imageruntime/actions/workflows/dotnet.yml)
[![Security Scan](https://github.com/hmlendea/honeygain.imageruntime/actions/workflows/security.yml/badge.svg)](https://github.com/hmlendea/honeygain.imageruntime/actions/workflows/security.yml)
[![NuGet](https://img.shields.io/nuget/v/HoneyGain.ImageRuntime)](https://nuget.org/packages/HoneyGain.ImageRuntime)
[![License](https://img.shields.io/github/license/hmlendea/honeygain.imageruntime)](https://github.com/hmlendea/honeygain.imageruntime/blob/master/LICENSE)

# HoneyGain Image Runtime

HoneyGain Image Runtime is a .NET library that resolves, extracts, stores, and executes HoneyGain OCI/Docker image content for consuming client applications.

## 📑 Table of Contents

- [Capabilities](#capabilities)
- [Use Cases](#use-cases)
- [Usage](#usage)
- [Known Limitations](#known-limitations)
- [Installation](#installation)
  - [Package Manager Installation](#package-manager-installation)
- [Configuration](#configuration)
  - [Configuration Files](#configuration-files)
  - [Settings](#settings)
  - [Secret Management](#secret-management)
- [Compatibility](#compatibility)
- [Integrations](#integrations)
- [Privacy and Data](#privacy-and-data)
- [Development](#development)
  - [Requirements](#requirements)
  - [Setup](#setup)
  - [Build](#build)
  - [Test](#test)
  - [Integration Tests](#integration-tests)
  - [Static Analysis](#static-analysis)
  - [Dependencies](#dependencies)
- [GitHub Actions](#github-actions)
- [Project Structure](#project-structure)
  - [Projects and Packages](#projects-and-packages)
  - [Directories](#directories)
- [Architecture](#architecture)
- [Roadmap](#roadmap)
- [Documentation](#documentation)
- [API Reference](#api-reference)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [Code of Conduct](#code-of-conduct)
- [Security](#security)
- [Support](#support)
- [Project Engagement](#project-engagement)
- [License](#license)

## ✨ Capabilities

- Resolve Docker Registry HTTP API v2 manifests and download image layers.
- Extract image layers into bounded, digest-keyed local storage.
- Build native or proot runtime launch plans for extracted images.
- Execute images through host-provided process-launching and logging ports.
- Persist runtime settings atomically and reuse an already extracted image digest.

## 🎯 Use Cases

- **Client integration:** Embed the library in a HoneyGain client and supply platform-specific process, storage, and logging adapters.
- **Image lifecycle:** Resolve, extract, cache, and execute the configured HoneyGain image.
- **Runtime supervision:** Run the image continuously with account retrieval and retry handling.

## 🚀 Usage

Install the package and compose the library ports in the consuming host. A minimal package reference is:

```xml
<PackageReference Include="HoneyGain.ImageRuntime" Version="1.0.0" />
```

The host supplies an `HttpClient`, `IProcessLauncher`, `IImageRuntimePaths`, logging, account credentials, and runtime settings, then invokes `IImageRunner` or `IBackgroundImageRunner`. See [Quick start](docs/quick-start.md), [Architecture Documentation](ARCHITECTURE.md), and the [API reference](docs/api-reference/INDEX.md) for the composition contracts.

## ⚠️ Known Limitations

- The library requires a consuming host to provide platform-specific process launching, storage paths, logging, and account retrieval.
- The extracted image and its program remain untrusted input; archive bounds and path checks must not be disabled.
- Native execution depends on the Linux process environment supplied by the consuming host.

## 📦 Installation

[![Obtain it from NuGet](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/nuget.png)](https://nuget.org/packages/HoneyGain.ImageRuntime)
[![Obtain it from GitHub](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/github.png)](https://github.com/hmlendea/honeygain.imageruntime/releases)

### Package Manager Installation

```bash
dotnet add package HoneyGain.ImageRuntime
```

Or, via the `Package Manager Console`:
```powershell
Install-Package HoneyGain.ImageRuntime
```

## ⚙️ Configuration

The host configures the registry, image, orchestrator, retry, extraction, logging, and execution settings through `ImageRuntimeSettings`. Account e-mail and password values are runtime-only and are excluded from JSON serialisation.

### Configuration Files

| File | Scope | Purpose |
|------|-------|---------|
| `image-runtime-settings.json` | Consuming host | Persists validated runtime settings in the host-provided private application directory. |

### Settings

The subsequent settings are recognised:
| Section | Key | Type | Default | Required | Description |
|---------|-----|------|---------|----------|-------------|
| Registry | `registryHost` | string | `registry-1.docker.io` | No | Registry manifest and blob host. |
| Registry | `imageRepository` | string | `honeygain/honeygain` | No | Image repository. |
| Registry | `imageTag` | string | `latest` | No | Tag resolved on each run. |
| Orchestrator | `orchestratorUrl` | string | empty | Yes | Account-assignment API base URL. |
| Orchestrator | `orchestratorApiKey` | string | empty | Yes | Bearer credential for account assignment. |
| Runtime | `deviceName` | string | empty | Yes | Device identity sent to the orchestrator and image. |
| Runtime | `isAutoStartEnabled` | boolean | `false` | No | Enables automatic starts. |
| Runtime | `isGatheringEnabled` | boolean | `false` | No | Records the owner's gathering intent. |
| Runtime | `maximumExtractedBytes` | integer | `4294967296` | No | Maximum extracted layer size. |
| Runtime | `maximumArchiveEntries` | integer | `200000` | No | Maximum entries per layer. |
| Runtime | `retryIntervalMinutes` | integer | `10` | No | Delay after failure or process exit. |

### Secret Management

Store the orchestrator API key in the consuming host's protected configuration. Account e-mail and password are returned for a run and must not be written to logs or persisted settings.

## 🧩 Compatibility

| Component | Supported Versions | Notes |
|-----------|--------------------|-------|
| .NET | 10.0 | The library and test projects target `net10.0`. |
| Docker Registry HTTP API | v2 | Used for anonymous token, manifest, and layer requests. |

## 🔌 Integrations

| Integration | Compatibility | Purpose | Required |
|-------------|---------------|---------|----------|
| Docker Registry HTTP API v2 | HTTPS registry endpoints | Resolves manifests and downloads image layers. | Yes |
| HoneyGain image runtimes orchestrator | Configured host endpoint | Assigns account credentials to the configured device. | Yes |
| HoneyGain program in the image | Extracted image runtime | Runs the gathered account workload. | Yes |
| Consuming host | `IProcessLauncher`, `IImageRuntimePaths`, and logging ports | Supplies platform-specific execution and storage. | Yes |

## 🛡️ Privacy and Data

HoneyGain Image Runtime processes the configured image digest, extracted image files, activity logs, device name, and account details required by the consuming host and extracted program.

For the detailed description of how the application handles privacy and personal data, see the [Privacy Statement](./PRIVACY.md).

| Data | Purpose | Storage | Retention | Optional |
|------|---------|---------|-----------|----------|
| Account credentials | Run the extracted HoneyGain program | Host-controlled runtime process and configuration | Until the host removes them or the run ends | No |
| Image and digest | Resolve, cache, and execute the selected image | Host-provided image storage | Until the host removes them | No |
| Activity log | Diagnose image download and execution | Host-provided logging destination | Host-controlled | No |

## 🛠️ Development

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Setup

```bash
git clone https://github.com/hmlendea/honeygain.imageruntime.git
cd honeygain.imageruntime
dotnet restore HoneyGain.ImageRuntime.slnx
```

### Build

```bash
dotnet build HoneyGain.ImageRuntime.slnx
```

### Test

```bash
dotnet test HoneyGain.ImageRuntime.slnx
```

### Integration Tests

Run the integration suite with the complete solution test command. It exercises the configured registry, storage, runtime, service, and logging boundaries represented by `HoneyGain.ImageRuntime.IntegrationTests`.

### Static Analysis

The security workflow checks vulnerable packages and runs CodeQL analysis for C# source. Reproduce the package check locally with:

```bash
dotnet list HoneyGain.ImageRuntime.slnx package --vulnerable --include-transitive
```

### Dependencies

| Package | Version | Scope | Purpose |
|---------|---------|-------|---------|
| `NuciAPI.Client` | 1.2.4 | Runtime | Account-assignment API requests. |
| `NuciLog.Core` | 3.1.2 | Runtime | Logging abstractions. |
| `Microsoft.CodeAnalysis.CSharp` | 5.12.0 | Development | Source and semantic convention analysis. |
| `Moq` | 4.21.0 | Development | Unit-test doubles. |
| `NUnit` | 5.0.0 | Development | Test framework. |
| `TngTech.ArchUnitNET.NUnit` | 0.13.5 | Development | Architecture rules. |

## ⚙️ GitHub Actions

| Workflow | Purpose | What it does |
|----------|---------|--------------|
| [ .NET ](https://github.com/hmlendea/honeygain.imageruntime/blob/master/.github/workflows/dotnet.yml) | Build and test | Restores, builds, and tests the solution on pushes and pull requests to `master`. |
| [ Security ](https://github.com/hmlendea/honeygain.imageruntime/blob/master/.github/workflows/security.yml) | Security analysis | Checks vulnerable packages and runs CodeQL analysis on pushes, pull requests, and a weekly schedule. |
| [ GitHub Release ](https://github.com/hmlendea/honeygain.imageruntime/blob/master/.github/workflows/github-release.yml) | GitHub package release | Packs the library and uploads the NuGet package to the published GitHub release. |
| [ NuGet.org Release ](https://github.com/hmlendea/honeygain.imageruntime/blob/master/.github/workflows/nuget-release.yml) | NuGet package publication | Packs the library and publishes it to NuGet.org through trusted publishing. |

## 🗂️ Project Structure

The solution contains the library and separate unit, integration, and architecture-test projects.

### Projects and Packages

| Project | Type | Purpose |
|---------|------|---------|
| `HoneyGain.ImageRuntime` | .NET library | Registry, extraction, storage, runtime, service, logging, and process contracts. |
| `HoneyGain.ImageRuntime.UnitTests` | NUnit test project | Unit tests for library behaviour. |
| `HoneyGain.ImageRuntime.IntegrationTests` | NUnit test project | Integration tests across runtime boundaries. |
| `HoneyGain.ImageRuntime.ArchitectureTests` | NUnit test project | Dependency and source-convention tests. |

### Directories

| Directory | Purpose |
|-----------|---------|
| `HoneyGain.ImageRuntime/Configuration` | Settings models and persistence. |
| `HoneyGain.ImageRuntime/Registry` | Registry addresses, manifests, authentication, and layer access. |
| `HoneyGain.ImageRuntime/Runtime` | Runtime plans, environment variables, and executors. |
| `HoneyGain.ImageRuntime/Service` | Image orchestration, account retrieval, and retry handling. |
| `HoneyGain.ImageRuntime/Storage` | Layer extraction and local image inventory. |
| `docs/` | Architecture, behaviour, flow, configuration, and maintenance documentation. |

## 🏗️ Architecture

HoneyGain Image Runtime implements a platform-independent hexagonal library with registry, storage, runtime, service, logging, and process ports.

See the [Architecture Documentation](./ARCHITECTURE.md) for the system context, principal components, runtime processes, ownership boundaries, dependencies, constraints, and extension points.

## 🗺️ Roadmap

See [ROADMAP.md](./ROADMAP.md) for planned work and forthcoming changes.

## 📚 Documentation

The repository contains detailed documentation for contributors and consuming hosts.

| Resource | Description |
|----------|-------------|
| [Quick start](./docs/quick-start.md) | Build, test, and host-integration orientation. |
| [Configuration](./docs/configuration.md) | Persisted settings, defaults, and validation. |
| [Architecture](./docs/architecture.md) | Component boundaries and runtime topology. |
| [Flows](./docs/flows/startup-and-execution.md) | Startup, image resolution, persistence, and retry flows. |
| [Troubleshooting](./docs/troubleshooting.md) | Common runtime and development symptoms. |

## 🌐 API Reference

See the [API reference](./docs/api-reference/INDEX.md) for public contracts grouped by configuration, logging, processes, registry, runtime, services, and storage.

## 🩺 Troubleshooting

See [Troubleshooting Guide](./docs/troubleshooting.md) for diagnostic procedures and resolutions to recurring problems.

## 🤝 Contributing

You are welcome to submit any suggestion, feedback, or modification to this project.

When doing so, please:
- Maintain cross-platform compatibility
- Preserve the existing public contract unless a breaking change is intentional
- Submit focused pull requests that conform to the existing code style
- Maintain your branch synchronised with `master`
- Revise the documentation when functionality changes
- Properly test all modifications, including edge cases and error conditions
- Include tests for additional or modified functionality
- Raise a new [issue](https://github.com/hmlendea/honeygain.imageruntime/issues) for problems or suggestions

See the [Contributing Guidelines](./CONTRIBUTING.md) for details on how to report issues, suggest enhancements, and submit changes.

## 📜 Code of Conduct

See the [Code of Conduct](./CODE_OF_CONDUCT.md) for the standards of conduct expected in all project spaces.

## 🔒 Security

HoneyGain Image Runtime receives security reports through the coordinated disclosure process described in the repository policy.

For information on reporting security vulnerabilities, see the [Security Policy](./SECURITY.md).

## 💬 Support

For support, please [open an issue](https://github.com/hmlendea/honeygain.imageruntime/issues).

## 💝 Project Engagement

Discovered a problem with HoneyGain Image Runtime or have a suggestion for it? [Open an issue](https://github.com/hmlendea/honeygain.imageruntime/issues)!

If you find this project useful, consider [funding it](https://hmlendea.go.ro/funding) or starring ⭐️ it on GitHub!

[![Donate](https://raw.githubusercontent.com/hmlendea/readme-assets/master/donate_generic.png)](https://hmlendea.go.ro/funding)

## 📄 License

This project is being distributed under the `GNU General Public License v3.0` or later.
See [LICENSE](./LICENSE) for additional information.