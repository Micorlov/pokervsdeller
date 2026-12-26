using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        bool BannerScreen => view == View.Lobby || view == View.Rewards || view == View.Stats;

        public static bool AllowBreak(Career profile, int baselineHands, long elapsedMs) =>
            !profile.inHand && profile.hands - baselineHands >= 5 && elapsedMs >= 120_000 &&
            (!profile.InDuel || profile.Match(profile.room).Finished);

        bool privacyRequired, adLayoutChanged;
        int bannerHeight;
        Action afterAd;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject ads;
#if DEVELOPMENT_BUILD || POKER_TEST_ADS
        const string BannerId = "ca-app-pub-3940256099942544/9214589741";
        const string BreakId = "ca-app-pub-3940256099942544/1033173712";
#else
        const string BannerId = "ca-app-pub-2693008307172998/6225628347";
        const string BreakId = "ca-app-pub-2693008307172998/1158948588";
#endif
        const string LastAd = "dealer.lastInterstitialMs";
        const string LastAdHands = "dealer.lastInterstitialHands";
        int layoutVersion;

        // Android draws over Unity. Let the new screen replace the old table before revealing the banner.
        System.Collections.IEnumerator RevealBanner(int version, int width, int bottom, int reserve)
        {
            yield return new WaitForEndOfFrame();
            yield return null;
            if (version == layoutVersion && BannerScreen && reserve == bannerHeight)
                ads?.Call("layout", width, bottom, reserve, true);
        }

        void StartAdInterval()
        {
            PlayerPrefs.SetString(LastAd, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString());
            PlayerPrefs.SetInt(LastAdHands, player.hands);
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused) => ads?.Call("pause", paused);
        void OnDestroy()
        {
            ads?.Call("destroy");
            ads?.Dispose();
        }

        [Preserve] public void AdsHeight(string pixels)
        {
            if (int.TryParse(pixels, out int h) && bannerHeight != h)
            {
                bannerHeight = h;
                if (BannerScreen) adLayoutChanged = true;
            }
        }

        [Preserve] public void AdsPrivacy(string required)
        {
            privacyRequired = required == "1";
            if (view == View.Settings) adLayoutChanged = true;
        }

        [Preserve] public void AdsFinished(string shown)
        {
            if (shown == "1") StartAdInterval();
            var next = afterAd;
            afterAd = null;
            next?.Invoke();
        }
#endif

        void ShowPrivacy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            ads?.Call("privacy");
#endif
        }

        Rect GameArea()
        {
            adLayoutChanged = false;
            var rect = Screen.safeArea;
            if (rect.width < 1 || rect.height < 1) rect = new Rect(0,0,Screen.width,Screen.height);
#if UNITY_ANDROID && !UNITY_EDITOR
            bool practiceMode = view == View.Practice;
            try
            {
                if (ads == null && !practiceMode && view != View.Analytics)
                {
                    // Old builds stored a timestamp but no hand count. Start a full interval on upgrade.
                    if (!PlayerPrefs.HasKey(LastAdHands)) StartAdInterval();
                    ads = new AndroidJavaObject("com.micorlov.pokervsdealer.PokerAds",
                        gameObject.name, BannerId, BreakId);
                }
                int reserve = BannerScreen ? bannerHeight : 0;
                layoutVersion++;
                if (reserve > 0)
                    StartCoroutine(RevealBanner(layoutVersion, (int)rect.width, (int)rect.yMin, reserve));
                else
                    ads?.Call("layout", (int)rect.width, (int)rect.yMin, 0, BannerScreen);
                rect.yMin += reserve;
            }
            catch (AndroidJavaException e) { Debug.LogWarning(e.Message); }
#endif
            return rect;
        }

        // Wait for dismissal before charging for the next deal.
        void AfterResult(Action next)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int baseline = PlayerPrefs.GetInt(LastAdHands, player.hands);
            if (!long.TryParse(PlayerPrefs.GetString(LastAd), out long last) || last > now ||
                baseline > player.hands)
            {
                StartAdInterval();
                next();
                return;
            }
            bool eligible = AllowBreak(player, baseline, now - last);
#if DEVELOPMENT_BUILD || POKER_TEST_ADS
            Debug.Log($"Ad check hands={player.hands - baseline} elapsedMs={now - last} duel={player.InDuel} eligible={eligible}");
#endif
            if (ads != null && eligible)
            {
                StopAnnouncement();
                afterAd = next;
                try { ads.Call("showBreak"); return; }
                catch (AndroidJavaException e) { Debug.LogWarning(e.Message); afterAd = null; }
            }
#endif
            next();
        }
    }
}
