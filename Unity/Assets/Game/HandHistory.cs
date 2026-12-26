using System;
using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        const int PerPage=5;
        int historyPage, recordIndex, replayStep;
        static string Signed(int n) => (n>0?"+":"")+Money(n);
        static string GameName(HandRecord record) => record.duel ? "Duel" :
            record.hand.DealerIndex==1 ? "Solo" : record.hand.DealerIndex==2 ? "1 bot" : "2 bots";

        void History()
        {
            Heading("Hand history");
            var history=player.history;
            if (history.Count==0)
            {
                Art(page,4,244,H*.28f,232);
                Shine(page,"Your first replay starts here",28,H*.50f,664,68,36);
                Label(page,"Finish a hand in any room to save it here.\nDaily and practice hands stay separate.",28,H*.50f+78,664,110,25,Muted);
                ActionButton("Back to career",24,H-124,672,96,Back);
                return;
            }
            int pages=(history.Count+PerPage-1)/PerPage;
            float step=(H-363)/PerPage;
            Label(page,"Last "+HandRecord.Limit+" room hands   •   Tap a hand to replay",24,170,672,57,25,Muted);
            for(int i=0;i<PerPage;i++)
            {
                int index=historyPage*PerPage+i;
                if (index>=history.Count) break;
                var r=history[index];
                var hero=r.hand.seats[0];
                var tile=Box(page,24,239+i*step,672,step-14,Navy,22,"0D2035");
                var t=tile.transform;
                float y=(step-14)/2;
                string tint=hero.payout==0?"FF99A6":r.hand.winners==1?Mint:Gold;
                string outcome=hero.payout==0?"Loss":r.hand.winners==1?"Win":"Split";
                Box(t,0,18,6,2*y-36,tint,3);
                Label(t,"#"+r.number+"   "+Career.Cities[r.city]+"   /   "+GameName(r),22,y-69,432,44,23,Muted,MiddleLeft);
                Label(t,Showdown.Describe(hero.score),22,y-26,441,54,30,White,MiddleLeft,bold);
                string when=DateTimeOffset.FromUnixTimeSeconds(r.utcSeconds).ToLocalTime().ToString("MMM d, HH:mm",System.Globalization.CultureInfo.InvariantCulture);
                Label(t,when+"   •   "+r.xp+" XP",22,y+28,428,42,22,Muted,MiddleLeft);
                Label(t,outcome,460,y-49,150,46,25,tint,MiddleRight,bold);
                Label(t,Signed(r.Net),447,y-5,163,54,30,Gold,MiddleRight,bold);
                Label(t,"›",616,y-44,46,88,49,Muted);
                Tap(tile,()=>{recordIndex=index; replayStep=0; Open(View.Replay);});
            }
            if (historyPage>0) ActionButton("Newer",24,H-110,220,86,()=>{historyPage--;Redraw();},false);
            Label(page,(historyPage+1)+" / "+pages,255,H-110,210,86,26,Muted);
            if (historyPage+1<pages) ActionButton("Older",476,H-110,220,86,()=>{historyPage++;Redraw();},false);
        }

        void ReplayCards(int[] cards,float y,float w,int held=-1)
        {
            const float gap=10;
            float left=(W-5*w-gap*4)/2;
            for (int i=0;i<5;i++)
            {
                bool keep=held>=0 && (held & (1<<i))!=0;
                var card=Node(page,"Replay card",left+i*(w+gap),y,w,w*1.46f);
                if (keep) Box(card,-4,-4,w+8,w*1.46f+41,Mint,14);
                Face(card,cards[i],w);
                if (held>=0) Label(card,keep?"HELD":"DRAW",0,w*1.46f,w,37,20,keep?OnMint:Muted,MiddleCenter,bold);
            }
        }

        void Replay()
        {
            var r=player.history[recordIndex];
            var hand=r.hand;
            bool final=replayStep==2;
            IconButton("chevron-left",24,18,Back);
            Label(page,"Hand #"+r.number,118,12,356,84,38,White,MiddleLeft,bold);
            Label(page,Career.Cities[r.city]+"   /   "+GameName(r),418,12,278,84,23,Gold,MiddleRight);
            string[] steps={"Deal","Hold","Result"};
            for(int i=0;i<steps.Length;i++)
            {
                int step=i;
                var tab=Plated(page,24+228*i,116,216,78,i==replayStep);
                Label(tab.transform,steps[i],0,0,216,78,26,i==replayStep?OnMint:White,MiddleCenter,bold);
                Tap(tab,()=>{ replayStep=step; Redraw(); });
            }
            if (!final)
            {
                var opening=r.Opening;
                Divider(replayStep==0?"STARTING HAND":"YOUR CHOICE",282+extra*.18f,24);
                Shine(page,Showdown.Describe(Poker.Score(opening)),26,352+extra*.18f,668,74,39);
                ReplayCards(opening,477+extra*.23f,122,replayStep==1?hand.held:-1);
                Label(page,replayStep==0?"Your five cards before the draw.":"Held cards stayed. The others were replaced.",
                    24,755+extra*.3f,672,72,26,Muted);
                Label(page,"Entry "+Money(hand.stake)+"   /   Pot "+Money(hand.Pot),24,844+extra*.3f,672,76,30,Gold);
            }
            else
            {
                var show=new Showdown(hand);
                int count=hand.seats.Length;
                float row=(H-589)/count;
                float w=Mathf.Min(113,(row-55)/1.46f);
                for(int i=0;i<count;i++)
                {
                    var seat=hand.seats[i];
                    float y=211+row*i+(row-52-w*1.46f)/2;
                    Shine(page,Showdown.SeatName(hand,i)+"   /   "+Showdown.Describe(seat.score),20,y,680,45,25,seat.payout>0?Gold:White);
                    ReplayCards(seat.cards,y+47,w);
                }
                var receipt=Box(page,24,H-365,672,226,Navy,24,"102339").transform;
                Label(receipt,show.Title,16,6,640,52,32,Gold,MiddleCenter,bold);
                Label(receipt,show.Reason,15,59,642,44,24);
                Label(receipt,"Entry "+Money(hand.stake)+"   /   Payout "+Money(hand.seats[0].payout)+"   /   Bonuses "+Money(r.bonus),
                    12,114,648,42,23,Muted);
                Label(receipt,Signed(r.Net)+" chips   •   +"+r.xp+" XP",14,161,644,50,27,Mint,MiddleCenter,bold);
            }
            ActionButton("History",24,H-110,231,86,Back,false);
            ActionButton(final?"Replay again":replayStep==0?"See holds":"Show result",271,H-110,425,86,
                ()=>{ replayStep=(replayStep+1)%3; Sound("flip"); Redraw(); });
        }
    }
}
