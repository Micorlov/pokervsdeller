using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        Panel City(Transform parent, int city, float x,float y,float w,float h,float radius)
        {
            float height = Mathf.Min(.244f, h/w);
            return Box(parent,x,y,w,h,"FFFFFF",radius,null,"Rooms",
                new Rect(0,.875f - .25f*city - height/2,1,height));
        }

        void Lobby()
        {
            var level = Box(page,18,12,319,76,"00000000");
            Art(level.transform,2,-10,-15,104);
            Label(level.transform,"LV "+player.Level,95,0,81,46,24,White,MiddleLeft,bold);
            Label(level.transform,LevelCounter+"  ›",178,0,141,46,20,Mint,MiddleRight);
            Meter(level.transform,95,52,224,11,player.Progress);
            Tap(level,ShowLevels);
            Wallet(361,16);
            IconButton("settings-2",622,11,()=>Open(View.Settings));

            float hero = 316 + extra*.16f, y = 96 + hero;
            var banner=HostStage(hero,false);
            Tap(banner,MeetMaya);
            Box(page,0,95,W,3,Gold,0,"926835");
            Box(page,0,y-80,W,80,"06102300",0,Ink);
            float mid = 96 + hero/2;
            Box(page,48,mid-151,294,232,"FFFFFF",0,null,"Logo");
            var meet=Box(page,48,mid+95,294,56,"071623EF",28);
            Label(meet.transform,"Meet Maya   ›",0,0,294,56,25,Gold,MiddleCenter,bold);
            Tap(meet,MeetMaya);
            y += 5 + extra*.06f;
            if (player.inHand)
            {
                ActionButton("Resume  •  "+Career.Cities[player.room],24,y+22,672,96,()=>Open(View.Table));
            }
            else if (player.chips < Career.Stakes[0])
            {
                ActionButton("Free refill   +500",24,y+22,672,96,Refill);
            }
            else
            {
                Divider(player.InDuel ? "FIRST TO 3 WINS" : "PLAYERS VS DEALER",y-4,22);
                string[] modes = {"Duel", "Solo", "+ 1 bot", "+ 2 bots"};
                for (int i = 0; i < modes.Length; i++)
                {
                    int modeId = i;
                    bool on = player.InDuel ? i==0 : player.players==i;
                    var mode = Plated(page,24+171*i,y+48,159,78,false,!on);
                    if (on) Box(mode.transform,2,2,155,74,"1A574E",16,"103D3B");
                    if (i==0) Icon(mode.transform,"trophy",19,23,32,Gold);
                    Label(mode.transform,modes[i],i==0?53:6,0,i==0?92:147,78,25,on?Mint:i==0?Gold:"C1D6F6",MiddleCenter,bold);
                    Tap(mode,()=> {
                        player.duelMode=modeId==0;
                        player.players=Mathf.Max(1,modeId);
                        Save();
                        Redraw();
                    });
                }
            }
            y += 150 + extra*.05f;
            Divider(player.inHand ? "CURRENT ROOM" : "CHOOSE A ROOM",y,26);
            y += 61;
            float row = (H - 120 - y)/4;
            for (int i = 0; i < 4; i++)
            {
                int city = i, cost = Career.Stakes[i];
                float h = row-14;
                bool locked = player.Level < Career.Required[i];
                Box(page,21,y-3,678,h+6,locked?"445C77":Trim[i],24,locked?"233953":"775637");
                var card = City(page,i,24,y,672,h,22);
                var t = card.transform;
                Box(t,0,0,672,h,"06102A10",22,"040D24DD").horizontal = true;
                Shine(t,Career.Cities[i].ToUpperInvariant(),22,h/2-49,354,55,36,White,MiddleLeft);
                Art(t,8,9,h/2-6,62);
                Shine(t,"ENTRY  "+Money(cost),70,h/2+4,206,42,23,Gold,MiddleLeft);
                bool canPlay = player.inHand ? player.room==i : player.CanPlay(i);
                var price = Plated(t,450,h/2-43,204,82,canPlay,!canPlay);
                string action = player.inHand ? (canPlay ? "RESUME" : "PAUSED") : locked ? "LV "+Career.Required[i] : canPlay?"PLAY":"LOW CHIPS";
                if (player.InDuel && !locked && (canPlay || !player.inHand))
                {
                    var match = player.Match(i);
                    if (match.Finished && canPlay) action="REMATCH";
                    else if (match.you+match.dealer>0 && canPlay) action="RESUME";
                    if (match.you+match.dealer>0)
                    {
                        var chip = Box(t,300,h/2-26,122,52,"071324EB",26).transform;
                        Label(chip,match.Score,5,0,112,52,26,match.Finished?Gold:White,MiddleCenter,bold);
                    }
                }
                if (locked && !player.inHand) Icon(price.transform,"lock-keyhole",22,12,26,Gold);
                Label(price.transform,action,7,1,190,46,27,canPlay?OnMint:locked?Gold:White,MiddleCenter,bold);
                string detail = locked && !player.inHand ? player.XPTo(Career.Required[i])+" XP left" : "Pot  "+Money(cost*(player.players+1));
                Label(price.transform,detail,8,41,188,34,21,canPlay?OnMint:White);
                if (player.inHand && i != player.room) Box(t,0,0,672,h,"05071699",22);
                Tap(card,()=> {
                    if (player.inHand) { if (city == player.room) Open(View.Table); }
                    else if (locked) ShowLevels();
                    else if (!player.CanPlay(city))
                    {
                        Open(View.Rewards);
                        message = "You need "+Money(cost)+" chips for "+Career.Cities[city];
                        Redraw();
                    }
                    else Deal(city);
                });
                y += row;
            }

            Box(page,0,H-112,W,112,"122541",0,Dark);
            bool ready = player.GiftReady || player.CanClaim(0) || player.CanClaim(1) || player.CanClaim(2);
            Nav(0,5,"Rewards",View.Rewards,ready);
            Nav(1,7,"Daily",View.Daily,!player.daily.Complete);
            Nav(2,4,"Career",View.Stats,false);
            Nav(3,-1,"Style",View.Style,false);
            Nav(4,6,"How to play",View.Guide,false);
        }

        void Nav(int i,int icon,string label,View target,bool dot)
        {
            const int width=W/5;
            var p = Box(page,width*i,H-112,width,112,"00000000");
            if (icon>=0) Art(p.transform,icon,29,-13,86);
            else CardBack(Node(p.transform,"Deck",52,6,40,58),40);
            Label(p.transform,label,3,64,width-6,43,22);
            if (dot) Box(p.transform,104,7,18,18,"FF506B",8);
            Tap(p,()=>Open(target));
        }

        void Refill()
        {
            if (player.Refill()) { Save(); Track("reward_claim",("reward_source","refill"),("chips",500)); Sound("chip"); }
            Open(View.Lobby);
        }

        void Heading(string title)
        {
            IconButton("chevron-left",24,18,Back);
            Label(page,title,121,14,555,82,43,White,MiddleLeft,bold);
            if (message.Length > 0) Label(page,message,24,100,672,55,25,Mint);
            else
            {
                Label(page,"Level "+player.Level+"    /    "+player.xp+" XP",30,99,372,60,26,Gold,MiddleLeft);
                Wallet(458,96);
            }
        }

        void Claim(int i)
        {
            player.Tick(Date);
            int profit = player.Claim(i);
            if (profit > 0)
            {
                Track("reward_claim",("reward_source",i<0?"login":"mission"),("chips",profit));
                message = "+"+Money(profit)+" chips    /    Balance "+Money(player.chips);
                Save();
                Sound("chip");
                if (player.talk!=TableTalk.CardsOnly) Speak("gift",true);
            }
            Redraw();
        }

        void Rewards()
        {
            Heading("Daily rewards");
            float y = 168+extra*.13f;
            Label(page,"7-day bonus",26,y,646,62,33,White,MiddleLeft,bold);
            y += 64;
            for (int i=0;i<7;i++)
            {
                bool active = i == player.GiftIndex, done = i < player.GiftIndex || active && !player.GiftReady;
                var t = Box(page,24+i*97,y,90,153,active? "125364":Navy,16,active?"123244":Dark).transform;
                Label(t,"DAY "+(i+1),0,7,90,38,18,active?Mint:Muted);
                if (done) Icon(t,"check",21,48,48,Mint); else Art(t,8,11,36,68);
                Label(t,Money(Career.Gifts[i]),3,101,84,43,22,Gold,MiddleCenter,bold);
            }
            y += 164;
            if (player.GiftReady) ActionButton("Collect "+Money(Career.Gifts[player.GiftIndex])+" chips",24,y,672,86,()=>Claim(-1));
            else Label(page,"Collected! Come back tomorrow.",24,y,672,86,26,Mint);
            y += 100 + extra*.22f;
            Label(page,"Today's missions",26,y,650,60,33,White,MiddleLeft,bold);
            y += 62;
            for (int i=0;i<3;i++)
            {
                int task = i, n = Mathf.Min(player.today[i],Career.Targets[i]);
                bool claimed = (player.claims & (1<<i)) != 0;
                var t = Box(page,24,y,672,124,Navy,20).transform;
                Label(t,Career.Missions[i],22,12,410,56,26,White,MiddleLeft);
                Meter(t,24,87,275,12,(float)n/Career.Targets[i]);
                Label(t,n+" / "+Career.Targets[i],316,68,86,47,22,Muted);
                if (player.CanClaim(i)) ActionButton("+"+Career.Prizes[i],470,y+24,203,82,()=>Claim(task));
                else Label(t,claimed?"Claimed":"+"+Career.Prizes[i]+" chips",430,22,224,92,24,claimed?Mint:Gold);
                y += 137+extra*.12f;
            }
            Label(page,player.claims==7?"Set complete! Bonus paid.":"Finish all three for 200 extra chips",20,y,680,68,25,Gold);
            InviteButton(y+74);
            Label(page,"Missions and 7-day bonus reset at 00:00 UTC",24,H-82,672,52,21,Muted);
        }

        void Stats()
        {
            Heading("Career");
            ActionButton("Hand history  ›",399,18,297,74,()=>{historyPage=0; Open(View.History);},false);
            float y = 190+extra*.1f;
            Meter(page,26,y,668,15,player.Progress);
            Label(page,player.XPTo(player.Level+1)+" XP to level "+(player.Level+1)+"  ›",26,y+22,330,44,23,Mint,MiddleLeft);
            Tap(Box(page,26,y-12,668,85,"00000000"),ShowLevels);
            int titles=0, duels=0;
            for (int i=0;i<Career.Cities.Length;i++)
            {
                titles+=player.Match(i).titles;
                duels+=player.Match(i).played;
            }
            Label(page,"Duels won   "+titles+" / "+duels,358,y+22,334,44,23,Gold,MiddleRight,bold);
            y+=85;
            string[] names = {"Hands","Wins","Split pots","Win rate","Best streak","Biggest pot"};
            string[] values = {Money(player.hands),Money(player.wins),Money(player.ties),
                (player.hands>0?100f*player.wins/player.hands:0).ToString("0.0")+"%", Money(player.record),Money(player.largest)};
            for (int i=0;i<6;i++)
            {
                var t=Box(page,24+228*(i%3),y+123*(i/3),216,112,Navy,20).transform;
                Label(t,names[i],0,11,216,38,21,Muted);
                Label(t,values[i],6,45,204,58,32,White,MiddleCenter,bold);
            }
            y+=269+extra*.2f;
            Label(page,"Room trophies",26,y,650,55,32,White,MiddleLeft,bold);
            Label(page,"Win 5 pots in a room to earn 5 entries in chips.",26,y+55,666,44,22,Muted,MiddleLeft);
            y+=110;
            for(int i=0;i<4;i++)
            {
                bool done = (player.mastered & (1<<i)) != 0;
                Icon(page,"trophy",28,y+8,35,done?Gold:Muted);
                Label(page,Career.Cities[i],78,y,241,53,23,White,MiddleLeft);
                Meter(page,324,y+20,188,12,player.cityWins[i]/5f);
                Label(page,player.Level<Career.Required[i]?"Level "+Career.Required[i]:done?"Complete":player.cityWins[i]+" / 5",518,y,174,53,22,done?Gold:Mint,MiddleRight);
                y+=62+extra*.06f;
            }
            y+=26;
            Label(page,"Hand collection",26,y,650,53,32,White,MiddleLeft,bold);
            y+=64;
            for(int i=0;i<10;i++)
            {
                float x = 28+342*(i/5), pos=y+(i%5)*(48+extra*.06f);
                Label(page,Poker.Names[i],x,pos,234,46,22,player.seen[i]>0?White:Muted,MiddleLeft);
                Label(page,Money(player.seen[i]),x+240,pos,78,46,22,Gold,MiddleRight);
            }
        }

        void Guide()
        {
            Heading("How to play");
            float y = 182;
            ActionButton("Practice with the dealer",24,y,672,78,StartPractice);
            y += 90;
            string[] steps = {
                "Everyone pays the entry, including the dealer.",
                "Tap cards to hold them. Draw replaces the rest once.",
                "The best five-card hand wins the entire pot.",
                "Equal hands split it. Odd chips go by random seat.",
                "Bots and dealer draw from the same deck as you.",
                "Duel per room • First to 3 wins. Ties score nothing.",
                "Win a pot outright for a chance at a free bonus.",
                "12 games • Double your profit or keep your win."
            };
            foreach (var step in steps)
            {
                Label(page,step,26,y,668,43,23,White,MiddleLeft);
                y += 34 + extra*.05f;
            }
            Label(page,"Strongest to weakest",26,y+8,666,65,32,Gold,MiddleLeft,bold);
            y+=68;
            string[] examples={"A K Q J 10   same suit","9 8 7 6 5   same suit","8 8 8 8 3","J J J 7 7",
                "K J 7 4 3   same suit","5 4 3 2 A","Q Q Q 9 4","9 9 5 5 2","K K 8 4 3","A Q 8 6 3"};
            for(int i=0;i<10;i++)
            {
                if (i%2==0) Box(page,24,y,672,50,Navy,10);
                Label(page,Poker.Names[9-i],40,y,282,50,23,White,MiddleLeft);
                Label(page,examples[i],324,y,350,50,22,Mint,MiddleRight);
                y+=50+extra*.05f;
            }
            Label(page,"Hint selects cards to hold. Tap to change them.\nEarn "+Career.HandXP+" XP per hand, "+Career.WinXP+" more for a win and "+Career.StrongXP+" more\nfor two pair or better. Every third consecutive win\nearns an extra entry. Chips have no cash value.",26,y+6,668,145,22,Muted,MiddleLeft);
        }

        void Settings()
        {
            Heading("Settings");
            int soundWidth=672;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            soundWidth=322;
            ActionButton("Vibration    "+(player.vibrationOff?"Off":"On"),374,228,322,98,
                ()=>{player.vibrationOff=!player.vibrationOff;Save();Redraw();},false);
#endif
            ActionButton("Sound effects    "+(player.muted?"Off":"On"),24,228,soundWidth,98,
                ()=>{player.muted=!player.muted;Save();Redraw();},false);
            ActionButton("Animations    "+(player.reduced?"Off":"On"),24,357,672,98,
                ()=>{player.reduced=!player.reduced;Save();Redraw();},false);
            ActionButton("Dealer voice    "+(player.quiet?"Off":"On"),24,486,672,98,()=>{
                player.quiet=!player.quiet;
                speech.Stop();
                Save();
                Redraw();
                if (!player.quiet) Speak(StyleLine(player.talk),true);
            },false);
            ActionButton("Four-color deck    "+(player.fourColors?"On":"Off"),24,615,672,98,
                ()=>{player.fourColors=!player.fourColors;Save();Redraw();},false);
            string[] names={"Spades","Hearts","Clubs","Diamonds"};
            for (int i=0;i<4;i++)
            {
                Label(page,names[i],40+160*i,731,160,50,22,Muted);
                Icon(page,Suits[i],96+160*i,785,48,SuitColor(i,true));
            }
            ActionButton("Maya   /   "+StyleName(player.talk),24,852,672,90,MeetMaya,false);
            InviteButton(959);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            ActionButton("Analytics   "+(collecting?"On":"Off"),24,1093,privacyRequired?322:672,76,
                ()=>Open(View.Analytics),false);
            if (privacyRequired) ActionButton("Ad privacy",374,1093,322,76,ShowPrivacy,false);
#else
            if (privacyRequired) ActionButton("Ad privacy options",24,1093,672,76,ShowPrivacy,false);
            else Label(page,"Saved on device. Virtual chips only. No cash value.",26,1098,668,54,22,Muted);
#endif
            Label(page,Application.productName+"     /     "+Application.version,24,H-98,672,74,21,Muted);
        }
    }
}
