# Changelog

## [1.0.0] - 2026-11-26

### Added
- `AppUpdateChecker`: checks at launch whether a newer version exists and raises `UpToDate`, `UpdateAvailable`, `UpdateRequired` or `CheckFailed`. Shows no UI.
- Android: Google Play In-App Updates (`PlayStoreUpdater`, own assembly compiled only with the define `MUP_PLAY_APPUPDATE`). Immediate flow for required updates, Flexible background download with progress and restart for optional ones, resume of an interrupted update.
- iOS: App Store lookup (`AppStoreLookup`) and redirect to the App Store page.
- `UpdatePolicy` (`minimumVersion` / `latestVersion`) through the inspector or `SetPolicy`, and `treatAllUpdatesAsRequired` to make every update blocking.
- `blockIfCheckFails` to report a failed check as blocking.
- Editor simulation (`editorSimulation`).
- EditMode tests for the version comparison and decision rules.
- Samples: **Basic** (update prompt prefab and scene) and **Firebase Policy** (reads `config/app` from Firestore through the Requests package).
- Documentation: README, `Docs/UpdateStrategies.md`, `Docs/FirebaseSetup.md`, `Docs/Testing.md`.
