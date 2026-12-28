using System;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Models;
using BasketBounce.Systems;
using UnityEngine;
using YandexMobileAds;

namespace BasketBounce.Ads
{
    public class AdManager : MonoBehaviour
    {
        [Header("Android release only. Empty IDs use Yandex test ads.")]
        [SerializeField] string androidBannerId;
        [SerializeField] string androidInterstitialId;
        [SerializeField, Min(0)] float minimumIntervalSeconds = 90;
        [SerializeField, Min(1)] int gameOverRequirement = 3, levelCompleteRequirement = 3;
        [SerializeField] YandexMobileAdsInterstitialScript interstitialScript;
        [SerializeField] YandexMobileAdsBannerScript bannerScript;

        GameManager gameManager;
        LevelManager levelManager;
        int losses, wins;
        static double nextShowTime;

        public void Init(GameManager game, LevelManager levels)
        {
            if (gameManager != null) return;

            // Android reads the age restriction from the manifest before SDK auto-initialization.
#if UNITY_IOS
            try
            {
                YandexAds.SetAgeRestricted(true);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] SDK unavailable: {error.Message}");
                return;
            }
#endif

            gameManager = game;
            levelManager = levels;
            game.OnGameOverEvent.AddListener(OnGameOver);
            levels.OnFinishedLevelEvent.AddListener(OnLevelComplete);
            game.OnInGameEnterEvent.AddListener(bannerScript.Show);
            game.OnInGameExitEvent.AddListener(bannerScript.Hide);
            interstitialScript.Init(UnitId(androidInterstitialId, "demo-interstitial-yandex"), OnShown);
            bannerScript.Init(UnitId(androidBannerId, "demo-banner-yandex"));
        }

        static string UnitId(string androidId, string demoId)
        {
            if (Application.platform == RuntimePlatform.Android && !Debug.isDebugBuild &&
                !string.IsNullOrWhiteSpace(androidId) && androidId.Trim().StartsWith("R-M-", StringComparison.Ordinal))
                return androidId.Trim();

            Debug.Log($"[Ads] Test mode: {demoId}");
            return demoId;
        }

        void OnGameOver()
        {
            losses++;
            CheckRequirements();
        }

        void OnLevelComplete(ScoreData _)
        {
            wins++;
            CheckRequirements();
        }

        void CheckRequirements()
        {
            // Never interrupt a throw, restart or level load. Missed slots wait for another result.
            if (wins < levelCompleteRequirement && losses < gameOverRequirement) return;
            if (Time.realtimeSinceStartupAsDouble >= nextShowTime)
                interstitialScript.ShowInterstitial();
        }

        void OnShown()
        {
            wins = losses = 0;
            nextShowTime = Time.realtimeSinceStartupAsDouble + minimumIntervalSeconds;
        }

        void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.OnGameOverEvent.RemoveListener(OnGameOver);
                gameManager.OnInGameEnterEvent.RemoveListener(bannerScript.Show);
                gameManager.OnInGameExitEvent.RemoveListener(bannerScript.Hide);
            }
            if (levelManager != null)
                levelManager.OnFinishedLevelEvent.RemoveListener(OnLevelComplete);
        }
    }
}
