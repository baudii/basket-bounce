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
    public class YandexMobileAdsBannerScript : MonoBehaviour
    {
        Banner banner;
        AdRequest request;
        bool visible, loaded;
        int retries;

        public void Init(string unitId)
        {
            try
            {
                int width = ScreenUtils.ConvertPixelsToDp((int)Screen.safeArea.width);
                request = new AdRequest(unitId);
                banner = new Banner(BannerAdSize.Sticky(width), AdPosition.BottomCenter);
                banner.OnAdLoaded += OnLoaded;
                banner.OnAdFailedToLoad += OnFailed;
                banner.OnImpression += OnImpression;
                banner.Hide();
                RequestBanner();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] Banner unavailable: {error.Message}");
            }
        }

        void RequestBanner()
        {
            try
            {
                banner.LoadAd(request);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ads] Banner request failed: {error.Message}");
            }
        }

        public void Show()
        {
            visible = true;
            if (loaded) banner.Show();
        }

        public void Hide()
        {
            visible = false;
            if (loaded) banner.Hide();
        }

        void OnLoaded(object sender, EventArgs args)
        {
            Debug.Log("[Ads] Banner loaded");
            loaded = true;
            retries = 0;
            if (visible) banner.Show();
            else banner.Hide();
        }

        void OnFailed(object sender, AdFailureEventArgs args)
        {
            Debug.LogWarning($"[Ads] Banner load failed: {args.Message}");
            if (!loaded && retries < 3)
                StartCoroutine(Retry(++retries));
        }

        IEnumerator Retry(int attempt)
        {
            yield return new WaitForSecondsRealtime(10 * attempt);
            if (!loaded) RequestBanner();
        }

        void OnImpression(object sender, ImpressionData args)
        {
            Debug.Log("[Ads] Banner impression");
            GameAnalytics.BannerImpression();
        }

        void OnDestroy()
        {
            if (banner == null) return;
            banner.OnAdLoaded -= OnLoaded;
            banner.OnAdFailedToLoad -= OnFailed;
            banner.OnImpression -= OnImpression;
            banner.Destroy();
            banner = null;
        }
    }
}
