# Dependencies

## Project dependencies

The production project is independent and test projects reference it. The architecture-test project embeds production and test sources so its Roslyn conventions inspect the repository as built.

## Direct packages

| Package | Project | Purpose |
|---|---|---|
| `NuciLog.Core` 3.1.2 | Production and integration tests | Logging abstractions. |
| `NuciLog` 1.2.5 | Integration tests | File logger and test logging. |
| `NuciWeb.HTTP` 1.7.2 | Consuming host | Host-configured HTTP client creation. |
| `System.Formats.Tar` | Framework | OCI layer archive reading. |
| `TngTech.ArchUnitNET.NUnit` 0.13.5 | Architecture tests | Dependency and architecture rules. |
| `Microsoft.CodeAnalysis.CSharp` 5.12.0 | Architecture tests | Source and semantic convention analysis. |
| `NUnit` 5.0.0 | Test projects | Test framework. |
| `Moq` 4.21.0 | Unit tests | Test doubles. |

Native proot libraries are included under the production assets and packaged for the `arm64-v8a` ABI.
