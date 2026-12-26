using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Dealer
{
    public enum Collection { Off, Ask, On }

    public static class AnalyticsPolicy
    {
        // ISO 3166 alpha-2 (Android network) and alpha-3 (Apple storefront).
        // The region is only used on the device. Do not infer location from UI language.
        const string OptIn = " AT AUT BE BEL BG BGR HR HRV CY CYP CZ CZE DK DNK EE EST FI FIN FR FRA " +
            "DE DEU GR GRC HU HUN IE IRL IT ITA LV LVA LT LTU LU LUX MT MLT NL NLD PL POL PT PRT " +
            "RO ROU SK SVK SI SVN ES ESP SE SWE IS ISL LI LIE NO NOR GB GBR CH CHE ";

        public static Collection Resolve(string country, int choice)
        {
            if (choice == 1) return Collection.On;
            if (choice != 0 || string.IsNullOrWhiteSpace(country)) return Collection.Off;
            string code = country.Trim().ToUpperInvariant();
            if (OptIn.Contains(" "+code+" ")) return Collection.Ask;
            // Only enable automatic collection in reviewed markets. Unmapped regions can
            // opt in under Settings without seeing a launch dialog.
            return code == "US" || code == "USA" ? Collection.On : Collection.Off;
        }
    }

    public sealed partial class PokerApp
    {
        const string AnalyticsKey = "dealer.analytics.v1";
        bool collecting, startupChoice;
        View? trackedView;
#if UNITY_ANDROID && !UNITY_EDITOR
        const string AnalyticsClass = "com.micorlov.pokervsdealer.PokerAnalytics";
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern string DealerAnalyticsCountry();
        [DllImport("__Internal")] static extern void DealerAnalyticsEnable(int enabled);
        [DllImport("__Internal")] static extern void DealerAnalyticsLog(string name,string json);
#endif
        bool BeginAnalytics()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            int choice = PlayerPrefs.GetInt(AnalyticsKey);
            string country = "";
            if (choice == 0)
            {
#if UNITY_ANDROID
                try
                {
                    using var bridge = new AndroidJavaClass(AnalyticsClass);
                    country = bridge.CallStatic<string>("country");
                }
                catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); }
#else
                country = DealerAnalyticsCountry();
#endif
            }
            var policy = AnalyticsPolicy.Resolve(country, choice);
            SetCollection(policy == Collection.On);
            if (policy == Collection.Ask)
            {
                startupChoice = true;
                view = View.Analytics;
                Redraw();
                return true;
            }
#endif
            return false;
        }

        void SetCollection(bool allow)
        {
            collecting = false;
            trackedView = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass(AnalyticsClass);
                bridge.CallStatic("enable",allow);
            }
            catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); return; }
#elif UNITY_IOS && !UNITY_EDITOR
            DealerAnalyticsEnable(allow ? 1 : 0);
#endif
            collecting = allow;
            if (allow && (startupChoice || view != View.Analytics)) Track("game_open", ("level",player.Level), ("hands",player.hands),
                ("chips",player.chips), ("resume_hand",player.inHand ? 1 : 0));
        }

        void AnalyticsChoice(bool allow)
        {
            PlayerPrefs.SetInt(AnalyticsKey,allow ? 1 : -1);
            PlayerPrefs.Save();
            if (allow != collecting) SetCollection(allow);
            if (!startupChoice) { Open(View.Settings); return; }
            startupChoice = false;
            view = View.Lobby;
            EnterGame();
        }

        void AnalyticsPage()
        {
            float y = (H-950)/2;
            Icon(page,"lock-keyhole",318,y,84,Gold);
            Shine(page,"Game analytics",22,y+116,676,80,46,Gold);
            Label(page,"Help us improve "+Application.productName+"?",24,y+220,672,64,32,White,TextAnchor.MiddleCenter,bold);
            Label(page,"Google Analytics uses an app instance ID to\nmeasure screens, game results, rewards and\nplay time. It also processes device information\nand approximate location.",32,y+306,656,202,26);
            Label(page,"You can play either way and change your\nchoice in Settings at any time.",28,y+524,664,104,26,Muted);
            var link = Label(page,"Google privacy policy  ↗",40,y+642,640,78,24,Mint);
            Tap(link,()=>Application.OpenURL("https://policies.google.com/privacy"));
            ActionButton("Allow",42,y+764,636,94,()=>AnalyticsChoice(true));
            var decline = Label(page,"Don't allow",42,y+870,636,94,31,White,TextAnchor.MiddleCenter,bold);
            Tap(decline,()=>AnalyticsChoice(false));
        }

        [Serializable] struct Field
        {
            public string key, text;
            public long number;
            public bool numeric;
        }
        [Serializable] struct Payload { public Field[] fields; }

        void Track(string name, params (string key,object value)[] values)
        {
            if (!collecting) return;
            var fields = new Field[values.Length];
            for (int i=0;i<values.Length;i++)
            {
                var (key,value) = values[i];
                fields[i] = value is string text ? new Field {key=key, text=text}
                    : new Field {key=key, numeric=true, number=Convert.ToInt64(value)};
            }
            string json = JsonUtility.ToJson(new Payload {fields=fields});
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass(AnalyticsClass);
                bridge.CallStatic("log",name,json);
            }
            catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            DealerAnalyticsLog(name,json);
#endif
        }

        void TrackScreen()
        {
            if (!collecting || trackedView == view) return;
            trackedView = view;
            // A delayed Firebase startup misses Android's first Activity.onResume.
            // The standard screen_view event is dropped until the next resume.
            if (view != View.Analytics) Track("game_screen",("game_view",view.ToString()));
        }

        string Mode => player.InDuel ? "duel" : player.players == 1 ? "solo" : "bots";
        void TrackResult()
        {
            if (!collecting) return;
            var hero = round.seats[0];
            string room = Career.Cities[player.room];
            Track("hand_complete",("mode",Mode),("room",room),("players",player.players),
                ("outcome",hero.payout == 0 ? "loss" : round.winners > 1 ? "tie" : "win"),
                ("hand_rank",Poker.Names[Poker.Category(hero.score)]),("held",HeldCount()),
                ("hands",player.hands),("wins",player.wins),("streak",player.streak),
                ("level",player.Level),("xp_earned",player.LastXP),("entry",round.stake),
                ("payout",hero.payout),("bonus",player.LastBonus),("chips",player.chips));
            if (player.lastHand.levelPrize > 0) Track("level_up",("level",player.Level));
            if (player.InDuel && player.Match(player.room).Finished)
                Track("duel_complete",("room",room),("player_score",player.Match(player.room).you),
                    ("dealer_score",player.Match(player.room).dealer));
            if (Game != null) Track("bonus_offer",("game",Game.Kind.ToString()));
        }
    }
}
