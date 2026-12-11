using System;
using UnityEngine;
using Unity.Services.LevelPlay;

namespace Fener
{
    /// LevelPlay: SDK init plus one rewarded ad unit ("continue with +2 hearts" after a defeat).
    /// The player always chooses to watch; there are no forced ads in the game.
    public class Ads : MonoBehaviour
    {
        const string AppKey = "2a756e6ad";
        const string RewardedUnitId = "hr3af15icprlt9ev";
        const string BannerUnitId = "g8b5e77hufdxjbat";

        static Ads I;
        LevelPlayRewardedAd rewardedAd;
        LevelPlayBannerAd bannerAd;
        bool bannerWanted, bannerLoaded;
        bool initialized;
        Action onReward, onDone;
        bool rewardedThisShow;

        /// True when a rewarded ad is loaded and can be offered right now.
        public static bool RewardedReady => I && I.rewardedAd != null && I.rewardedAd.IsAdReady();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Ads");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Ads>();
        }

        void Start()
        {
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.Init(AppKey);
        }

        void OnInitSuccess(LevelPlayConfiguration config)
        {
            Debug.Log("LevelPlay SDK initialized successfully");
            initialized = true;
            rewardedAd = new LevelPlayRewardedAd(RewardedUnitId);
            rewardedAd.OnAdLoaded += OnAdLoaded;
            rewardedAd.OnAdLoadFailed += OnAdLoadFailed;
            rewardedAd.OnAdDisplayFailed += OnAdDisplayFailed;
            rewardedAd.OnAdRewarded += OnAdRewarded;
            rewardedAd.OnAdClosed += OnAdClosed;
            LoadAd();

            // menu-only banner at the top; never shown during a level
            var cfg = new LevelPlayBannerAd.Config.Builder();
            cfg.SetSize(LevelPlayAdSize.BANNER);
            cfg.SetPosition(LevelPlayBannerPosition.TopCenter);
            cfg.SetDisplayOnLoad(false);
            bannerAd = new LevelPlayBannerAd(BannerUnitId, cfg.Build());
            bannerAd.OnAdLoaded += OnBannerLoaded;
            bannerAd.OnAdLoadFailed += OnBannerLoadFailed;
            bannerAd.LoadAd();
        }

        /// Show the banner on menu screens, hide it in levels.
        public static void SetBanner(bool show)
        {
            if (!I) return;
            I.bannerWanted = show;
            I.ApplyBanner();
        }

        void ApplyBanner()
        {
            if (bannerAd == null || !bannerLoaded) return;
            if (bannerWanted) bannerAd.ShowAd(); else bannerAd.HideAd();
        }

        void OnBannerLoaded(LevelPlayAdInfo adInfo) { bannerLoaded = true; ApplyBanner(); }

        void OnBannerLoadFailed(LevelPlayAdError error) => Debug.LogWarning($"Banner failed to load: {error.ErrorMessage}");

        void OnInitFailed(LevelPlayInitError error)
        {
            Debug.LogError($"LevelPlay initialization failed: {error.ErrorMessage}");
        }

        public void LoadAd()
        {
            if (initialized && rewardedAd != null) rewardedAd.LoadAd();
        }

        /// Shows the rewarded ad. reward runs only if the player watched it to the end;
        /// done always runs once the ad is gone (or could not be shown).
        public static void ShowRewarded(Action reward, Action done)
        {
            if (!RewardedReady) { done?.Invoke(); return; }
            I.onReward = reward; I.onDone = done; I.rewardedThisShow = false;
            I.rewardedAd.ShowAd();
        }

        void OnAdLoaded(LevelPlayAdInfo adInfo) => Debug.Log("Rewarded ad loaded");

        void OnAdLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning($"Rewarded ad failed to load: {error.ErrorMessage}");
            CancelInvoke(nameof(LoadAd));
            Invoke(nameof(LoadAd), 30f);
        }

        void OnAdDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogWarning($"Rewarded ad failed to show: {error.ErrorMessage}");
            Finish();
            LoadAd();
        }

        void OnAdRewarded(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            Debug.Log("Rewarded ad: reward earned");
            rewardedThisShow = true;
        }

        void OnAdClosed(LevelPlayAdInfo adInfo)
        {
            Debug.Log("Rewarded ad closed");
            // the reward event may arrive just after the close event: give it a moment
            StartCoroutine(FinishSoon());
            LoadAd();   // have the next one ready for the next defeat
        }

        System.Collections.IEnumerator FinishSoon()
        {
            for (float t = 0; t < 1.5f && !rewardedThisShow; t += Time.unscaledDeltaTime) yield return null;
            Finish();
        }

        void Finish()
        {
            var r = rewardedThisShow ? onReward : null;
            var d = onDone;
            onReward = onDone = null; rewardedThisShow = false;
            r?.Invoke();
            d?.Invoke();
        }

        void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            if (rewardedAd != null)
            {
                rewardedAd.OnAdLoaded -= OnAdLoaded;
                rewardedAd.OnAdLoadFailed -= OnAdLoadFailed;
                rewardedAd.OnAdDisplayFailed -= OnAdDisplayFailed;
                rewardedAd.OnAdRewarded -= OnAdRewarded;
                rewardedAd.OnAdClosed -= OnAdClosed;
                rewardedAd.DestroyAd();
            }
            if (bannerAd != null)
            {
                bannerAd.OnAdLoaded -= OnBannerLoaded;
                bannerAd.OnAdLoadFailed -= OnBannerLoadFailed;
                bannerAd.DestroyAd();
            }
        }
    }
}
