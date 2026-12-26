using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        static readonly string[] Suits = {"spade","heart","club","diamond"};
        string SuitColor(int suit, bool onDark=false)
        {
            if (player.fourColors && suit==2) return onDark ? Mint : "00633D";
            if (player.fourColors && suit==3) return onDark ? "78C3FF" : "1049A4";
            if (suit%2==1) return onDark ? "FF8793" : "BE1536";
            return onDark ? White : "09192D";
        }

        void CardBack(Transform card, float w)
        {
            bool small = w<70;
            float h=w*1.46f, r=w*.09f, edge=small ? 1.4f : 2.2f;
            if (player.backStyle>0)
            {
                StyledBack(card,w,player.backStyle);
                return;
            }
            string brass=small ? "8BA5B4" : "D3B576";
            Box(card,0,0,w,h,brass,r,small?"48697A":"987544");
            Box(card,edge,edge,w-edge*2,h-edge*2,small?"1D3549":"233D5A",r-edge,"09192D");
            if (!small)
            {
                Box(card,7,7,w-14,h-14,"BFA67488",4);
                Box(card,8,8,w-16,h-16,"253F59",3,"0D1C34");
                for (int i=0;i<2;i++)
                    Icon(card,"diamond",w*.454f,i==0?14:h-22,w*.092f,"DEC589A8");
            }
            Icon(card,"spade",w*.27f,(h-w*.46f)/2,w*.46f,brass);
        }
        readonly RectTransform[] heroCards = new RectTransform[5];
        readonly GameObject[] tags = new GameObject[5];
        readonly Transform[] rows = new Transform[4];
        bool hintApplied, followedStrategy;
        Text drawLabel, hintText, heroRank;
        RectTransform potDisplay;
        Showdown result;

        void Deal(int city)
        {
            var dealt = player.Deal(city,random);
            if (dealt == null) return;
            round = dealt;
            Track("hand_start",("room",Career.Cities[city]),("mode",Mode),
                ("entry",round.stake),("players",player.players));
            hintApplied=false;
            Save();
            Open(View.Table);
            if (player.reduced) Sound("deal");
            string intro = player.InDuel ? player.Match(city).Intro : null;
            taps=0;
            if (player.talk != TableTalk.CardsOnly)
            {
                if (intro != null && intro != lastLine) Speak(intro,true);
                else if (player.hands%4==0) Speak(player.players==1?"deal":"deal2");
            }
            if (!player.reduced) StartCoroutine(DealAnimation());
        }

        int HeldCount()
        {
            int n=0;
            for(int i=0;i<5;i++) if ((round.held & (1<<i))!=0) n++;
            return n;
        }

        string Selection()
        {
            int count=HeldCount();
            if (count==0 && !hintApplied) return "Tap cards to hold them. Replace the rest.";
            return (hintApplied?"Hint   /   ":"")+count+" held    /    "+(5-count)+" to replace";
        }

        string DrawTitle()
        {
            int n = 5-HeldCount();
            return n == 0 ? "Keep all 5" : n == 1 ? "Draw 1 card" : "Draw "+n+" cards";
        }

        void Hold(int index)
        {
            if (!player.inHand) return;
            hintApplied=false;
            round.held ^= 1 << index;
            actor.WatchCards((index-2)*.5f);
            bool held = (round.held & (1<<index)) != 0;
            Lift(index,held);
            hintText.text=Selection();
            drawLabel.text = DrawTitle().ToUpperInvariant();
            Sound("chip");
            if (round.held==31 && player.talk!=TableTalk.CardsOnly) Speak("mayaFive");
            Save();
        }

        void Draw()
        {
            player.Tick(Date);
            message="";
            hintApplied=false;
            followedStrategy = round.held != 0 && round.held == Poker.Strategy(round.seats[0].cards);
            round = player.Finish(random);
            Save();
            TrackResult();
            StartCoroutine(Reveal(round));
        }

        IEnumerator Reveal(Round hand)
        {
            busy = true;
            actor.WatchCards(0);
            Sound("flip");
            if (!player.reduced)
            {
                yield return FlipRows(hand);
            }
            busy = false;
            Redraw();
            actor.Respond(hand,view==View.Table && player.InDuel && player.Match(player.room).Finished);
            if (hand.winners==1 && hand.seats[0].payout>0) Haptic(win:true);
            if (view == View.Practice)
            {
                Sound("win");
                Narrate();
                yield break;
            }
            announcedBonus=false;
            ReactToHand();
            if (player.Challenge != null && !player.quiet)
                StartCoroutine(InviteAfterResult(player.Challenge));
            if (round.seats[0].payout>0)
            {
                Sound("win");
                if (!player.reduced) StartCoroutine(Collect(page,hand));
            }
        }

        void Suggest()
        {
            Track("hint_used",("room",Career.Cities[player.room]),("mode",Mode));
            int previousMask=round.held;
            round.held = Poker.Strategy(round.seats[0].cards);
            hintApplied = true;
            for(int i=0;i<5;i++)
                if (((previousMask ^ round.held) & (1<<i))!=0) Lift(i,(round.held & (1<<i))!=0);
            hintText.text=Selection();
            drawLabel.text=DrawTitle().ToUpperInvariant();
            actor.WatchCards(0);
            Save();
            StopAnnouncement();
            Speak(Maya.Hint(round.seats[0].score),true);
        }

        void Face(Transform card,int id,float w)
        {
            float h = w*1.46f;
            bool night=player.faceStyle==2, simple=player.faceStyle==1;
            var t = Box(card,0,0,w,h,night?"456083":"FFFFFF",w*.095f,night?"1A2D4A":"F6F1E6").transform;
            int suit = id/13;
            string tint = SuitColor(suit,night);
            bool large = w>80 && !simple;
            if (large)
            {
                float inset = w*.035f, edge = inset+w*.012f;
                Box(t,inset,inset,w-2*inset,h-2*inset,"E6D5AE",w*.065f,"C7A365");
                Box(t,edge,edge,w-2*edge,h-2*edge,night?"1D3353":"FFFFFF",w*.055f,night?"0C182D":"FFF9EE");
            }
            if (Poker.Rank(id)==12 && !simple)
            {
                // Keep both indices above the 4:5 portrait, even on the smallest seat.
                Label(t,"Q",w*.065f,0,w*.47f,w*.54f,Mathf.RoundToInt(w*.41f),tint,MiddleCenter,bold);
                Icon(t,Suits[suit],w*.56f,w*.11f,w*.32f,tint);
                Box(t,w*.145f,w*.50f,w*.71f,w*.8875f,"FFFFFF",image:"DealerQueen");
                return;
            }
            Label(t,Poker.Faces[id%13],w*.04f,0,w*.92f,w*.76f,Mathf.RoundToInt(w*.56f),tint,MiddleCenter,bold);
            Icon(t,Suits[suit],w*.22f,w*.75f,w*.56f,tint);
            if (large)
            {
                if (Poker.Rank(id)!=10) Icon(t,Suits[suit],w*.08f,w*.085f,w*.145f,tint);
                Icon(t,Suits[suit],w*.775f,w*1.23f,w*.145f,tint).transform.localRotation = Quaternion.Euler(0,0,180);
            }
        }

        void Cards(Transform parent,Round hand, int seat, float cx,float y,float w,float gap)
        {
            bool hero = seat == 0, live = hand.winners == 0, hidden = live && !hero;
            float width = w*5+gap*4, h = w*1.46f;
            var row = Node(parent,"Cards",cx-width/2,y,width,h);
            rows[seat] = row;
            int highlights = result!=null && result.Contender(hand.seats[seat])
                ? result.Highlights(hand.seats[seat]) : 0;
            bool won = hand.seats[seat].payout > 0;
            for(int i=0;i<5;i++)
            {
                int index=i;
                bool held = hero && live && (hand.held & (1<<i))!=0;
                var card = Node(row,"Card "+i,(w+gap)*i,held?-18:0,w,h);
                Box(card,-2,5,w+4,h+4,"000A1445",w*.12f);
                Box(card,0,3,w,h,"01091595",w*.1f);
                bool lit = (highlights & (1 << i)) != 0;
                if (lit)
                {
                    float edge = gap * .42f;
                    for (int layer=3;won && layer>1;layer--)
                    {
                        float d = layer * edge;
                        Box(card,-d,-d,w+2*d,h+2*d,"FFBF2132",w*.095f+d);
                    }
                    Box(card,-edge,-edge,w+2*edge,h+2*edge,won?"FFF694":"DCFBFF",
                        w*.095f+edge,won?"FFA600":"78BCD2");
                }
                if (hero && live)
                {
                    heroCards[i] = card;
                    var tag = Box(card,-4,-4,w+8,h+48,Mint,14);
                    Icon(tag.transform,"check",14,h+14,23,OnMint);
                    Label(tag.transform,"HELD",36,h+4,w-36,42,22,OnMint,MiddleCenter,bold);
                    tags[i]=tag.gameObject;
                    tags[i].SetActive(held);
                }
                if (hidden) CardBack(card,w);
                else Face(card,hand.seats[seat].cards[i],w);
                if (!live && !lit) Box(card,0,0,w,h,"061D314C",w*.095f);
                if (hero && live)
                {
                    if (view == View.Practice && !IsPracticeTarget(index))
                    {
                        if (!held) Box(card,0,0,w,h,"08102F75",w*.095f);
                        continue;
                    }
                    Tap(Box(card,-3,-8,w+6,h+47,"00000000"),()=> {
                        if (view == View.Practice) PracticeHold(index);
                        else if (view == View.Daily) DailyHold(index);
                        else Hold(index);
                    });
                }
            }
        }

        void Table(Round hand)
        {
            bool live=hand.winners==0, teaching=view==View.Practice;
            result = live ? null : new Showdown(hand);
            var hero=hand.seats[0];
            int dealer=hand.DealerIndex;
            var house=hand.seats[dealer];
            // The dealer's hands end 26% down the stage, below the 96-unit header.
            float feltTop=96+(H-96)*.26f+12;
            float zone=H-452;
            if (teaching) PracticeHeader();
            else
            {
                IconButton("chevron-left",20,10,Back);
                Label(page,Career.Cities[player.room],111,8,224,43,26,White,MiddleLeft,bold);
                Label(page,playingBonus ? "Free bonus   "+player.Challenge.Number+" / "+BonusRound.Count :
                    "Entry "+Money(hand.stake)+"   •   LV "+player.Level,112,48,222,33,20,Muted,MiddleLeft);
                Wallet(357,15);
                IconButton("circle-help",624,10,()=>Open(View.Guide));
            }
            HostStage(H-96,true);
            Box(page,0,94,W,3,Trim[Venue]);
            Box(page,0,feltTop,W,H-feltTop,"01122410",0,"00152780");
            Box(page,0,H-290,W,290,Ink+"00",0,Ink);
            if (!teaching && playingBonus)
            {
                BonusTable(feltTop);
                return;
            }
            var chat=Box(page,240,100,240,feltTop-100,"00000000");
            if (teaching) Tap(chat,Narrate);
            else
            {
                if (!live && !player.quiet) Tap(chat,AnnounceResult);
                if (player.talk != TableTalk.CardsOnly)
                {
                    if (live) Tap(chat,TalkToMaya);
                    var button=Box(page,482,132+extra*.1f,66,56,"12102BCC",25);
                    for(int i=0;i<3;i++) Box(button.transform,13+i*15,23,10,10,Gold,5);
                    Tap(button,TalkToMaya);
                }
            }
            // Fit the dealer, pot and opponents between the rail and the player's ribbon.
            // Scale this group only on short screens. Player cards keep their full touch area.
            float available=zone-feltTop;
            const float minHeight=570;
            float scale=Mathf.Min(1,available/minHeight);
            float spare=Mathf.Max(0,available-minHeight);
            var felt=Node(page,"Felt",0,feltTop,W,0);
            felt.localScale=Vector3.one*scale;
            float tagWidth=live?164:396;
            var dealerTag=Box(felt,360-tagWidth/2,-3,tagWidth,46,"071623ED",23).transform;
            Label(dealerTag,live?"Maya":"Maya   /   "+Showdown.Describe(house.score),8,0,tagWidth-16,46,25,
                !live && house.payout>0?Gold:White,MiddleCenter,bold);
            Cards(felt,hand,dealer,360,53,88,9);

            float center=198+spare*.28f;
            if (live)
            {
                float size = 120+spare*.34f;
                float amountWidth = 40*Money(hand.Pot).Length+8;
                float left = (W-size-amountWidth)/2;
                Box(felt,left+5,center+size*.26f+66,size*.74f,size*.14f,"02132055",size*.07f);
                potDisplay = Node(felt,"Pot",0,center,W,128);
                Art(potDisplay,3,left-8,62-size/2,size);
                Shine(potDisplay,"POT",left+size,5,amountWidth,42,25,White);
                Shine(potDisplay,Money(hand.Pot),left+size-15,33,amountWidth+30,89,60,Gold);
            }
            else
            {
                bool promoted=!teaching && player.lastHand.levelPrize>0;
                float height=promoted?166:140;
                var frame=Box(felt,46,center-(promoted?7:4),628,height,
                    promoted?Gold:hero.payout>0?"F7DA90":"688592",25);
                var pot=Box(frame.transform,2,2,624,height-4,"0E2635",24,"061422").transform;
                int net=hero.payout-hand.stake+player.LastBonus;
                string netLabel=(net>0?"+":"")+Money(net)+" chips";
                Label(pot,result.Title,10,0,604,54,38,Gold,MiddleCenter,bold);
                Label(pot,result.Reason,12,50,600,38,24,White);
                if (teaching)
                    Label(pot,"Practice pot  "+Money(hand.Pot)+"    /    Balance unchanged",8,89,608,42,23,Mint);
                else
                {
                    Label(pot,netLabel,15,89,216,42,25,net<0?"FFB7A1":net==0?White:Mint,MiddleCenter,bold);
                    Label(pot,"Pot  "+Money(hand.Pot),236,89,187,42,23,White);
                    Box(pot,435,91,160,38,"154540",19);
                    Label(pot,"+"+player.LastXP+" XP  ›",435,89,160,42,23,Mint,MiddleCenter,bold);
                    Tap(frame,ShowLevels);
                    if (promoted)
                    {
                        Box(pot,0,130,624,34,Gold,17,"F5B94D");
                        Label(pot,Promotion(),10,130,604,34,22,Dark,MiddleCenter,bold);
                    }
                }
            }
            if (teaching) PracticeMessage(450+spare*.75f,felt);
            else if (player.InDuel) Scoreboard(felt,390+spare*.75f);
            else if (dealer==1)
            {
                float y = 390+spare*.75f;
                var progress = Box(felt,74,y,572,120,"02101B8F",24);
                var t = progress.transform;
                Art(t,7,-6,-6,128);
                Shine(t,player.Level.ToString(),18,35,80,62,33);
                Shine(t,"WIN STREAK   "+player.streak,134,7,222,52,22,Gold,MiddleLeft);
                Label(t,LevelCounter+"  ›",357,7,186,52,21,White,MiddleRight);
                Meter(t,134,68,409,14,player.Progress);
                Tap(progress,ShowLevels);
            }
            for(int s=1;s<dealer;s++)
            {
                float cx=dealer==2?360:s==1?184:536;
                var bot=hand.seats[s];
                float y = 356+spare*.78f;
                var tile=Box(felt,cx-105,y+8,210,56,"061724DC",28).transform;
                Art(tile,s-1,-14,-16,86);
                Label(tile,Showdown.SeatName(hand,s),67,0,73,56,25,bot.payout>0?Gold:White,MiddleCenter,bold);
                Label(tile,"BOT",144,0,54,56,18,Muted);
                Cards(felt,hand,s,cx,y+78,54,6);
                if (!live) Shine(felt,Showdown.Describe(bot.score),cx-157,y+158,314,38,21,bot.payout>0?Gold:White);
            }
            Box(page,64,zone+25,92,2,"BCD5E666");
            Box(page,564,zone+25,92,2,"BCD5E666");
            Shine(page,"YOU",165,zone,100,50,25,Gold);
            heroRank=Shine(page,Showdown.Describe(hero.score),275,zone,278,50,28,hero.payout>0?Gold:White);
            Cards(page,hand,0,360,zone+77,124,12);
            if (teaching) PracticeActions();
            else if (live)
            {
                hintText=Shine(page,Selection(),10,H-164,700,47,23);
                ActionButton("Hint",24,H-111,206,90,Suggest,false);
                drawLabel=ActionButton(DrawTitle(),246,H-111,450,90,Draw);
            }
            else if (player.Challenge != null) BonusOffer(player.Challenge);
            else
            {
                string summary=player.LastBonus>0?"Bonus   +"+Money(player.LastBonus)+" included":
                    hero.payout>0?"Your payout   "+Money(hero.payout):"Your balance   "+Money(player.chips);
                Shine(page,summary,20,H-184,680,60,27,Gold);
                ActionButton("Rooms",24,H-111,206,90,()=>AfterResult(()=>Open(View.Lobby)),false);
                if (player.CanPlay(player.room))
                {
                    string next = !player.InDuel ? "Deal again" : player.Match(player.room).Finished ? "Rematch" : "Next hand";
                    ActionButton(next+"   "+Money(hand.stake),246,H-111,450,90,()=>AfterResult(()=>Deal(player.room)));
                }
                else if (player.chips<Career.Stakes[0]) ActionButton("Refill   +500",246,H-111,450,90,()=>AfterResult(Refill));
                else ActionButton("Lower entry",246,H-111,450,90,()=>AfterResult(()=>Open(View.Lobby)));
            }
        }
    }
}
