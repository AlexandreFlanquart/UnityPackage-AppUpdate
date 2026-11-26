# Firebase Policy sample

Reads the version policy from Firestore `config/app` and feeds `AppUpdateChecker.SetPolicy`.

**Requires** the UnityPackage-Requests package (Firestore access through `FirestoreUserDataService`) and the Firebase SDK. Import this sample only in projects that have them.

1. Create the Firestore document and security rules: see [FirebaseSetup](../../Docs/FirebaseSetup.md).
2. On your `AppUpdateChecker`, untick `checkOnStart`.
3. Add `FirestoreUpdatePolicyLoader` to a GameObject and assign the checker.

`AppUpdateConfig` is the Firestore model (`ios_minimum_version`, `ios_latest_version`, `android_minimum_version`, `android_latest_version`).
