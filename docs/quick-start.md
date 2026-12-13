# Quick start

## Use the library

1. Install `HoneyGain.ImageRuntime` from NuGet.
2. Create `ImageRuntimeSettings` with registry, image, retry, extraction, and host-supplied runtime values.
3. Compose the registry client, extractor, executor, logger, paths, and platform implementation.
4. Invoke `IImageRunner` or `IBackgroundImageRunner`.

The consuming host supplies runtime credentials when the image launch plan is built. These values are not stored in `image-runtime-settings.json`.

## Build locally

Install the .NET 10 SDK, then run:

```bash
dotnet build HoneyGain.ImageRuntime.slnx
dotnet test HoneyGain.ImageRuntime.slnx
```

See [build and deployment](./build-and-deployment.md) and [testing](./testing.md) for separate commands and CI behaviour.
