# Repository overview

## Purpose

The repository builds an Android APK that runs the HoneyGain image without Docker. It contains a platform-independent image runtime core, an platform host, and three automated test projects.

## Entry points

- `HoneyGain.ImageRuntime/MainActivity.cs` displays status, controls start and stop, requests permissions, and shows recent logs.
- `HoneyGain.ImageRuntime/SettingsActivity.cs` edits the device name, orchestrator settings, retry interval, and automatic-start preference.
- `HoneyGain.ImageRuntime/Platform/Image RuntimeForegroundService.cs` owns the background lifetime.
- `HoneyGain.ImageRuntime/BootReceiver.cs` starts the service after boot or application update when configured.
- `HoneyGain.ImageRuntime.Core/Service/ImageImage Runtime.cs` performs one image resolve, extract, and start operation.

## Scope

The application owns registry access, archive extraction, local image retention, process supervision, settings persistence, and Android integration. The extracted HoneyGain program and HoneyGain service remain external dependencies.

## Project map

| Project | Target | Responsibility |
|---|---|---|
| `HoneyGain.ImageRuntime.Core` | `net10.0` | Platform-independent image runtime logic. |
| `HoneyGain.ImageRuntime` | `net10.0-android` | Android UI, service, process launcher, and native proot libraries. |
| `HoneyGain.ImageRuntime.Core.UnitTests` | `net10.0` | Isolated core tests. |
| `HoneyGain.ImageRuntime.Core.IntegrationTests` | `net10.0` | File, HTTP, extraction, runtime, and pipeline integration tests. |
| `HoneyGain.ImageRuntime.ArchitectureTests` | `net10.0` | Roslyn and ArchUnit.NET repository fitness tests. |
