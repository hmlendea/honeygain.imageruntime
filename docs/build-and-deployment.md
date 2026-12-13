# Build and deployment

## Local build

Requirements are the .NET 10 SDK, Android workload, JDK 17, and Android SDK platform 36. The project targets the framework configured by the project file.

```bash
dotnet workload install android
dotnet build HoneyGain.ImageRuntime.slnx
dotnet publish HoneyGain.ImageRuntime/HoneyGain.ImageRuntime.csproj -c Release
```

The project publishes an APK and packages the native runtime assets supplied by the host project.

## Continuous integration

`.github/workflows/dotnet.yml` restores, builds, and tests the solution on pushes and pull requests to `master`.

`.github/workflows/security.yml` checks vulnerable packages, runs CodeQL analysis over C# source, and publishes results on pushes, pull requests, and a weekly schedule.

`.github/workflows/github-release.yml` publishes the release artefact when a GitHub release is published.

## Runtime deployment

Install the release artefact on the supported host, configure runtime settings and credentials, and enable the image runtime. Application data is private to the host package and is cleared by host data deletion or uninstall.
