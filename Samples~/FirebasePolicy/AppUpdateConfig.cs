using Firebase.Firestore;
using MyUnityPackage.Requests;
using UnityEngine;

namespace MyUnityPackage.AppUpdate.Samples
{
    /// <summary>
    /// Firestore document <c>config/app</c>: the version thresholds per platform.
    /// Edit it in the Firestore console; no new build is needed.
    /// </summary>
    [FirestoreData]
    public sealed class AppUpdateConfig : IFirestoreData
    {
        [FirestoreProperty("schemaVersion")] public int SchemaVersion { get; set; } = 1;
        [FirestoreProperty("ios_minimum_version")] public string IosMinimumVersion { get; set; }
        [FirestoreProperty("ios_latest_version")] public string IosLatestVersion { get; set; }
        [FirestoreProperty("android_minimum_version")] public string AndroidMinimumVersion { get; set; }
        [FirestoreProperty("android_latest_version")] public string AndroidLatestVersion { get; set; }

        /// <summary>The thresholds of the platform the game is running on.</summary>
        public UpdatePolicy ToPolicy()
        {
            return Application.platform == RuntimePlatform.IPhonePlayer
                ? new UpdatePolicy(IosMinimumVersion, IosLatestVersion)
                : new UpdatePolicy(AndroidMinimumVersion, AndroidLatestVersion);
        }
    }
}
