/*
 * This file is a part of the Yandex Advertising Network
 *
 * Version for Android (C) 2023 YANDEX
 *
 * You may not use this file except in compliance with the License.
 * You may obtain a copy of the License at https://legal.yandex.com/partner_ch/
 */

using System;
using System.Collections;
using BasketBounce.Systems;
using UnityEngine;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace BasketBounce.Ads
{
    public class YandexMobileAdsInterstitialScript : MonoBehaviour
    {
        InterstitialAdLoader loader;
        Interstitial ad;
        AdRequest request;
        Action onShown;
        bool showing, loading;
        public bool Showing => showing;
        int retries;

        public void Init(string unitId, Action shown)
        {
            try
            {
                onShown = shown;
                request = new AdRequest(unitId);
                loader = new InterstitialAdLoader();
                RequestInterstitial();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] Interstitial unavailable: {error.Message}");
            }
        }

        void RequestInterstitial()
        {
            if (loader == null || loading || ad != null) return;
            try
            {
                loading = true;
                loader.LoadAd(request, OnLoaded, OnLoadFailed);
            }
            catch (Exception error)
            {
                loading = false;
                Debug.LogWarning($"[Ads] Interstitial request failed: {error.Message}");
            }
        }

        void OnLoaded(Interstitial loadedAd)
        {
            if (!this)
            {
                loadedAd.Destroy();
                return;
            }
            loading = false;
            retries = 0;
            ad = loadedAd;
            ad.OnAdShown += OnShown;
            ad.OnAdDismissed += OnDismissed;
            ad.OnAdFailedToShow += OnShowFailed;
            ad.OnAdImpression += OnImpression;
            Debug.Log("[Ads] Interstitial loaded");
        }

        void OnLoadFailed(AdFailedToLoadEventArgs args)
        {
            if (!this) return;
            loading = false;
            Debug.LogWarning($"[Ads] Interstitial load failed: {args.Message}");
            if (retries < 3)
                StartCoroutine(Retry(++retries));
        }

        IEnumerator Retry(int attempt)
        {
            yield return new WaitForSecondsRealtime(10 * attempt);
            RequestInterstitial();
        }

        public void ShowInterstitial()
        {
            if (showing || ad == null) return;
            try
            {
                showing = true;
                ad.Show();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] Interstitial show failed: {error.Message}");
                Reload();
            }
        }

        void OnShown(object sender, EventArgs args)
        {
            Debug.Log("[Ads] Interstitial shown");
            onShown();
        }

        void OnImpression(object sender, ImpressionData args)
        {
            Debug.Log("[Ads] Interstitial impression");
            GameAnalytics.InterstitialImpression();
        }

        void OnDismissed(object sender, EventArgs args)
        {
            GameAnalytics.InterstitialClosed();
            Reload();
        }

        void OnShowFailed(object sender, AdFailureEventArgs args)
        {
            Debug.LogWarning($"[Ads] Interstitial show failed: {args.Message}");
            Reload();
        }

        void Reload()
        {
            showing = false;
            ad.Destroy();
            ad = null;
            RequestInterstitial();
        }

        void OnDestroy()
        {
            if (loading) loader.CancelLoading();
            ad?.Destroy();
        }
    }
}
