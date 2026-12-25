# Update strategies

What the stores can tell the game, what they cannot, and how this package decides between a blocking and a dismissible update.

## What a store tells you

A store answers one question: *does a newer version exist?* It does not say whether that version is mandatory. A game that must block old versions therefore needs one more piece of information, and that piece is the only real design decision.

| | Android (Google Play) | iOS (App Store) |
|---|---|---|
| Is there a newer version? | `AppUpdateManager.GetAppUpdateInfo()` (official API) | iTunes lookup endpoint (not documented by Apple for this use) |
| In-app update | Yes: *Immediate* or *Flexible* | No: redirect to the App Store |
| Priority of the release | `UpdatePriority` 0 to 5, but only settable through the Google Play Developer API when rolling out (not in the Play Console) | None |

This package does not use the Play priority: it would make the behavior depend on how each release is uploaded.

## Required or optional?

`AppUpdateRules.Evaluate` decides, in this order:

1. `installed < policy.minimumVersion` gives **Required**.
2. Otherwise, if the store reports a newer version **or** `installed < policy.latestVersion`, an update exists:
   - `treatAllUpdatesAsRequired` ticked gives **Required**,
   - otherwise **Optional**.
3. Otherwise **None**.

Versions are dotted numbers; a missing segment counts as 0 (`1.4` equals `1.4.0`), and anything after `-` or `+` is ignored. A value that cannot be parsed is ignored; for `minimumVersion`, the checker logs a warning.

### Strategy A: every update blocks

Tick `treatAllUpdatesAsRequired`. Use it when an old client can corrupt data or break against the backend, as in a solo game that writes to an online database. No policy and no backend are needed: the store alone says whether an update exists.

Cost: players are interrupted for every release, even a small patch.

### Strategy B: only some updates block

Leave `treatAllUpdatesAsRequired` off and supply a policy:

- `minimumVersion`: raise it only for releases that old clients must not survive (incompatible backend, security fix).
- `latestVersion`: optional, lets a backend announce a version before the store reports it (see iOS delay below).

Everything else is **Optional**: the player is told, may keep playing, and on Android the update downloads in the background.

The policy comes from the inspector (`defaultPolicy`) or from your backend through `SetPolicy`. With no backend, `defaultPolicy` is baked into the build, so it can only describe versions that already exist.

## Android: Immediate versus Flexible

| Flow | What the player sees | Used for |
|---|---|---|
| **Immediate** | A full-screen Google Play flow: download, install, restart | `Required` |
| **Flexible** | The game keeps running while the update downloads; the game then offers a restart | `Optional` |

Flexible is not unsafe. The running game stays the old, intact version; Play downloads the new package separately and nothing is installed until the game calls `CompleteFlexibleUpdate()`. The only risk is the old version talking to a newer backend, which is exactly what `Required` is for.

Notes:

- The player can press Back during an Immediate flow. The checker raises `UpdateCanceled`; show your required prompt again so the player cannot skip it. The next `StartUpdate()` asks Play for a fresh answer, because Play accepts each one only once.
- A Flexible download that is cancelled or cut raises `UpdateCanceled` too. The store page does not open over the game.
- If an Immediate update was interrupted, Play reports it as in progress at the next launch and the checker treats it as available, so the flow resumes. Verify this on a device.
- If Play refuses the requested type (`IsUpdateTypeAllowed` is false), the checker falls back to opening the Play Store page.
- Without the Play plugin installed, Android relies on the policy only and `StartUpdate()` opens the store page.

## iOS: lookup and redirect

The lookup (`https://itunes.apple.com/lookup?bundleId=...&country=...`) returns the version live on the App Store; the package compares it with `Application.version`.

- **Delay**: the answer can lag up to about 24 hours behind a release. Players may play the old version for a while. A backend `latestVersion` or `minimumVersion` removes the delay.
- **Storefront**: pass the right `iosCountry`; a release that is not live in a country is not found there. A lookup with no result (app not yet published) means "no update", not an error.
- **Unofficial**: Apple does not document this endpoint for version checks. Use it for detection, and use a policy from your own backend for enforcement.
- **Redirect**: `itms-apps://apps.apple.com/app/id<trackId>`. The lookup supplies the id; `iosAppId` is the fallback, needed when a policy blocks the player while the lookup fails.

## When the check fails

No network, store unreachable, Play error, or no answer within 10 seconds: the checker never throws at launch, and still applies the policy.

| The policy alone gives | `blockIfCheckFails` off | `blockIfCheckFails` on |
|---|---|---|
| **Required** | `UpdateRequired` | `UpdateRequired` |
| **Optional** | `UpdateAvailable` | `CheckFailed(true)` |
| **None** | `CheckFailed(false)` | `CheckFailed(true)` |

- Game that works offline: leave it off and let the player continue.
- Game that always needs the network: tick it and show a retry screen (the *Basic* sample does).

## Backend as the source of truth

A backend value can replace the store as the trigger. The reasons are control (a version is mandatory from the minute you decide) and no delay. The price is a manual step per release and one rule that must never be broken:

> Raise `minimumVersion` or `latestVersion` **only once the new build is live on the store**. Raised earlier (for example while Apple is still reviewing), every player is blocked in front of a store page with no update to install.

Where the value lives is up to the game. [FirebaseSetup](FirebaseSetup.md) describes the Firestore variant. A static JSON file on any host works the same way, because the package only needs the two strings passed to `SetPolicy`.

## What a store update cannot do

Binary updates always go through the store. Content (Addressables bundles, Play Asset Delivery packs, tuning values) can be downloaded by the game itself. Downloading **code** is forbidden by Apple (guideline 2.5.2) and Google Play, and IL2CPP compiles C# to native code anyway. A release that changes code must go through this package's flow.
