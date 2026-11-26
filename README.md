# UnityPackage-AppUpdate

Checks at launch whether a newer version of the app exists and sends the player to the store. Android and iOS.

- **Android**: Google Play In-App Updates (blocking *Immediate* flow, or background *Flexible* download).
- **iOS**: App Store lookup, then a redirect to the App Store page (Apple has no in-app update API).
- **Optional version policy** (`minimum` / `latest`) supplied by your game, for example read from Firestore.
- **No UI**: the component raises events, your game shows its own prompt. A ready-made prompt is in the *Basic* sample.

| Requirement | Meaning | Android | iOS |
|---|---|---|---|
| `None` | Up to date | nothing | nothing |
| `Optional` | A newer version exists, the player may keep playing | Flexible download, then restart | dismissible prompt, then App Store |
| `Required` | The player must update | Immediate flow (blocking Google screen) | prompt without "Later", then App Store |

Which requirement applies, and how to make every update blocking: see [UpdateStrategies](Docs/UpdateStrategies.md).

## Installation

1. Install **UnityPackage-Toolkit** (this package logs through `MUPLogger`).
2. Add this package by git URL: `https://github.com/AlexandreFlanquart/UnityPackage-AppUpdate.git`.
3. **Android only**: install the Google Play In-App Updates plugin (see below). Without it the package still compiles, and Android falls back to the version policy only.

### Google Play plugin

The plugin brings its own copy of External Dependency Manager (EDM4U). If the project already has EDM4U (Firebase installs it), do not import a second copy.

| Installed through | What to do |
|---|---|
| `.unitypackage` from [play-in-app-updates-unity releases](https://github.com/google/play-in-app-updates-unity/releases/latest) | Import everything **except** `ExternalDependencyManager` if EDM4U is already in `Assets/`. Then add the scripting define `MUP_PLAY_APPUPDATE` (Player Settings > Android > Scripting Define Symbols). |
| OpenUPM (`com.google.play.appupdate`) | Nothing else: the define is added automatically. EDM4U arrives as a UPM package, so remove an `Assets/ExternalDependencyManager` copy first. |

Importing the plugin triggers an Android dependency resolve (it rewrites `mainTemplate.gradle`, `settingsTemplate.gradle` and `ProjectSettings/AndroidResolverDependencies.xml`). Review and commit those files in your project.

## Quick start

1. Put an `AppUpdateChecker` on a GameObject of your first scene.
2. Subscribe to its events and show your prompt (or import the **Basic** sample and use its `UpdatePrompt` prefab).

```csharp
using MyUnityPackage.AppUpdate;
using UnityEngine;

public class UpdateFlow : MonoBehaviour
{
    [SerializeField] private AppUpdateChecker checker;

    private void OnEnable()
    {
        checker.UpdateRequired += () => ShowPrompt(canDismiss: false);
        checker.UpdateAvailable += () => ShowPrompt(canDismiss: true);
        checker.CheckFailed += blocking => { if (blocking) ShowRetryScreen(); };
        checker.UpdateCanceled += () => ShowPrompt(canDismiss: false);
    }

    // Wire the prompt's "Update" button to checker.StartUpdate().
}
```

With `checkOnStart` ticked, the check runs in `Start`. To load a policy from a backend first, untick it, call `SetPolicy(...)`, then `await checker.CheckAsync()` (see [FirebaseSetup](Docs/FirebaseSetup.md)).

## Inspector

| Field | Purpose |
|---|---|
| `checkOnStart` | Run the check in `Start`. |
| `treatAllUpdatesAsRequired` | Any available update is `Required` (for example an always-online game). |
| `blockIfCheckFails` | `CheckFailed` reports `blocking = true` when the store or network is unreachable. |
| `defaultPolicy` | `minimumVersion` / `latestVersion` used until `SetPolicy` replaces them. Empty values are ignored. |
| `iosCountry` | Storefront of the iOS lookup (`fr`, `us`...). |
| `iosAppId` | App Store numeric id, fallback for `OpenStore`. |
| `editorSimulation` | Editor only: `UpToDate`, `Optional`, `Required`, `CheckFailed`. The store APIs do not answer in the Editor. |

## API

| Member | Description |
|---|---|
| `Awaitable CheckAsync()` | Runs the check, raises one result event. |
| `void SetPolicy(UpdatePolicy)` | Replaces the version thresholds. Call before `CheckAsync`. |
| `void StartUpdate()` | Android + Play: `Required` runs the Immediate flow, `Optional` the Flexible one. Elsewhere opens the store. |
| `void CompleteFlexibleUpdate()` | Installs a downloaded flexible update; the app restarts. |
| `void OpenStore()` | Opens the store page. |
| `UpdateRequirement Requirement` | Result of the last check. |
| `string StoreVersion` | Version live on the App Store (iOS), else `null`. |

| Event | When |
|---|---|
| `UpToDate` | No update needed. |
| `UpdateAvailable` | `Optional` update. |
| `UpdateRequired` | `Required` update. |
| `CheckFailed(bool blocking)` | Store or network unreachable. |
| `DownloadProgress(float)` | Flexible download, 0 to 1. |
| `DownloadCompleted` | Flexible download finished (also raised at launch if a previous download waits). |
| `UpdateCanceled` | The player dismissed the store dialog: show a required prompt again. |

## Samples

| Sample | Content |
|---|---|
| **Basic** | `UpdatePrompt` prefab and `AppUpdateSample` scene: required, optional, retry, download progress and restart. Use `editorSimulation` to try each state in the Editor. |
| **Firebase Policy** | Loads `config/app` from Firestore with the Requests package and feeds `SetPolicy`. Import it only in projects that have Requests. |

## Documentation

- [UpdateStrategies](Docs/UpdateStrategies.md): every approach, the trade-offs, and what the stores allow.
- [FirebaseSetup](Docs/FirebaseSetup.md): the `config/app` document, security rules, publication order.
- [Testing](Docs/Testing.md): Editor simulation, Android internal app sharing, iOS.

## Notes

- The iOS lookup is an undocumented Apple endpoint and can lag up to about 24 hours behind a release. See [UpdateStrategies](Docs/UpdateStrategies.md).
- Android in-app updates only work for a build installed from Google Play (see [Testing](Docs/Testing.md)). They are incompatible with APK expansion (`.obb`) files.
- Unity 6 (`Awaitable`) is required.
