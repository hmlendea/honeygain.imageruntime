# User operations

## Configure

The host loads persisted settings, validates them on save, and writes the JSON file. Runtime credentials are supplied by the host and are not persisted by the image runtime store.

## Start and stop

The host sends explicit start or stop actions to its foreground service. Start records the owner's gathering intent; stop clears that intent and cancels the service token.

## Recover

When gathering remains enabled and the image stops, the service retries continuously until the image runs or the owner turns the toggle off.

## Observe

The host shows running state and recent log summaries. Clearing the log removes current and rotated log files.
