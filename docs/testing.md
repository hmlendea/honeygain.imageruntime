# Testing

## Test projects

- `HoneyGain.ImageRuntime.Core.UnitTests` tests settings, registry addressing and parsing, platform mapping, launch plans, extraction bounds, and local image inventory with isolated doubles.
- `HoneyGain.ImageRuntime.Core.IntegrationTests` tests file persistence, registry HTTP exchanges, layer extraction, runtime execution, logging, retries, and the end-to-end core pipeline.
- `HoneyGain.ImageRuntime.ArchitectureTests` checks project boundaries, naming, formatting, error handling, logging, serialisation, security conventions, and test-source rules with Roslyn and ArchUnit.NET.

## Commands

```bash
dotnet test HoneyGain.ImageRuntime.Core.UnitTests/HoneyGain.ImageRuntime.Core.UnitTests.csproj
dotnet test HoneyGain.ImageRuntime.Core.IntegrationTests/HoneyGain.ImageRuntime.Core.IntegrationTests.csproj
dotnet test HoneyGain.ImageRuntime.ArchitectureTests/HoneyGain.ImageRuntime.ArchitectureTests.csproj
dotnet test HoneyGain.ImageRuntime.slnx
```

The Android activities, foreground service, notification permission, battery exemption, APK installation, native proot loading, and device-specific process behaviour require manual validation on a physical or emulated Android device.
