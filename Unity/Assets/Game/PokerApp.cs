using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = System.Random;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp : MonoBehaviour
    {
        const string SaveKey = "dealer.career.v1";
        const string Ink = "071220", Navy = "152940", Line = "283F60", Gold = "FFD479",
            White = "F8FBFF", Muted = "AAC1DA", Mint = "74EBB3", Dark = "08152A", OnMint = "04211F";
        const int W = 720;
        float H, extra;
        Font normal, bold;
        Canvas canvas;
        RectTransform page;
        Rect screenArea;
        AudioSource fx;
        readonly Random random = new Random();
        readonly Dictionary<string, Texture> pictures = new Dictionary<string, Texture>();
        readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        Career player;
        Round round;
        enum View { Lobby, Table, Rewards, Stats, Guide, Settings, Practice, MayaProfile, Levels,
            Daily, History, Replay, Style, Analytics, Postcards }
        View view, previous;
        bool busy;
        string message = "";
        static int Date => (DateTime.UtcNow.Date - new DateTime(2000,1,1)).Days;
        static string Money(long chips) => chips.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        void Start()
        {
            Application.targetFrameRate = 60;
            var camera = new GameObject("Background", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = C(Ink);
            camera.cullingMask = 0;
            fx = GetComponent<AudioSource>();
            speech = gameObject.AddComponent<AudioSource>();
            speech.playOnAwake = false;
            normal = Resources.Load<Font>("Sora-SemiBold");
            bold = Resources.Load<Font>("Sora-ExtraBold");
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));
            try { player = JsonUtility.FromJson<Career>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (ArgumentException e) { Debug.LogWarning(e.Message); }
            player ??= new Career();
            player.Tick(Date);
            if (!BeginAnalytics()) EnterGame();
        }

        void EnterGame()
        {
            if (player.inHand) { round = player.pending; view = View.Table; }
            else if (!PlayerPrefs.HasKey(PracticeKey))
            {
                StartPractice();
                return;
            }
            Redraw();
            WelcomeBack();
        }

        void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(player));
            PlayerPrefs.Save();
        }

        void Update()
        {
            if (busy || afterAd != null) return;
            if (!startupChoice) CheckEvening();
            if (adLayoutChanged || screenArea != Screen.safeArea || player.day < Date)
            {
                player.Tick(Date);
                Redraw();
            }
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
            else MaybeShareStory();
        }

        void Back()
        {
            if (view == View.Analytics)
            {
                if (startupChoice) AnalyticsChoice(false);
                else Open(View.Settings);
            }
            else if (view == View.Table && playingBonus) CloseBonus();
            else if (view == View.Practice) EndPractice();
            else if (view == View.Postcards) Open(storyOrigin);
            else if (view == View.MayaProfile && chatLine != null) ChatWithMaya(null);
            else if (view == View.MayaProfile) Open(mayaOrigin);
            else if (view == View.Levels) Open(levelsOrigin);
            else if (view == View.Replay) Open(View.History);
            else if (view == View.History) Open(View.Stats);
            else if (view == View.Lobby) Application.Quit();
            else Open(view == View.Table ? View.Lobby : previous);
        }

        void Open(View target)
        {
            StopAnnouncement();
            entering=target==View.Table && view==View.Lobby && !player.reduced;
            if (target == View.Lobby) player.DismissChallenge();
            if (view == View.Lobby || view == View.Table) previous = view;
            view = target;
            if (view==View.Table || view==View.Lobby) storyReady=true;
            message = "";
            Redraw();
        }

        void Sound(string key)
        {
            if (player.muted) return;
            if (!sounds.TryGetValue(key, out var clip)) sounds[key] = clip = Resources.Load<AudioClip>(key);
            if (clip) fx.PlayOneShot(clip, speech.isPlaying ? .25f : .6f);
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DealerHaptic(int win);
#endif

        int lastHapticFrame = -1;
        void Haptic(bool win = false)
        {
            // With animations off the result can fire inside the button handler.
            if (player.vibrationOff || lastHapticFrame == Time.frameCount) return;
            lastHapticFrame = Time.frameCount;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass("com.micorlov.pokervsdealer.PokerHaptics");
                bridge.CallStatic("play",win);
            }
            catch (AndroidJavaException ex) { Debug.LogWarning(ex.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            DealerHaptic(win ? 1 : 0);
#endif
        }

        void Redraw()
        {
            // Keep the old stage alive long enough to transfer the rig on a table refresh.
            var retiring=page;
            if(retiring) retiring.gameObject.SetActive(false);
            priorActor=actor;
            actor=null;
            screenArea = Screen.safeArea;
            Rect area = GameArea();
            float scale = Mathf.Min(area.width / W, area.height / 1260f);
            canvas.scaleFactor = scale;
            H = Mathf.Min(1640, area.height / scale);
            extra = H - 1260;
            page = Node(canvas.transform, view.ToString(), (area.center.x - W*scale/2)/scale,
                (Screen.height - area.center.y)/scale - H/2, W, H);
            Box(page,0,0,W,H,"0D1E32",0,Ink);
            TrackScreen();
            switch (view)
            {
                case View.Analytics: AnalyticsPage(); break;
                case View.Lobby: Lobby(); break;
                case View.Table: Table(round); break;
                case View.Practice:
                    if (practice == null) PracticeLobby();
                    else Table(practice);
                    break;
                case View.Rewards: Rewards(); break;
                case View.Stats: Stats(); break;
                case View.Guide: Guide(); break;
                case View.Settings: Settings(); break;
                case View.MayaProfile: MayaProfile(); break;
                case View.Postcards: Postcards(); break;
                case View.Levels: Levels(); break;
                case View.Daily: DailyTable(); break;
                case View.History: History(); break;
                case View.Replay: Replay(); break;
                case View.Style: Style(); break;
            }
            if (captionUntil > Time.unscaledTime && (view==View.Lobby || view==View.Table)) Caption();
            priorActor=null;
            if(retiring) Destroy(retiring.gameObject);
        }

        static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex, out Color col);
            return col;
        }

        RectTransform Node(Transform parent, string title, float x, float y, float w, float h)
        {
            var node = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
            node.anchorMin = node.anchorMax = Vector2.up;
            node.sizeDelta = new Vector2(w,h);
            node.anchoredPosition = new Vector2(x+w/2,-y-h/2);
            return node;
        }

        Panel Box(Transform parent, float x, float y, float w, float h, string fill, float radius = 0,
            string end = null, string image = null, Rect? uv = null)
        {
            var p = Node(parent, image ?? "Panel", x, y, w, h).gameObject.AddComponent<Panel>();
            p.raycastTarget = false;
            p.top = C(fill);
            p.bottom = C(end ?? fill);
            p.radius = radius;
            if (image != null)
            {
                if (!pictures.TryGetValue(image, out var tex)) pictures[image] = tex = Resources.Load<Texture2D>(image);
                p.picture = tex;
                if (uv.HasValue) p.crop = uv.Value;
            }
            return p;
        }

        Panel Icon(Transform parent, string key, float x, float y, float size, string color = White)
            => Box(parent,x,y,size,size,color,0,null,"Icons/"+key);

        Text Label(Transform parent, string title, float x, float y, float w, float h, int size,
            string color = White, TextAnchor align = MiddleCenter, Font font = null)
        {
            var t = Node(parent,title,x,y,w,h).gameObject.AddComponent<Text>();
            t.raycastTarget = false;
            t.font = font ? font : normal;
            t.fontSize = size;
            t.alignment = align;
            t.color = C(color);
            t.text = title;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (t.preferredWidth > w) t.fontSize = Mathf.Max(13,Mathf.FloorToInt(size*w/t.preferredWidth));
            return t;
        }

        void Tap(Graphic p, Action action)
        {
            // The canvas is 720 units wide. Expand small controls without growing the artwork.
            var size = p.rectTransform.rect.size;
            float dx = Mathf.Min(0,(size.x-96)*.5f), dy = Mathf.Min(0,(size.y-96)*.5f);
            p.raycastPadding = new Vector4(dx,dy,dx,dy);
            p.raycastTarget = true;
            var b = p.gameObject.AddComponent<Button>();
            b.targetGraphic = p;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => {
                if (busy || afterAd != null) return;
                Sound("tap");
                action();
                Haptic();
            });
        }

        void IconButton(string key,float x,float y,Action action)
        {
            var p = Box(page,x,y,74,74,Navy,37);
            Icon(p.transform,key,18,18,38);
            Tap(p,action);
        }

        Text ActionButton(string title, float x, float y, float w, float h, Action action, bool primary = true)
        {
            var p = Plated(page,x,y,w,h,primary);
            Tap(p,action);
            return Label(p.transform,primary?title.ToUpperInvariant():title,12,0,w-24,h,31,
                primary?OnMint:White,MiddleCenter,bold);
        }

        void Meter(Transform parent,float x,float y,float w,float h,float pct)
        {
            Box(parent,x,y,w,h,"294161",h/2);
            if (pct > 0) Box(parent,x,y,Mathf.Max(h,w*Mathf.Clamp01(pct)),h,Mint,h/2,"19C7BD");
        }

        void Wallet(float x,float y)
        {
            var p = Box(page,x,y,238,64,"05111EB0",32);
            Art(p.transform,8,-4,-6,76);
            Label(p.transform,Money(player.chips),65,0,163,64,30,Gold,MiddleCenter,bold);
        }
    }
}
