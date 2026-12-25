# Testing

## Editor (all platforms)

The store APIs do not answer inside the Editor, so the checker simulates the result.

1. Open the **Basic** sample scene (`AppUpdateSample`).
2. Select the `AppUpdateChecker` and choose `editorSimulation`: `UpToDate`, `Optional`, `Required`, `CheckFailed`.
3. Enter Play mode.

| Simulation | Expected |
|---|---|
| `UpToDate` | No prompt. |
| `Optional` | Prompt with "Update" and "Later". |
| `Required` | Prompt with "Update" only. |
| `CheckFailed` | With `blockIfCheckFails` ticked: retry prompt. Unticked: no prompt. With a `defaultPolicy.minimumVersion` above `Application.version`: prompt with "Update" only, in both cases. |

`Required` and `Optional` are simulated whatever the version policy says; `UpToDate` and `CheckFailed` still apply the policy (a `defaultPolicy.minimumVersion` above `Application.version` yields `Required`). The EditMode tests cover the decision rules: **Window > General > Test Runner > EditMode > MyUnityPackage.AppUpdate.EditorTests**.

Clicking "Update" in the Editor only logs the store URL (there is none for the Editor platform).

## Android

In-app updates only work on a build installed from Google Play, by an account that owns the app. The Editor and an APK installed by hand never see an update.

Use [internal app sharing](https://developer.android.com/guide/playcore/in-app-updates/test):

1. Upload build **A** (lower `versionCode`) and install it from its internal sharing link.
2. Upload build **B** (higher `versionCode`, **same application id and signing key**) and open its sharing link, but do **not** install it from the Play page.
3. Launch build A from the launcher.

Checks:

- Policy empty and `treatAllUpdatesAsRequired` ticked: the Immediate Google screen appears. Press Back: your required prompt must come back. Press "Update" again: the Google screen must appear again, not the Play Store page.
- `treatAllUpdatesAsRequired` unticked: the update downloads in the background, `DownloadProgress` moves, then `DownloadCompleted` shows the restart button. Press "Update" twice: the Play Store page must not open.
- Same setup, network cut or download cancelled from the Play Store app: `UpdateCanceled` is raised, not `DownloadCompleted`. Press "Update" again: the download must restart, not the Play Store page.
- Kill the app during an Immediate update and relaunch: the flow must resume.

The Play priority is not supported for internal app sharing uploads, and this package does not use it.

Read the logs with `adb logcat -s Unity` and look for `AppUpdateChecker` and `PlayStoreUpdater`. In a build, `MUPLogger` only prints warnings and errors by default: set `MUPLogger.MinimumLevel = MUPLogger.LogLevel.Info` at startup to see every step.

## iOS

A development or TestFlight build with a **lower** `CFBundleShortVersionString` than the live App Store version is needed for the lookup path.

- Lookup path: install an older build whose bundle id matches a published app. `StoreVersion` should show the live version and `Optional` (or `Required` with `treatAllUpdatesAsRequired`) should be raised. An unpublished bundle id returns no result, which counts as "no update".
- Policy path (works for unpublished apps): set `defaultPolicy.minimumVersion` above `Application.version` (or `ios_minimum_version` in Firestore) and launch: `UpdateRequired` must fire and "Update" must open the App Store (fill in `iosAppId`, since the lookup finds nothing).

## Failure paths

Turn on airplane mode and relaunch: `CheckFailed` fires, with `blocking` equal to `blockIfCheckFails`. With `defaultPolicy.minimumVersion` above `Application.version`, `UpdateRequired` fires instead. The app must never crash or hang at launch.
