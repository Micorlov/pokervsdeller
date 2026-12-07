using System;
using System.IO;
using Showdown.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orlov.CrossPromo
{
    /// <summary>
    /// Blackjack 21 house promo: the shared Orlov Bj21Promo, with the card drawn in this app's UI Toolkit kit
    /// instead of a uGUI canvas (the app has no uGUI or EventSystem). Additive; this app shows no ads.
    /// - <see cref="ShowCard"/>: from Settings > "More games" (any time).
    /// - <see cref="TryAutoShow"/>: from Home after app start. Shows from session 3, at most every 3 days,
    ///   max 5 times, never again after a store tap or when Blackjack 21 is installed.
    /// Debug: create file "bj21promo_force" in Application.persistentDataPath to bypass the gates.
    /// </summary>
    public static class Bj21Promo
    {
        public const string Package = "com.micorlov.blackjack21_v2";
        public const string Title = "Blackjack 21 – Big Cards";
        public const string Pitch = "Free offline blackjack with big, easy-to-read cards";
        public const string Campaign = "bj21";
        public const int FirstSession = 3;
        public const int MaxShows = 5;
        public static readonly TimeSpan Cooldown = TimeSpan.FromDays(3);

        const string KSessions = "orlov.bj21.sessions";
        const string KShows = "orlov.bj21.shows";
        const string KLast = "orlov.bj21.lastUtcTicks";
        const string KDone = "orlov.bj21.done";
        static readonly Color Green = new Color32(26, 140, 70, 255);

        /// <summary>(eventName, placement) with eventName crosspromo_impression / crosspromo_click / crosspromo_close; campaign is always bj21.</summary>
        public static event Action<string, string> EventLogged;

        static string _slug = "unknown";
        static bool _sessionCounted;
        static VisualElement _open;
        static string _placement;

        public static bool IsOpen => _open != null;
        public static string Slug => _slug;

        /// <summary>Call once at app start with the utm_source slug. Counts one session per process.</summary>
        public static void Init(string slug)
        {
            if (!string.IsNullOrEmpty(slug)) _slug = slug;
            if (_sessionCounted) return;
            _sessionCounted = true;
            PlayerPrefs.SetInt(KSessions, PlayerPrefs.GetInt(KSessions, 0) + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Pure gate, unit-tested.</summary>
        public static bool Eligible(int sessions, int shows, long lastShownUtcTicks, bool done, DateTime nowUtc)
        {
            if (done || sessions < FirstSession || shows >= MaxShows) return false;
            return lastShownUtcTicks <= 0 || nowUtc - new DateTime(lastShownUtcTicks, DateTimeKind.Utc) >= Cooldown;
        }

        static bool Forced()
        {
            try { return File.Exists(Path.Combine(Application.persistentDataPath, "bj21promo_force")); }
            catch (Exception) { return false; }
        }

        /// <summary>Occasional promo card. Returns true if shown.</summary>
        public static bool TryAutoShow(Func<bool> canShow = null)
        {
            if (IsOpen) return false;
            bool forced = Forced();
            if (!forced)
            {
                long last = long.TryParse(PlayerPrefs.GetString(KLast, "0"), out var t) ? t : 0;
                if (!Eligible(PlayerPrefs.GetInt(KSessions, 0), PlayerPrefs.GetInt(KShows, 0), last,
                        PlayerPrefs.GetInt(KDone, 0) == 1, DateTime.UtcNow)) return false;
            }
            if (canShow != null && !canShow()) return false;
            if (!forced && IsInstalled())
            {
                PlayerPrefs.SetInt(KDone, 1);
                PlayerPrefs.Save();
                return false;
            }
            PlayerPrefs.SetInt(KShows, PlayerPrefs.GetInt(KShows, 0) + 1);
            PlayerPrefs.SetString(KLast, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
            Show("auto");
            return true;
        }

        /// <summary>The same card, opened from a "More games" entry.</summary>
        public static void ShowCard() => Show("menu");

        public static string MarketUrl() => "market://details?id=" + Package + "&referrer=" + Referrer();
        public static string WebUrl() => "https://play.google.com/store/apps/details?id=" + Package + "&referrer=" + Referrer();
        static string Referrer() => "utm_source%3D" + Uri.EscapeDataString(_slug) + "%26utm_medium%3Dcrosspromo%26utm_campaign%3D" + Campaign;

        /// <summary>Opens Play on Blackjack 21 (market://, else https) and stops the auto card for good.</summary>
        public static void OpenStore(string placement)
        {
            Log("crosspromo_click", placement);
            PlayerPrefs.SetInt(KDone, 1);
            PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", MarketUrl()))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW", uri))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    using (intent.Call<AndroidJavaObject>("addFlags", 0x10000000)) { } // FLAG_ACTIVITY_NEW_TASK
                    activity.Call("startActivity", intent);
                    return;
                }
            }
            catch (Exception) { } // no Play Store app: use the web listing
#endif
            Application.OpenURL(WebUrl());
        }

        /// <summary>Needs &lt;queries&gt;&lt;package android:name="com.micorlov.blackjack21_v2"/&gt;&lt;/queries&gt; in the manifest on Android 11+ (added by Bj21PromoManifest).</summary>
        public static bool IsInstalled()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
                using (pm.Call<AndroidJavaObject>("getPackageInfo", Package, 0)) { return true; }
            }
            catch (Exception) { return false; } // NameNotFoundException
#else
            return false;
#endif
        }

        static void Log(string name, string placement)
        {
            Debug.Log("[Bj21Promo] " + name + " placement=" + placement + " source=" + _slug);
            try { EventLogged?.Invoke(name, placement); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Closes the card. Returns whether one was open, so the Android back key knows the press was spent.</summary>
        public static bool Close()
        {
            if (_open == null) return false;
            Log("crosspromo_close", _placement);
            _open.RemoveFromHierarchy();
            _open = null;
            return true;
        }

        static void Show(string placement)
        {
            if (IsOpen || UiHost.Instance == null) return;
            _placement = placement;

            // Scrim over the whole screen swallows taps so nothing behind is pressed by accident. It does not open the store.
            var scrim = Ui.View("bj21-promo").AbsFill().Bg(new Color(0f, 0f, 0f, 0.7f)).Center().Pad(Theme.Spacing.Lg);
            scrim.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            scrim.RegisterCallback<PointerUpEvent>(evt => evt.StopPropagation());

            var card = Ui.View().WPct(100).MaxW(360).Bg(Theme.Colors.PanelSolid)
                .Radius(Theme.Radii.Lg).Border(1, Theme.Colors.BorderStrong).Pad(Theme.Spacing.Md);

            var top = Ui.View().Row().AlignItems(Align.Center).Justify(Justify.SpaceBetween);
            top.Add(Ui.Text("Our other game · Sponsored by Orlov Games", 13, Theme.Colors.TextMuted).Flex());
            // Real close button, visible and active immediately, 54 dp target.
            var close = Ui.View("bj21-close").Size(Theme.MinTouchTarget, Theme.MinTouchTarget).Center()
                .Radius(Theme.MinTouchTarget / 2).OnTap(() => Close());
            close.Add(Ui.Text("X", 22, Theme.Colors.Text, true, TextAnchor.MiddleCenter));
            top.Add(close);
            card.Add(top);

            var body = Ui.View().Row().AlignItems(Align.Center).MarginTop(Theme.Spacing.Sm);
            var tex = Resources.Load<Texture2D>("CrossPromo/icons/blackjack21");
            if (tex != null) body.Add(Ui.Picture(tex, 84, 84).Radius(Theme.Radii.Xs).MarginRight(Theme.Spacing.Md));
            var words = Ui.View().Flex();
            words.Add(Ui.Text(Title, 22, Theme.Colors.Text, true));
            words.Add(Ui.Text(Pitch, 16, Theme.Colors.TextMuted).MarginTop(Theme.Spacing.Xs));
            body.Add(words);
            card.Add(body);

            var get = Ui.View("bj21-get").MinH(Theme.MinTouchTarget).Center().Bg(Green).Radius(Theme.Radii.Sm)
                .MarginTop(Theme.Spacing.Lg).OnTap(() => { OpenStore(placement); Close(); });
            get.Add(Ui.Text("Get it on Google Play", 19, Color.white, true, TextAnchor.MiddleCenter));
            card.Add(get);

            scrim.Add(card);
            UiHost.Instance.Ground.Add(scrim);
            _open = scrim;
            Anim.Fade(scrim, 0f, 1f, Showdown.UI.Motion.Base);
            Log("crosspromo_impression", placement);
        }
    }
}
