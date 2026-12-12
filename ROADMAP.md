# HoneyGain Image Runtime Roadmap

This roadmap covers planned evolution of the shared HoneyGain image runtime across the next two quarters. Priorities are indicative rather than committed, and the active migration is intentionally separated from changes to the consuming applications.

## 📑 Table of Contents

- [Current Focus](#current-focus)
- [Planned Labour](#planned-labour)
  - [Near-Term Horizon](#near-term-horizon)
  - [Mid-Term Horizon](#mid-term-horizon)
  - [No Fixed Horizon](#no-fixed-horizon)
- [Objectives](#objectives)
- [Dependencies and Risks](#dependencies-and-risks)
- [Out of Scope](#out-of-scope)
- [Contribution](#contribution)
- [Support](#support)

## 🎯 Current Focus

- **In Progress**: Publish the first stable `HoneyGain.ImageRuntime` NuGet package and preserve the public contracts required by both existing clients (Q4 2026)
- **Planned**: Adopt the published package in the Linux collector and Android gatherer after publication (Q1 2027)

## 🗺️ Planned Labour

### Near-Term Horizon

- Review the public API against both consuming repositories before the first release.
- Publish the package and verify the resulting artefact and dependency graph.

### Mid-Term Horizon

- Migrate both consuming applications without changing them before package publication.
- Add compatibility guidance and versioned API checks for subsequent releases.

### No Fixed Horizon

- Reuse unchanged image layers across consecutive digests.
- Add resumable layer downloads and richer extraction diagnostics.

## 🧱 Objectives

| Objective | Target Period | Result | Status |
|-----------|---------------|--------|--------|
| Initial package | Q4 2026 | Shared image handling is available as `HoneyGain.ImageRuntime` | In Progress |
| Client migration | Q1 2027 | Linux and Android clients consume the published package | Planned |
| Layer reuse | Q1 2027 | Consecutive images reuse unchanged layers | Planned |

## ⚠️ Dependencies and Risks

- The package must preserve the public contracts required by both existing clients — a contract mismatch could delay migration — compare both source repositories before publication.
- Native execution depends on the consuming host's Linux process environment — a host adapter may fail at launch — keep execution behind `IRuntimeExecutor` and `IProcessLauncher`.
- Downloaded image content remains untrusted input — extraction can consume excessive resources — preserve the archive bounds and path checks.

## 🚫 Out of Scope

- Changing either collector or gatherer before the library is published.
- Bundling the HoneyGain image or its binaries.
- Managing HoneyGain accounts or circumventing HoneyGain terms of service.

## 🤝 Contribution

External contributions are welcome. Propose roadmap refinements or implementation suggestions via repository [issues](https://github.com/hmlendea/honeygain-image-runtime/issues) and focused pull requests aligned with current priorities.

## 💬 Support

For roadmap questions, proposals, or clarifications, [open an issue](https://github.com/hmlendea/honeygain-image-runtime/issues).
