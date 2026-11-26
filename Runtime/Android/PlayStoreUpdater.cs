using System;
using Google.Play.AppUpdate;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>
    /// <see cref="IStoreUpdater"/> backed by Google Play In-App Updates. Compiled only when the Google Play plugin
    /// is present (define <c>MUP_PLAY_APPUPDATE</c>) and registers itself with <see cref="AppUpdateChecker"/> at startup.
    /// </summary>
    public sealed class PlayStoreUpdater : IStoreUpdater
    {
        private AppUpdateManager _manager;
        private AppUpdateInfo _info;

        /// <inheritdoc />
        public bool FlexibleDownloaded { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            AppUpdateChecker.RegisterStoreUpdater(new PlayStoreUpdater());
        }

        /// <inheritdoc />
        public async Awaitable<bool> IsUpdateAvailableAsync()
        {
            // Created lazily: constructing the manager needs the Android runtime, which the Editor does not have.
            _manager ??= new AppUpdateManager();

            var operation = _manager.GetAppUpdateInfo();
            while (!operation.IsDone)
                await Awaitable.NextFrameAsync();

            if (!operation.IsSuccessful)
                throw new InvalidOperationException($"Google Play GetAppUpdateInfo failed: {operation.Error}");

            _info = operation.GetResult();
            FlexibleDownloaded = _info.AppUpdateStatus == AppUpdateStatus.Downloaded;

            MUPLogger.Info($"PlayStoreUpdater: availability={_info.UpdateAvailability}, status={_info.AppUpdateStatus}, priority={_info.UpdatePriority}, staleness={_info.ClientVersionStalenessDays}.");

            // An update already running (interrupted immediate flow) counts as available so the flow is resumed.
            return _info.UpdateAvailability == UpdateAvailability.UpdateAvailable
                   || _info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress;
        }

        /// <inheritdoc />
        public Awaitable<UpdateFlowResult> StartImmediateAsync()
        {
            return RunAsync(AppUpdateOptions.ImmediateAppUpdateOptions(), null);
        }

        /// <inheritdoc />
        public Awaitable<UpdateFlowResult> StartFlexibleAsync(Action<float> onProgress)
        {
            return RunAsync(AppUpdateOptions.FlexibleAppUpdateOptions(), onProgress);
        }

        /// <inheritdoc />
        public void CompleteFlexibleUpdate()
        {
            if (_manager == null)
            {
                MUPLogger.Warning("PlayStoreUpdater: CompleteFlexibleUpdate called before any check.");
                return;
            }

            // The app restarts when the install starts; an error only matters if the app is still running.
            var operation = _manager.CompleteUpdate();
            operation.Completed += op =>
            {
                if (!op.IsSuccessful)
                    MUPLogger.Error($"PlayStoreUpdater: CompleteUpdate failed: {op.Error}");
            };
        }

        private async Awaitable<UpdateFlowResult> RunAsync(AppUpdateOptions options, Action<float> onProgress)
        {
            if (_manager == null || _info == null || !_info.IsUpdateTypeAllowed(options))
            {
                MUPLogger.Warning($"PlayStoreUpdater: {options.AppUpdateType} update not allowed.");
                return UpdateFlowResult.NotAllowed;
            }

            var request = _manager.StartUpdate(_info, options);
            while (!request.IsDone)
            {
                onProgress?.Invoke(request.DownloadProgress);
                await Awaitable.NextFrameAsync();
            }

            MUPLogger.Info($"PlayStoreUpdater: {options.AppUpdateType} flow ended (status={request.Status}, error={request.Error}).");

            if (request.Status == AppUpdateStatus.Downloaded)
                FlexibleDownloaded = true;

            switch (request.Error)
            {
                case AppUpdateErrorCode.NoError:
                case AppUpdateErrorCode.NoErrorPartiallyAllowed:
                    return UpdateFlowResult.Completed;
                case AppUpdateErrorCode.ErrorUserCanceled:
                    return UpdateFlowResult.Canceled;
                case AppUpdateErrorCode.ErrorUpdateNotAllowed:
                case AppUpdateErrorCode.ErrorUpdateUnavailable:
                    return UpdateFlowResult.NotAllowed;
                default:
                    return UpdateFlowResult.Failed;
            }
        }
    }
}
