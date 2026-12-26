using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Dealer
{
    public sealed partial class PokerApp
    {
        float nextEveningCheck;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        bool refreshInvites = true;
#endif
        int inviteState; // 0 off, 1 on, 2 awaiting permission, 3 blocked

        void OnApplicationFocus(bool focused)
        {
            if (!focused) return;
            TimeZoneInfo.ClearCachedData();
            nextEveningCheck = 0;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            refreshInvites = true;
#endif
        }

        void CheckEvening()
        {
            if (!Application.isFocused || Time.unscaledTime < nextEveningCheck) return;
            nextEveningCheck = Time.unscaledTime + 1;
            int oldState = inviteState;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (refreshInvites && inviteState!=2)
            {
                if (AndroidInvites("enabled")) inviteState = 1;
                else if (inviteState == 1) inviteState = 3;
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (refreshInvites) ConfigureIOS(-1);
            inviteState = DealerInviteStatus();
#endif
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            refreshInvites = false;
#endif
            if (view == View.Practice) return;
            int previousWindow = player.lastEvening;
            int bonus = player.CollectEvening(DateTime.Now);
            if (previousWindow != player.lastEvening) Save();
            bool redraw = oldState != inviteState && (view == View.Settings || view == View.Rewards);
            if (bonus > 0)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try { using var bridge = new AndroidJavaClass(InviteClass);
                      using var activity = Activity();
                      bridge.CallStatic("collected", activity); }
                catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
                DealerClearInvites();
#endif
                redraw |= view != View.Table || !playingBonus;
            }
            if (redraw) Redraw();
            if (bonus > 0)
            {
                Track("reward_claim",("reward_source","evening"),("chips",bonus));
                // Separate from the page so the toast survives a screen transition.
                var toast = Box(canvas.transform,(Screen.width/canvas.scaleFactor-510)/2,
                    (Screen.height-Screen.safeArea.yMax)/canvas.scaleFactor+108,510,72,"0B344C",28);
                Label(toast.transform,"Evening gift   +"+Money(bonus)+" chips",10,0,490,72,27,Gold,TextAnchor.MiddleCenter,bold);
                Destroy(toast.gameObject,3.5f);
            }
        }

        void InviteButton(float y)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            string status = inviteState == 1 ? "On" : inviteState == 2 ? "Pending" : "Off";
            ActionButton("Dealer notifications at 8 PM    "+status,24,y,672,86,ToggleInvites,false);
            Label(page,inviteState==3 ? "Allow notifications in device settings, then turn on here." :
                "Daily invitation to play   •   +"+Career.EveningChips+" chips even if off",24,y+87,672,42,22,Muted);
#else
            Label(page,"Evening gift   +"+Career.EveningChips+" chips at 8 PM local time",24,y,672,92,25,Gold);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const string InviteClass = "com.micorlov.pokervsdealer.EveningDealer";
        const string NotifyPermission = "android.permission.POST_NOTIFICATIONS";
        static AndroidJavaObject Activity()
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return unity.GetStatic<AndroidJavaObject>("currentActivity");
        }
        static bool AndroidInvites(string method, bool? enable=null)
        {
            try
            {
                using var bridge = new AndroidJavaClass(InviteClass);
                using var activity = Activity();
                return enable.HasValue ? bridge.CallStatic<bool>(method, activity, enable.Value, Career.EveningChips)
                                       : bridge.CallStatic<bool>(method, activity);
            }
            catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); return default; }
        }
        void SetAndroidInvites(bool on)
        {
            bool enabled = AndroidInvites("setEnabled",on);
            inviteState = enabled ? 1 : on ? 3 : 0;
            if (view == View.Settings || view == View.Rewards) Redraw();
        }
        void ToggleInvites()
        {
            if (inviteState == 2) return;
            if (inviteState == 1) { SetAndroidInvites(false); return; }
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < 33 || Permission.HasUserAuthorizedPermission(NotifyPermission))
            { SetAndroidInvites(true); return; }
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => SetAndroidInvites(true);
            callbacks.PermissionDenied += _ => { inviteState = 3; Redraw(); };
            inviteState = 2;
            Permission.RequestUserPermission(NotifyPermission, callbacks);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int DealerInviteStatus();
        [DllImport("__Internal")] static extern void DealerClearInvites();
        [DllImport("__Internal")] static extern void DealerInvites(int mode,int chips,[MarshalAs(UnmanagedType.I1)] bool hebrew);
        static void ConfigureIOS(int mode) => DealerInvites(mode,Career.EveningChips,Application.systemLanguage==SystemLanguage.Hebrew);
        void ToggleInvites()
        {
            if (inviteState==2) return;
            ConfigureIOS(inviteState==1 ? 0 : 1);
            inviteState=DealerInviteStatus();
            Redraw();
        }
#endif
    }
}
