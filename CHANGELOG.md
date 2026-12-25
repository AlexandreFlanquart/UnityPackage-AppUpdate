# Changelog

## [1.0.1] - 2026-12-25

### Added
- Documentation: when to fill in `iosAppId`, how to see the logs of a build, how to test the failure paths (`Docs/Testing.md`).
- EditMode tests for `AppUpdateChecker` (with a fake store) and for the Google Play flow results.
- A minimum version that cannot be read (`v1.2.0`) logs a warning. It used to be ignored in silence.

### Changed
- When the store does not answer, the version policy decides first: `UpdateRequired` below `minimumVersion`, `UpdateAvailable` below `latestVersion` unless `blockIfCheckFails` is ticked. `CheckFailed` is raised in the other cases.
- Android: a flexible download that is cancelled or cut raises `UpdateCanceled`.
- Android: Google Play has 10 seconds to answer, then the check counts as failed (already the case on iOS).

### Fixed
- A required update could be skipped when the store was unreachable.
- `SetPolicy` called before the checker's `Awake` (inactive object) was replaced by `defaultPolicy`.
- `CheckAsync` called while a check is running no longer raises a second result: it waits for the first one.
- A checker destroyed during a check or a download no longer raises events nor opens the store.
- Android: an interrupted flexible download never ended, which left the prompt without an answer.
- Android: after the player cancelled the Google screen, "Update" opened the Play Store page instead of the Google screen.
- Android: a second tap on "Update" while an update runs opened the Play Store page.
- README example: handlers are removed in `OnDisable`, and a cancelled optional update stays optional.
- **Firebase Policy** sample: also references `MyUnityPackage.Requests.Core`, where UserBackend 1.0.3 moves `IFirestoreData`. It still compiles with 1.0.2.
- Orphan `Samples.meta` removed.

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
