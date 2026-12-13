# Configuration

`JsonSettingsStore` reads `image-runtime-settings.json` from the host application directory. Reads begin with compiled defaults, then merge valid persisted values. Writes use a temporary file followed by replacement.

## Persisted settings

| Key | Default | Purpose |
|---|---|---|
| `registryHost` | `registry-1.docker.io` | Registry manifest and blob host. |
| `registryAuthenticationHost` | `auth.docker.io` | Anonymous token host. |
| `registryServiceName` | `registry.docker.io` | Token service query value. |
| `imageRepository` | `honeygain/honeygain` | Image repository. |
| `imageTag` | `latest` | Tag resolved on each run. |
| `deviceName` | empty | Device identity passed to the image. |
| `emailAddress` | runtime-only | Account e-mail passed to the image. |
| `password` | runtime-only | Account password passed to the image. |
| `isAutoStartEnabled` | `false` | Enables boot and update starts. |
| `isGatheringEnabled` | `false` | Records the owner's gathering intent. |
| `maximumExtractedBytes` | `4294967296` | Extraction size limit. |
| `maximumArchiveEntries` | `200000` | Per-layer entry limit. |
| `maximumLogLines` | `400` | Main-screen log limit. |
| `retryIntervalMinutes` | `10` | Delay after failure or process exit. |

`emailAddress` and `password` are runtime-only properties and are excluded from JSON serialisation.

## Validation

`ImageRuntimeSettings.Validate` requires valid registry and image values, positive extraction limits, positive log-line and retry values, and a device name.
