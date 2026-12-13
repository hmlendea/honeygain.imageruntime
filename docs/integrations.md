# Integrations

| Integration | Direction | Purpose | Required |
|---|---|---|---|
| Docker Registry HTTP API v2 | Outbound | Anonymous token, manifest resolution, and layer downloads. | Yes |
| Extracted program | Child process | Runs the HoneyGain workload with host-supplied runtime values. | Yes |
| Host platform services | Local platform | Process launching, storage, logging, and host-specific execution. | Yes |

Registry requests use HTTPS and bearer authentication after the anonymous token request. The image runtime does not implement a public HTTP server or controller API. Runtime credentials are supplied by the host or by a separate client package.
