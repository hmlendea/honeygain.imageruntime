# Core services

`ImageRunner` obtains a registry token, resolves the platform manifest, downloads and extracts missing layers, starts the image, records the active image, and prunes older images. `BackgroundImageRunner` repeats the image run and supervises the running execution.

The services communicate through `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, `IImageRuntimeLog`, and `IImageRuntimePaths`. This makes network, archive, process, and filesystem behaviour replaceable in tests.
