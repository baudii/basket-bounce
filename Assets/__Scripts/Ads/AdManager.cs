using System;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Models;
using BasketBounce.Systems;
using UnityEngine;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace BasketBounce.Ads
{
    public class AdManager : MonoBehaviour
    {
        [Header("Android release only. Empty IDs use Yandex test ads.")]
        [SerializeField] string androidBannerId;
        [SerializeField] string androidInterstitialId;
        [SerializeField] string androidRewardedId;
        [SerializeField, Min(0)] float minimumIntervalSeconds = 180;
        [SerializeField, Min(1)] int gameOverRequirement = 8, levelCompleteRequirement = 5;
        [SerializeField] YandexMobileAdsInterstitialScript interstitialScript;
        [SerializeField] YandexMobileAdsBannerScript bannerScript;

        GameManager gameManager;
        LevelManager levelManager;
        int losses, wins;
        double lastFullscreen;
        RewardedAdLoader loader;
        RewardedAd rewarded;
        bool loading, showing;
        int failures;
        public bool LaserReady => rewarded != null && !showing && !interstitialScript.Showing;
        public bool LoadingLaser => loading;
        public bool RecentlyAdvertised => showing || interstitialScript.Showing ||
            (lastFullscreen > 0 && gameManager.PlaySeconds - lastFullscreen < 60);

        public void Init(GameManager game, LevelManager levels)
        {
            if (gameManager != null) return;

            // Android reads the age restriction from the manifest before SDK auto-initialization.
#if UNITY_IOS && !UNITY_EDITOR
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
#if !UNITY_EDITOR
            game.OnGameOverEvent.AddListener(OnGameOver);
            levels.OnFinishedLevelEvent.AddListener(OnLevelComplete);
            game.OnInGameEnterEvent.AddListener(bannerScript.Show);
            game.OnInGameExitEvent.AddListener(bannerScript.Hide);
            interstitialScript.Init(UnitId(androidInterstitialId, "demo-interstitial-yandex"), OnShown);
            bannerScript.Init(UnitId(androidBannerId, "demo-banner-yandex"));
#endif
            RequestLaser();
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
            if (!showing && gameManager.PlaySeconds - lastFullscreen >= minimumIntervalSeconds)
                interstitialScript.ShowInterstitial();
        }

        void OnShown()
        {
            wins = losses = 0;
            lastFullscreen = gameManager.PlaySeconds;
        }

        void OnEnable()
        {
            if (gameManager != null) RequestLaser();
        }

        public void RequestLaser()
        {
            if (gameManager == null || loading || rewarded != null || !isActiveAndEnabled) return;
            CancelInvoke(nameof(RequestLaser));
            loading = true;
            try
            {
                loader ??= new RewardedAdLoader();
                var request = new AdRequest(UnitId(androidRewardedId, "demo-rewarded-yandex"));
                loader.LoadAd(request, OnLaserLoaded, error => LaserUnavailable(error.Message));
            }
            catch (Exception error) { LaserUnavailable(error.Message); }
        }

        void LaserUnavailable(string reason)
        {
            if (!this) return;
            loading = false;
            Debug.LogWarning($"[Ads] Rewarded unavailable: {reason}");
            if (isActiveAndEnabled && ++failures <= 3)
                Invoke(nameof(RequestLaser), 10 * failures);
        }

        void OnLaserLoaded(RewardedAd ad)
        {
            if (!this) { ad.Destroy(); return; }
            loading = false;
            failures = 0;
            rewarded = ad;
            ad.OnAdShown += (_, _) => OnShown();
            ad.OnAdImpression += (_, _) => GameAnalytics.RewardedImpression();
            ad.OnRewarded += (_, _) => GrantReward(ad);
            ad.OnAdDismissed += (_, _) => FinishRewarded(ad);
            ad.OnAdFailedToShow += (_, error) =>
            {
                Debug.LogWarning($"[Ads] Rewarded show failed: {error.Message}");
                FinishRewarded(ad);
            };
            Debug.Log("[Ads] Rewarded loaded");
        }

        void GrantReward(RewardedAd ad)
        {
            if (showing && rewarded == ad) levelManager.UnlockLaserFromAd();
        }

        public void ShowLaser()
        {
            if (!LaserReady || !gameManager.IsPlaying || !levelManager.NeedsLaserAd) return;
            showing = true;
            gameManager.Pause();
            levelManager.OnLevelSetupEvent.AddListener(CancelRewarded);
            try
            {
                var ad = rewarded;
                ad.Show();
#if UNITY_EDITOR
                // Yandex's editor client loads a dummy ad but never sends playback callbacks.
                if (!Application.isBatchMode)
                {
                    if (UnityEditor.EditorUtility.DisplayDialog("Тест рекламы в Unity",
                        "Досмотреть рекламу и открыть лазер на этом уровне?", "Досмотреть", "Закрыть"))
                        GrantReward(ad);
                    FinishRewarded(ad);
                }
#endif
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] Rewarded show failed: {error.Message}");
                FinishRewarded(rewarded);
            }
        }

        void FinishRewarded(RewardedAd ad)
        {
            if (!showing || ad != rewarded) return;
            CancelRewarded(null);
            gameManager.ResumeGame();
            RequestLaser();
        }

        void CancelRewarded(LevelData _)
        {
            if (!showing) return;
            showing = false;
            if (levelManager != null) levelManager.OnLevelSetupEvent.RemoveListener(CancelRewarded);
            rewarded.Destroy();
            rewarded = null;
        }

        void OnDisable()
        {
            CancelInvoke(nameof(RequestLaser));
            CancelRewarded(null);
        }

        void OnDestroy()
        {
            if (loading) loader?.CancelLoading();
            rewarded?.Destroy();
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
