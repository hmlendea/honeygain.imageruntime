# Settings and persistence

1. `Image RuntimePlatform.CreateSettingsStore` creates a `JsonSettingsStore` rooted in Android private files.
2. `Load` copies defaults and merges a readable JSON document.
3. `SettingsActivity` maps input controls to `Image RuntimeSettings`.
4. `Validate` rejects incomplete identity, endpoint, API key, and unsafe numeric values.
5. `Save` serialises camelCase JSON to a temporary file and replaces the target.
6. The next service start loads the new values; account credentials remain runtime-only.
