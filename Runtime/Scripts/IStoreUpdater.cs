using System;
using UnityEngine;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>Outcome of an in-app update flow started through an <see cref="IStoreUpdater"/>.</summary>
    public enum UpdateFlowResult
    {
        /// <summary>The flow finished (immediate: the app restarts; flexible: the download is complete).</summary>
        Completed,

        /// <summary>The flow stopped before the end: the player cancelled it, or the download was interrupted.</summary>
        Canceled,

        /// <summary>The store refused this update type: fall back to opening the store page.</summary>
        NotAllowed,

        /// <summary>The flow failed: fall back to opening the store page.</summary>
        Failed
    }

    /// <summary>
    /// Store-side in-app update API. Implemented by the Android assembly when the Google Play plugin is present
    /// (<c>MyUnityPackage.AppUpdate.Android</c>) and registered through <see cref="AppUpdateChecker.RegisterStoreUpdater"/>.
    /// </summary>
    public interface IStoreUpdater
    {
        /// <summary>True when a downloaded flexible update waits for <see cref="CompleteFlexibleUpdate"/>. Refreshed by <see cref="IsUpdateAvailableAsync"/>.</summary>
        bool FlexibleDownloaded { get; }

        /// <summary>Asks the store whether a newer version exists (or an update is already in progress). Throws when the store cannot be reached.</summary>
        Awaitable<bool> IsUpdateAvailableAsync();

        /// <summary>Runs the blocking store update flow.</summary>
        Awaitable<UpdateFlowResult> StartImmediateAsync();

        /// <summary>Downloads the update in the background; <paramref name="onProgress"/> receives 0 to 1.</summary>
        Awaitable<UpdateFlowResult> StartFlexibleAsync(Action<float> onProgress);

        /// <summary>Installs a downloaded flexible update; the app restarts.</summary>
        void CompleteFlexibleUpdate();
    }
}
