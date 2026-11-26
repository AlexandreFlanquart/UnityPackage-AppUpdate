using System;
using MyUnityPackage.Requests;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.AppUpdate.Samples
{
    /// <summary>
    /// Reads the version policy from Firestore (<c>config/app</c>) through the Requests package, hands it to
    /// <see cref="AppUpdateChecker"/> and then runs the check. Untick <c>checkOnStart</c> on the checker so the
    /// check only runs once the policy is loaded. If Firestore cannot be read, the checker's default policy is used.
    /// </summary>
    public sealed class FirestoreUpdatePolicyLoader : MonoBehaviour
    {
        [Tooltip("The checker to feed. Its checkOnStart must be unticked.")]
        [SerializeField] private AppUpdateChecker checker;

        [Tooltip("Firestore collection holding the policy document.")]
        [SerializeField] private string collection = "config";

        [Tooltip("Firestore document id of the policy.")]
        [SerializeField] private string documentId = "app";

        private async void Start()
        {
            try
            {
                var service = new FirestoreUserDataService();
                await service.InitializeAsync();

                AppUpdateConfig config = await service.LoadDataAsync<AppUpdateConfig>(collection, documentId);
                if (config != null)
                    checker.SetPolicy(config.ToPolicy());
                else
                    MUPLogger.Warning($"FirestoreUpdatePolicyLoader: {collection}/{documentId} not found, using the default policy.", this);
            }
            catch (Exception ex)
            {
                // Any Firestore failure (offline, timeout, rules) falls back to the checker's default policy.
                MUPLogger.Exception(ex, this);
            }

            await checker.CheckAsync();
        }
    }
}
