# Logging

## Framework and destination

The host configures `NuciLogger` with the required level, file output, tolerated write failures, and log destination. The runtime exposes progress in memory and leaves the sink lifecycle to the host.

## Operations and fields

Operations include image resolution, image download, image execution, image retention, and general image runtime activity. Structured fields include repository, tag, platform, digest, layer number/count, byte count, exit code, retry interval, and removed image count.

## Sensitive data

Runtime credentials are passed to the extracted program but are not written to the activity log. Changes to logging must preserve this privacy boundary.

## Failure semantics

A log write is configured to be tolerated. Logging failure must not terminate downloading, extraction, or process supervision.
