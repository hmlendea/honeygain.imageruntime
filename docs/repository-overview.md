# Repository overview

## Purpose

The repository builds the HoneyGain image runtime library and host integration. It contains platform-independent image runtime logic and automated test projects.

## Entry points

- The host composition root creates the HTTP client, registry, extractor, executor, logger, paths, and platform.
- `HoneyGain.ImageRuntime/Service/ImageRunner.cs` performs one image resolve, extract, and start operation.
- `HoneyGain.ImageRuntime/Service/BackgroundImageRunner.cs` owns continuous retry supervision.

## Scope

The application owns registry access, archive extraction, local image retention, process supervision, settings persistence, and host integration. Runtime credentials are supplied by the host. The extracted program and HoneyGain service remain external dependencies.
