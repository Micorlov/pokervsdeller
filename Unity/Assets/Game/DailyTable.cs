using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        Text dailyAction;
        int dailyDay;

        bool Today()
        {
            if (dailyDay == player.day && player.day >= Date) return true;
            player.Tick(Date);
            Save();
            Open(View.Daily);
            return false;
        }

        void DailyHold(int i)
        {
            if (!Today()) return;
            var run=player.daily;
            if (run.showingResult || run.Complete) return;
            run.held ^= 1<<i;
            Lift(i,(run.held & (1<<i))!=0);
            actor.WatchCards((i-2)*.5f);
            dailyAction.text=DailyButton(run.held);
            Sound("chip");
            Save();
        }

        static string DailyButton(int mask)
        {
            int n=0;
            for(int i=0;i<5;i++) if ((mask & (1<<i))==0) n++;
            return n==0 ? "KEEP ALL 5" : "DRAW "+n+(n==1?" CARD":" CARDS");
        }

        void DailyDraw()
        {
            if (!Today()) return;
            var hand=player.daily.Submit(player.day);
            if (hand==null) return;
            Save();
            Track("daily_hand",("step",player.daily.played),("wins",player.daily.Wins));
            if (player.daily.Complete) Track("daily_complete",("wins",player.daily.Wins));
            StartCoroutine(DailyReveal(hand));
        }

        IEnumerator DailyReveal(Round hand)
        {
            busy=true;
            Sound("flip");
            actor.WatchCards(0);
            if (!player.reduced) yield return FlipRows(hand);
            busy=false;
            Redraw();
            actor.Respond(hand,false);
            if (hand.winners==1 && hand.seats[0].payout>0) Haptic(win:true);
            if (hand.seats[0].payout>0) Sound("win");
            AnnounceResult();
        }

        void NextDaily()
        {
            if (!Today()) return;
            player.daily.Advance();
            Save();
            Open(View.Daily);
            if (!player.daily.Complete && !player.reduced) StartCoroutine(DealAnimation());
        }

        void DailyTable()
        {
            dailyDay=player.day;
            var run=player.daily;
            var hand=run.Current(dailyDay);
            bool live=!run.showingResult;
            IconButton("chevron-left",20,10,Back);
            Label(page,"Maya’s Daily Challenge",108,6,476,53,34,White,MiddleLeft,bold);
            Label(page,DailyRun.DayLabel(dailyDay)+" UTC   •   Free play",110,53,460,34,21,Muted,MiddleLeft);
            Shine(page,run.Wins+" / 5",575,10,125,76,32,Gold);
            HostStage(H-96,true);
            float top=96+(H-96)*.26f+16;
            Box(page,0,top,W,H-top,"03112824",0,Ink);
            float y=top+6;
            if (hand==null)
            {
                DailySummary(y);
                return;
            }
            for (int i=0;i<DailyRun.Count;i++)
            {
                bool done=i<run.played;
                string color=done?(run.Won(i)?Mint:run.Tied(i)?Gold:"FF99A6"):i==run.played?Gold:"29425C";
                var badge=Box(page,24+i*136,y,128,54,color,16).transform;
                if (!done) Box(badge,2,2,124,50,Dark,14);
                Label(badge,done?(run.Won(i)?"WIN":run.Tied(i)?"TIE":"LOSS"):(i+1).ToString(),
                    0,0,128,54,22,done?Dark:i==run.played?Gold:Muted,MiddleCenter,bold);
            }
            result=live?null:new Showdown(hand);
            Shine(page,live?"MAYA":"MAYA   /   "+Showdown.Describe(hand.seats[1].score),
                25,y+64,670,46,26,Gold);
            Cards(page,hand,1,360,y+118,88,10);
            float zone=H-453;
            float mid=(y+253+zone)/2;
            var plaque=Box(page,32,mid-62,656,124,"071A2DEB",24,"0B2039EE").transform;
            Label(plaque,live?"Hand "+(run.Index+1)+" of 5":result.Title,10,6,636,57,34,Gold,MiddleCenter,bold);
            Label(plaque,live?"Same deals for everyone. One point per win.":result.Reason,12,61,632,52,24);
            heroRank=Shine(page,Showdown.Describe(hand.seats[0].score),30,zone,660,48,28);
            Cards(page,hand,0,360,zone+77,124,12);
            Shine(page,live?"Tap to hold cards. Draw replaces the rest.":"No chips or XP at stake.",20,H-163,680,44,23);
            if (live) dailyAction=ActionButton(DailyButton(run.held),24,H-111,672,90,DailyDraw);
            else ActionButton(run.Complete?"View score":"Next hand",24,H-111,672,90,NextDaily);
        }

        int inviteDay=-1;

        void DailySummary(float y)
        {
            var run=player.daily;
            bool talk=player.talk!=TableTalk.CardsOnly;
            if (inviteDay!=dailyDay)
            {
                inviteDay=dailyDay;
                Track("daily_invite_view",("wins",run.Wins));
                if (talk) Speak(run.InviteLine,true);
            }

            // Keep the invitation legible with sound off and on the shortest supported display.
            float middle=(y+H-253)*.5f;
            var quote=Box(page,24,middle-277,672,96,"0C1D37F5",24);
            if (talk)
            {
                var caption=Label(quote.transform,Lines[run.InviteLine],20,0,632,96,26);
                caption.fontSize=26;
                caption.horizontalOverflow=HorizontalWrapMode.Wrap;
            }
            else Shine(quote.transform,"Challenge complete",0,0,672,96,33,Gold);

            var preview=Node(page,"Invitation",(W-CardWidth)/2,middle+59-CardHeight/2,CardWidth,CardHeight);
            preview.localScale=Vector3.one*(672f/CardWidth);
            DrawInvitation(preview);

            Label(page,message=="" ? "Same hands until 00:00 UTC" : message,
                24,H-247,672,46,23,message=="" ? White : Mint);
            Box(page,24,H-191,672,82,"9A5C16",18);
            var invite=Box(page,24,H-196,672,82,"FFE8A0",18,"F9B83E");
            Tap(invite,()=>ShareDaily(false));
            Label(invite.transform,"Challenge a Friend",12,0,648,82,34,Dark,MiddleCenter,bold);
            ActionButton("Copy link",24,H-99,214,76,()=>CopyDaily("button"),false);
            ActionButton("Share card",251,H-99,232,76,()=>ShareDaily(true),false);
            ActionButton("Rooms",496,H-99,200,76,Back,false);
        }

        void CopyDaily(string method)
        {
            if (!Today() || !player.daily.Complete) return;
            GUIUtility.systemCopyBuffer=method=="button" ? DailyRun.DownloadUrl : player.daily.ShareText(player.day);
            Track("daily_invite_copy",("wins",player.daily.Wins),("method",method));
            message=method=="button" ? "Download link copied" : "Score and link copied";
            Redraw();
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int DealerShareScore(string text,byte[] image,int length);
#endif
        void ShareDaily(bool withCard)
        {
            if (!Today() || !player.daily.Complete) return;
            StopAnnouncement();
            string format=withCard ? "card" : "link";
            Track("daily_invite_tap",("wins",player.daily.Wins),("content_type",format));
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try
            {
                string text=player.daily.ShareText(player.day);
                byte[] image=withCard ? RenderInvitation() : System.Array.Empty<byte>();
#if UNITY_ANDROID
                using var bridge=new AndroidJavaClass("com.micorlov.pokervsdealer.DailyShare");
                // Unity's Android bridge maps Java byte[] to signed bytes.
                var bytes=new sbyte[image.Length];
                System.Buffer.BlockCopy(image,0,bytes,0,image.Length);
                bool opened=bridge.CallStatic<bool>("open",text,bytes);
#else
                bool opened=DealerShareScore(text,image,image.Length)!=0;
#endif
                if (opened)
                {
                    Track("daily_invite_open",("wins",player.daily.Wins),("content_type",format));
                    return;
                }
            }
            catch (System.Exception ex) { Debug.LogWarning("Invitation: "+ex.Message); }
            CopyDaily("fallback");
#else
            CopyDaily("desktop");
#endif
        }
    }
}
