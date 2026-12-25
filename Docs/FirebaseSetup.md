# Firebase setup (version policy in Firestore)

The package itself has **no Firebase dependency**. The **Firebase Policy** sample reads the version policy from Firestore through the UserBackend package (repository `UnityPackage-Requests`, class `FirestoreUserDataService`) and calls `AppUpdateChecker.SetPolicy`. Use it in projects that already have UserBackend; others can copy the idea with any source.

## 1. Create the document

Collection `config`, document `app`:

| Field | Type | Example | Meaning |
|---|---|---|---|
| `ios_minimum_version` | string | `1.2.0` | iOS versions below must update (blocking) |
| `ios_latest_version` | string | `1.4.0` | iOS versions below are told an update exists |
| `android_minimum_version` | string | `1.2.0` | same, Android |
| `android_latest_version` | string | `1.4.0` | same, Android |
| `schemaVersion` | number | `1` | optional, version of this document's shape |

Empty or missing values are ignored. Start with the version of your first release in both `minimum` fields so nothing is blocked.

## 2. Security rules

The check runs at launch, usually before the player signs in, so the document must be readable without authentication and never writable from a client. Merge into your rules:

```
rules_version = '2';
service cloud.firestore {
  match /databases/{database}/documents {
    match /config/app {
      allow read: if true;
      allow write: if false;
    }
  }
}
```

Edit the document from the Firebase console (or the Admin SDK), which bypasses the rules.

## 3. Wire it in the scene

1. Import the **Firebase Policy** sample (Package Manager > UnityPackage-AppUpdate > Samples). From UserBackend 1.0.3, it only compiles with the scripting define `MUP_FIREBASE` set for each platform.
2. On the `AppUpdateChecker`, **untick `checkOnStart`**, so the check waits for the policy.
3. Add `FirestoreUpdatePolicyLoader` to a GameObject and assign the checker. Collection and document id default to `config` and `app`.

At `Start` the loader initializes Firestore (`FirebaseBootstrap` inside UserBackend), loads `config/app`, calls `SetPolicy` with the iOS or Android values, then calls `CheckAsync()`. If Firestore cannot be read (offline, rules, timeout), the error is logged and the checker's `defaultPolicy` is used, so keep `defaultPolicy` safe (usually empty). On a bad network, this can take up to 15 seconds before the check starts. If your game needs the network anyway, tick `blockIfCheckFails` as well.

`LoadDataAsync` asks the server first and only falls back to the local cache when offline, so a connected player reads the live value.

## 4. Release procedure

1. Upload the new build and wait until it is **live on the store** (App Store: *Ready for Distribution* and visible on the store page; Google Play: rolled out on the track your players use).
2. In the Firestore console, raise `*_latest_version` (players are told) and, only if old versions must not survive, `*_minimum_version` (players are blocked).
3. Check on a device that still has the old version.

Never reverse steps 1 and 2: players would be blocked in front of a store page that offers nothing to install. To roll back, lower the values in the console.

## Alternatives

The package only needs two strings. Remote Config, a JSON file on Hosting or GitHub Pages, or your own server can all feed `SetPolicy`. Remote Config needs the Firebase Remote Config SDK in the game, which this package deliberately does not force on every project.
