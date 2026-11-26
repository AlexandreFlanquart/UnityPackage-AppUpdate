using System;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>Result the Editor pretends the store returned (the store APIs do not answer inside the Editor).</summary>
    public enum EditorSimulation
    {
        UpToDate,
        Optional,
        Required,
        CheckFailed
    }

    /// <summary>
    /// Checks at launch whether a newer app version exists and tells the game through events.
    /// It shows no UI: the game subscribes and displays its own prompt.
    /// Android asks Google Play In-App Updates (when the plugin is installed), iOS asks the App Store lookup,
    /// and an optional <see cref="UpdatePolicy"/> (inspector default or <see cref="SetPolicy"/>) adds version thresholds.
    /// </summary>
    public sealed class AppUpdateChecker : MonoBehaviour
    {
        [Tooltip("Run the check automatically in Start. Untick to call CheckAsync yourself, for example after loading the policy from a backend.")]
        [SerializeField] private bool checkOnStart = true;

        [Tooltip("Any available update blocks the player (Required). Otherwise only versions below the policy minimum are Required.")]
        [SerializeField] private bool treatAllUpdatesAsRequired;

        [Tooltip("When the check fails (no network, store unreachable), the CheckFailed event reports blocking = true.")]
        [SerializeField] private bool blockIfCheckFails;

        [Tooltip("Version thresholds used until SetPolicy replaces them. Empty values are ignored.")]
        [SerializeField] private UpdatePolicy defaultPolicy;

        [Tooltip("App Store storefront used by the iOS lookup (two-letter country code).")]
        [SerializeField] private string iosCountry = "fr";

        [Tooltip("App Store numeric id (the digits after 'id' in the store URL). Fallback for OpenStore when the lookup finds nothing.")]
        [SerializeField] private string iosAppId;

        [Tooltip("Editor only: the result to simulate, because the store APIs do not answer inside the Editor.")]
        [SerializeField] private EditorSimulation editorSimulation = EditorSimulation.UpToDate;

        private static IStoreUpdater _storeUpdater;

        private UpdatePolicy _policy;
        private string _iosStoreUrl;

        /// <summary>No update needed.</summary>
        public event Action UpToDate;

        /// <summary>A newer version exists and the player may keep playing.</summary>
        public event Action UpdateAvailable;

        /// <summary>The player must update before playing.</summary>
        public event Action UpdateRequired;

        /// <summary>The check failed. The argument is true when the game should block the player (see blockIfCheckFails).</summary>
        public event Action<bool> CheckFailed;

        /// <summary>Flexible update download progress, 0 to 1 (Android).</summary>
        public event Action<float> DownloadProgress;

        /// <summary>A flexible update is downloaded: offer <see cref="CompleteFlexibleUpdate"/> (Android).</summary>
        public event Action DownloadCompleted;

        /// <summary>The player cancelled the store update dialog: show the update prompt again if it was required.</summary>
        public event Action UpdateCanceled;

        /// <summary>Result of the last check.</summary>
        public UpdateRequirement Requirement { get; private set; }

        /// <summary>Version live on the store, when the platform reports it (iOS), else null.</summary>
        public string StoreVersion { get; private set; }

        /// <summary>
        /// Registers the Android store implementation. Called by the Android assembly at startup;
        /// call it yourself only to provide a custom <see cref="IStoreUpdater"/>.
        /// </summary>
        public static void RegisterStoreUpdater(IStoreUpdater updater)
        {
            _storeUpdater = updater;
        }

        private void Awake()
        {
            _policy = defaultPolicy;
        }

        private async void Start()
        {
            if (checkOnStart)
                await CheckAsync();
        }

        /// <summary>Replaces the version thresholds, typically with values read from a backend. Call before <see cref="CheckAsync"/>.</summary>
        public void SetPolicy(UpdatePolicy policy)
        {
            _policy = policy;
            MUPLogger.Info($"AppUpdateChecker: policy set (minimum='{policy.MinimumVersion}', latest='{policy.LatestVersion}').", this);
        }

        /// <summary>Runs the check and raises exactly one of <see cref="UpToDate"/>, <see cref="UpdateAvailable"/>, <see cref="UpdateRequired"/> or <see cref="CheckFailed"/>.</summary>
        public async Awaitable CheckAsync()
        {
            MUPLogger.Info($"AppUpdateChecker: checking (installed {Application.version}).", this);

            UpdateRequirement requirement;
            try
            {
                bool storeUpdateAvailable = await QueryStoreAsync();
                requirement = AppUpdateRules.Evaluate(Application.version, _policy, storeUpdateAvailable, treatAllUpdatesAsRequired);
                if (Application.isEditor)
                    requirement = ApplyEditorSimulation(requirement);
            }
            catch (Exception ex)
            {
                // A failed check never crashes the launch: the game decides through the blocking flag.
                MUPLogger.Exception(ex, this);
                Requirement = UpdateRequirement.None;
                CheckFailed?.Invoke(blockIfCheckFails);
                return;
            }

            Requirement = requirement;
            MUPLogger.Info($"AppUpdateChecker: result {requirement} (store version '{StoreVersion}').", this);

            switch (requirement)
            {
                case UpdateRequirement.Required: UpdateRequired?.Invoke(); break;
                case UpdateRequirement.Optional: UpdateAvailable?.Invoke(); break;
                default: UpToDate?.Invoke(); break;
            }

            // A flexible update downloaded in a previous session only waits for the player to restart.
            if (!Application.isEditor && _storeUpdater != null && _storeUpdater.FlexibleDownloaded)
                DownloadCompleted?.Invoke();
        }

        /// <summary>
        /// Starts the update. Android with Google Play: Required runs the blocking flow, Optional downloads in the
        /// background. Everywhere else, opens the store page.
        /// </summary>
        public void StartUpdate()
        {
            MUPLogger.Info($"AppUpdateChecker: starting update (requirement {Requirement}).", this);

            if (!Application.isEditor && Application.platform == RuntimePlatform.Android && _storeUpdater != null)
            {
                StartAndroidUpdate();
                return;
            }

            OpenStore();
        }

        /// <summary>Installs a flexible update that finished downloading; the app restarts (Android).</summary>
        public void CompleteFlexibleUpdate()
        {
            MUPLogger.Info("AppUpdateChecker: completing flexible update.", this);
            _storeUpdater?.CompleteFlexibleUpdate();
        }

        /// <summary>Opens the store page of this app.</summary>
        public void OpenStore()
        {
            string url = GetStoreUrl();
            MUPLogger.Info($"AppUpdateChecker: opening store ({url}).", this);
            if (string.IsNullOrEmpty(url))
            {
                MUPLogger.Warning("AppUpdateChecker: no store URL for this platform (set iosAppId on iOS).", this);
                return;
            }

            Application.OpenURL(url);
        }

        private async Awaitable<bool> QueryStoreAsync()
        {
            // Yield once so the awaiting caller never runs synchronously inside another Start.
            await Awaitable.NextFrameAsync();

            if (Application.isEditor)
            {
                if (editorSimulation == EditorSimulation.CheckFailed)
                    throw new InvalidOperationException("Simulated check failure (editorSimulation).");
                return false;
            }

            switch (Application.platform)
            {
                case RuntimePlatform.Android:
                    if (_storeUpdater == null)
                    {
                        MUPLogger.Warning("AppUpdateChecker: no Google Play updater registered, using the policy only. Install the Play plugin and define MUP_PLAY_APPUPDATE.", this);
                        return false;
                    }
                    return await _storeUpdater.IsUpdateAvailableAsync();

                case RuntimePlatform.IPhonePlayer:
                    StoreLookupResult lookup = await AppStoreLookup.FetchAsync(Application.identifier, iosCountry);
                    StoreVersion = lookup.Version;
                    _iosStoreUrl = lookup.StoreUrl;
                    return lookup.Found && AppUpdateRules.TryCompare(Application.version, lookup.Version, out int comparison) && comparison < 0;

                default:
                    return false;
            }
        }

        private UpdateRequirement ApplyEditorSimulation(UpdateRequirement computed)
        {
            switch (editorSimulation)
            {
                case EditorSimulation.Optional: return UpdateRequirement.Optional;
                case EditorSimulation.Required: return UpdateRequirement.Required;
                case EditorSimulation.UpToDate: return computed;
                default: return computed;
            }
        }

        private async void StartAndroidUpdate()
        {
            try
            {
                UpdateFlowResult result;
                if (Requirement == UpdateRequirement.Required)
                {
                    result = await _storeUpdater.StartImmediateAsync();
                }
                else
                {
                    result = await _storeUpdater.StartFlexibleAsync(progress => DownloadProgress?.Invoke(progress));
                    if (result == UpdateFlowResult.Completed)
                    {
                        DownloadCompleted?.Invoke();
                        return;
                    }
                }

                HandleFlowResult(result);
            }
            catch (Exception ex)
            {
                MUPLogger.Exception(ex, this);
                OpenStore();
            }
        }

        private void HandleFlowResult(UpdateFlowResult result)
        {
            MUPLogger.Info($"AppUpdateChecker: store flow ended with {result}.", this);
            switch (result)
            {
                case UpdateFlowResult.Canceled:
                    UpdateCanceled?.Invoke();
                    break;
                case UpdateFlowResult.NotAllowed:
                case UpdateFlowResult.Failed:
                    OpenStore();
                    break;
            }
        }

        private string GetStoreUrl()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.IPhonePlayer:
                    if (!string.IsNullOrEmpty(_iosStoreUrl)) return _iosStoreUrl;
                    return string.IsNullOrEmpty(iosAppId) ? null : $"itms-apps://apps.apple.com/app/id{iosAppId}";
                case RuntimePlatform.Android:
                    return $"market://details?id={Application.identifier}";
                default:
                    return null;
            }
        }
    }
}
