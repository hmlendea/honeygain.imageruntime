# Startup and execution

1. The host requests the foreground service.
2. The service loads `image-runtime-settings.json` and validates settings.
3. The host composes logging, HTTP, registry, extractor, runtime, and background services.
4. `BackgroundImageRunner` calls `ImageRunner` repeatedly while gathering remains enabled.
5. The image is resolved, extracted if necessary, launched through the selected executor, and supervised.
6. Progress and child output reach the host log and presentation layer.
7. Cancellation disposes the runtime and clears progress state.
