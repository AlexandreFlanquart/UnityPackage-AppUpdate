using System;
using System.Globalization;

namespace MyUnityPackage.AppUpdate
{
    /// <summary>How strongly the installed version must be replaced.</summary>
    public enum UpdateRequirement
    {
        /// <summary>The installed version is current.</summary>
        None,

        /// <summary>A newer version exists; the player may keep playing.</summary>
        Optional,

        /// <summary>The player must update before playing.</summary>
        Required
    }

    /// <summary>Pure version comparison and update decision logic (no Unity state, unit tested).</summary>
    public static class AppUpdateRules
    {
        private static readonly char[] SuffixSeparators = { '-', '+' };

        /// <summary>
        /// Compares two dotted numeric versions. A missing segment counts as 0 (<c>1.4</c> equals <c>1.4.0</c>)
        /// and anything after <c>-</c> or <c>+</c> is ignored.
        /// </summary>
        /// <param name="result">-1 when <paramref name="a"/> is older, 0 when equal, 1 when newer.</param>
        /// <returns>False when either version cannot be parsed.</returns>
        public static bool TryCompare(string a, string b, out int result)
        {
            result = 0;
            if (!TryParse(a, out int[] left) || !TryParse(b, out int[] right))
                return false;

            int length = Math.Max(left.Length, right.Length);
            for (int i = 0; i < length; i++)
            {
                int x = i < left.Length ? left[i] : 0;
                int y = i < right.Length ? right[i] : 0;
                if (x == y) continue;

                result = x < y ? -1 : 1;
                return true;
            }

            return true;
        }

        /// <summary>
        /// Decides how strongly the player must update.
        /// </summary>
        /// <param name="installed">Installed version, usually <c>Application.version</c>.</param>
        /// <param name="policy">Backend/inspector thresholds.</param>
        /// <param name="storeUpdateAvailable">True when the store reports a newer version.</param>
        /// <param name="treatAllAsRequired">When true, any available update is <see cref="UpdateRequirement.Required"/>.</param>
        public static UpdateRequirement Evaluate(string installed, UpdatePolicy policy, bool storeUpdateAvailable, bool treatAllAsRequired)
        {
            if (IsBelow(installed, policy.MinimumVersion))
                return UpdateRequirement.Required;

            bool updateExists = storeUpdateAvailable || IsBelow(installed, policy.LatestVersion);
            if (!updateExists)
                return UpdateRequirement.None;

            return treatAllAsRequired ? UpdateRequirement.Required : UpdateRequirement.Optional;
        }

        /// <summary>
        /// Tells whether the policy alone settles a check the store did not answer. A required update always wins;
        /// an optional one gives way to <paramref name="blockIfCheckFails"/>, which stops the player anyway.
        /// </summary>
        /// <param name="requirement">Result of <see cref="Evaluate"/> with <c>storeUpdateAvailable</c> false.</param>
        /// <param name="blockIfCheckFails">True when the game blocks the player after a failed check.</param>
        public static bool IsSettledWithoutStore(UpdateRequirement requirement, bool blockIfCheckFails)
        {
            return requirement == UpdateRequirement.Required
                   || (requirement == UpdateRequirement.Optional && !blockIfCheckFails);
        }

        private static bool IsBelow(string installed, string target)
        {
            return !string.IsNullOrEmpty(target) && TryCompare(installed, target, out int result) && result < 0;
        }

        private static bool TryParse(string version, out int[] parts)
        {
            parts = null;
            if (string.IsNullOrWhiteSpace(version))
                return false;

            string core = version.Trim();
            int cut = core.IndexOfAny(SuffixSeparators);
            if (cut >= 0)
                core = core.Substring(0, cut);

            string[] segments = core.Split('.');
            var numbers = new int[segments.Length];
            for (int i = 0; i < segments.Length; i++)
            {
                if (!int.TryParse(segments[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
                    return false;
            }

            parts = numbers;
            return true;
        }
    }
}
