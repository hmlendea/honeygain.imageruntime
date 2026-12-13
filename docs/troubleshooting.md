# Troubleshooting

| Symptom | Likely cause | Resolution |
|---|---|---|
| The image does not start | Required registry, image, or host runtime settings are missing. | Complete settings and validate before starting the image runtime. |
| The image is unsupported | Device architecture is not mapped to `arm64`, `arm`, or `amd64`. | Use a supported host architecture. |
| Extraction stops with a safety error | Layer exceeds byte, entry, path, or compression limits. | Inspect the image and configured limits; do not disable bounds without review. |
| The process repeatedly restarts | The child process exits or fails during the startup window. | Inspect the raw activity log and verify image/runtime compatibility. |
| No recent log is shown | The log file is absent, empty, unreadable, or has been cleared. | Start a run and refresh the host presentation. |
