using System;
using UnityEngine;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>
    /// Version thresholds supplied by the game (inspector default, or read from a backend then passed to
    /// <see cref="AppUpdateChecker.SetPolicy"/>). Empty values are ignored.
    /// </summary>
    [Serializable]
    public struct UpdatePolicy
    {
        [Tooltip("Installed versions below this one must update (blocking). Example: 1.2.0. Empty = no minimum.")]
        [SerializeField] private string minimumVersion;

        [Tooltip("Installed versions below this one are told a newer version exists. Example: 1.4.0. Empty = rely on the store only.")]
        [SerializeField] private string latestVersion;

        public UpdatePolicy(string minimumVersion, string latestVersion)
        {
            this.minimumVersion = minimumVersion;
            this.latestVersion = latestVersion;
        }

        /// <summary>Lowest version allowed to keep running, or empty.</summary>
        public string MinimumVersion => minimumVersion;

        /// <summary>Newest published version known to the backend, or empty.</summary>
        public string LatestVersion => latestVersion;
    }
}
