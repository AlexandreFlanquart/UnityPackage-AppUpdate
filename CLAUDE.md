# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Package identity

- **UPM name:** `com.myunitypackage.appupdate`
- **Namespace:** `MyUnityPackage.AppUpdate`
- **Min Unity version:** 6000.0 (`Awaitable`)
- **Dependency:** `MyUnityPackage.Toolkit` (`MUPLogger`). Nothing else is mandatory.

## Layout

```
Runtime/Scripts/   AppUpdateChecker (MonoBehaviour), AppUpdateRules (pure, tested), UpdatePolicy,
                   AppStoreLookup (iOS), IStoreUpdater (frontier to the Android assembly)
Runtime/Android/   MyUnityPackage.AppUpdate.Android asmdef + PlayStoreUpdater (Google Play In-App Updates)
Tests/Editor/      EditMode tests: rules, AppUpdateChecker with a fake store, PlayStoreUpdater results (only with the Play plugin)
Samples~/Basic/    UpdatePrompt prefab, AppUpdateSample scene, UpdatePromptView
Samples~/FirebasePolicy/  Firestore policy loader (own asmdef, references MyUnityPackage.Requests, the assembly of UserBackend)
Docs/              UpdateStrategies, FirebaseSetup, Testing
```

## Rules

- **The Runtime never references Firebase or the UserBackend package.** The Firestore variant lives in `Samples~/FirebasePolicy` only. A package never depends on another business package, only on Toolkit.
- **The Google Play code lives in its own asmdef**, compiled only when the define `MUP_PLAY_APPUPDATE` exists (`defineConstraints`). The define comes from `versionDefines` when the plugin is installed through OpenUPM (`com.google.play.appupdate`), or from Player Settings when it is imported as a `.unitypackage`. The package must compile without the plugin.
- `PlayStoreUpdater` registers itself with `AppUpdateChecker.RegisterStoreUpdater` through `[RuntimeInitializeOnLoadMethod]`. The Runtime assembly knows only `IStoreUpdater`.
- The checker shows no UI: it raises events. Platform branches use `Application.platform` / `Application.isEditor` at runtime, not `#if`, so every branch compiles in the Editor.
- The decision logic stays in `AppUpdateRules` (pure, covered by EditMode tests). Add a test with any rule change.
- A failed store check never hides an update the policy requires (`AppUpdateRules.IsSettledWithoutStore`).
- Every `await` in the checker is followed by a `this == null` test before an event is raised or the store opened.
- `AppUpdateInfo` serves one flow only: `PlayStoreUpdater` drops it once used and asks for a new one.
- The iOS lookup is an undocumented Apple endpoint: it detects, a backend policy enforces.

## Conventions

- Serialized fields: `[SerializeField] private camelCase` with a `[Tooltip]`; do not rename one without `[FormerlySerializedAs]` (prefab references).
- Public API: `/// <summary>`; logs through `MUPLogger`, never `Debug.Log`.
- Network or store calls are `async`/`await` inside `try/catch`; a failed check must never throw at launch.
- `Samples~` is not imported by the Editor: rename it to `Samples/` to edit, then back to `Samples~/` before committing. Every new file is committed with its `.meta`.

## Testing

See `Docs/Testing.md`. Frames do not advance in EditMode: tests answer for the store through `AppUpdateChecker.StoreQueryOverride` (internal). Store APIs do not answer in the Editor, so `editorSimulation` simulates the result; Android needs a Play-installed build (internal app sharing).
