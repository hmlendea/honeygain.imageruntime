# Invariants

- The core project does not reference Android APIs.
- Only one continuous image runtime run is active per application process.
- The active image is selected by the `current-image` pointer when it resolves.
- A new image is extracted into its own digest-labelled directory before older images are removed.
- Archive destinations must remain inside the image runtime root.
- Extraction observes maximum total bytes, maximum entries per layer, and a maximum compression ratio.
- The expected entry point is `app/honeygain` under the extracted root.
- The process receives host-supplied runtime values in the documented argument order and environment variable names.
- Cancellation stops waiting, retries, and the foreground service without treating cancellation as an error.
- The gathering intent is persisted and is changed only by the owner's toggle.
- Settings files use camelCase keys and tolerate missing keys by applying defaults.
- Logging failure does not interrupt the image runtime.
- Credentials must not be persisted in logs.
