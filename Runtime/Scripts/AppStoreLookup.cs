using System;
using UnityEngine;
using UnityEngine.Networking;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>Result of an iTunes lookup for the running app.</summary>
    public readonly struct StoreLookupResult
    {
        public StoreLookupResult(bool found, string version, string storeUrl)
        {
            Found = found;
            Version = version;
            StoreUrl = storeUrl;
        }

        /// <summary>False when the app is not (yet) published on the requested storefront.</summary>
        public bool Found { get; }

        /// <summary>Version currently live on the App Store.</summary>
        public string Version { get; }

        /// <summary>Deep link to the App Store page (<c>itms-apps://</c>).</summary>
        public string StoreUrl { get; }
    }

    /// <summary>
    /// Reads the live App Store version through the iTunes lookup endpoint. Apple does not document this
    /// endpoint for version checks, and it can lag up to about 24 hours behind a release.
    /// </summary>
    public static class AppStoreLookup
    {
        private const int TimeoutSeconds = 10;
        private const string LookupUrl = "https://itunes.apple.com/lookup";

        [Serializable]
        private sealed class LookupResponse
        {
            public int resultCount;
            public LookupEntry[] results;
        }

        [Serializable]
        private sealed class LookupEntry
        {
            public string version;
            public long trackId;
        }

        /// <summary>Queries the App Store for <paramref name="bundleId"/> on the <paramref name="country"/> storefront.</summary>
        /// <exception cref="InvalidOperationException">The request failed or the response could not be read.</exception>
        public static async Awaitable<StoreLookupResult> FetchAsync(string bundleId, string country)
        {
            // The timestamp bypasses intermediate caches that may hold an older answer.
            string url = $"{LookupUrl}?bundleId={Uri.EscapeDataString(bundleId)}&country={Uri.EscapeDataString(country)}&t={DateTime.UtcNow.Ticks}";

            using UnityWebRequest request = UnityWebRequest.Get(url);
            request.timeout = TimeoutSeconds;
            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException($"App Store lookup failed: {request.error}");

            LookupResponse response = JsonUtility.FromJson<LookupResponse>(request.downloadHandler.text);
            if (response == null)
                throw new InvalidOperationException("App Store lookup returned an unreadable response.");

            if (response.resultCount == 0 || response.results == null || response.results.Length == 0)
                return new StoreLookupResult(false, null, null);

            LookupEntry entry = response.results[0];
            return new StoreLookupResult(true, entry.version, $"itms-apps://apps.apple.com/app/id{entry.trackId}");
        }
    }
}
