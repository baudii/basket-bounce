using System;
using Io.AppMetrica;
using UnityEngine;

namespace BasketBounce.Systems
{
    public static class GameAnalytics
    {
        [Serializable]
        struct Attempt
        {
            public string section;
            public int level;
            public int attempt;
            public int seconds;
            public int stars;
            public int bounces;
        }

        static Attempt current;
        static double started;
        static bool playing;
        static bool activated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            current = default;
            playing = activated = false;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            string resource = Debug.isDebugBuild ? "AppMetricaTestKey" : "AppMetricaKey";
            var file = Resources.Load<TextAsset>(resource);
            if (!file || !Guid.TryParse(file.text.Trim(), out var key) || key == Guid.Empty)
            {
                Debug.LogWarning($"[Analytics] Missing or invalid {resource}.txt. Event upload disabled.");
                return;
            }

            try
            {
                AppMetrica.Activate(new AppMetricaConfig(key.ToString())
                {
                    AdvIdentifiersTracking = false,
                    LocationTracking = false,
                    RevenueAutoTrackingEnabled = false,
                    CrashReporting = false,
                    NativeCrashReporting = false
                });
                activated = true;
                if (Debug.isDebugBuild) Debug.Log("[Analytics] AppMetrica activated");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Analytics] Activation failed ({error.GetType().Name})");
            }
#endif
        }

        public static void StartLevel(string section, int level)
        {
            LeaveLevel();
            current = new Attempt { section = section, level = level };
            StartAttempt();
        }

        static void StartAttempt()
        {
            current.attempt++;
            current.seconds = current.bounces = current.stars = 0;
            started = Time.timeAsDouble;
            playing = true;
            Report("level_start");
        }

        public static void Restart()
        {
            EndAttempt("level_restart");
            StartAttempt();
        }

        public static void LeaveLevel() => EndAttempt("level_exit");
        public static void Fail() => EndAttempt("level_fail");
        public static void Complete(int stars, int bounces) => EndAttempt("level_complete", stars, bounces);

        static void EndAttempt(string result, int stars = 0, int bounces = 0)
        {
            // A retry after game over must not count as a second result.
            if (!playing) return;
            playing = false;
            current.seconds = (int)(Time.timeAsDouble - started);
            current.stars = stars;
            current.bounces = bounces;
            Report(result);
        }

        public static void BannerImpression() => Report("banner_impression");
        public static void InterstitialImpression() => Report("interstitial_impression");
        public static void InterstitialClosed() => Report("interstitial_closed");
        public static void RewardedImpression() => Report("rewarded_impression");
        public static void LaserUnlocked() => Report("laser_unlocked");

        static void Report(string name)
        {
            if (!activated && !Debug.isDebugBuild) return;
            string json = JsonUtility.ToJson(current);
            if (Debug.isDebugBuild) Debug.Log($"[Analytics] {name} {json}");
            if (!activated) return;
            try
            {
                AppMetrica.ReportEvent(name, json);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Analytics] Failed to report {name} ({error.GetType().Name})");
            }
        }
    }
}
