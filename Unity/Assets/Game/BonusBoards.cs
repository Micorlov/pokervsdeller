using System.Collections;
using UnityEngine;
using static Dealer.BonusKind;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        // Each board has a 720 by 480 play area between the prize and instructions.
        void CaptionRow(string text,float y,string tint=Gold) =>
            Shine(page,text,18,boardY+y,684,48,26,tint);

        void OptionsRow(params string[] labels)
        {
            float w=(656-16*(labels.Length-1))/labels.Length;
            for (int i=0;i<labels.Length;i++)
            {
                int pick=i;
                float x=32+i*(w+16);
                if (!Game.Done) ActionButton(labels[i],x,boardY+360,w,96,()=>BonusAction(pick));
                else
                {
                    bool selected=Game.Pick==i;
                    Box(page,x,boardY+360,w,96,selected?"234D57":"081A2CB0",18);
                    Shine(page,labels[i],x+8,boardY+360,w-16,96,28,selected?Gold:Muted);
                }
            }
        }

        RectTransform BonusCard(float x,float y,float width,int id=-1,int pick=-1,bool lit=false)
        {
            float h=width*1.46f;
            var card=Node(page,"Bonus card",x-width/2,boardY+y,width,h);
            Box(card,-3,6,width+6,h+6,"00101A95",17);
            if (lit) Box(card,-6,-6,width+12,h+12,"FFFCA0",19,"FFAB24");
            if (id<0) CardBack(card,width);
            else Face(card,id,width);
            if (pick>=0 && !Game.Done) Tap(Box(card,0,0,width,h,"00000000"),()=>BonusAction(pick));
            return card;
        }

        string BonusBoard()
        {
            bool done=Game.Done;
            switch (Game.Kind)
            {
                case HighCard:
                    CaptionRow("DEALER",0);
                    houseCard=BonusCard(360,50,112,done?Game.Card(0):-1,-1,done && !Game.Tied && Game.Extra==0);
                    if (done) Shine(page,"YOUR CARD",58+202*Game.Pick,boardY+222,200,48,25);
                    else CaptionRow("PICK A CARD",222,White);
                    for (int i=0;i<3;i++)
                    {
                        bool selected=done && Game.Pick==i;
                        choices[i]=BonusCard(158+202*i,278,130,selected?Game.Card(i+1):-1,i,selected);
                    }
                    return "Higher card wins. Aces are high.";
                case BonusKind.Color:
                    CaptionRow("DEALER’S CARD",5);
                    houseCard=BonusCard(360,62,177,done?Game.Card(0):-1);
                    OptionsRow("Red","Black");
                    if (!done)
                        for (int suit=0;suit<4;suit++)
                            Icon(page,Suits[suit],(suit%2==1?79:415)+suit/2*194,boardY+392,32,suit%2==1?"A6112C":Ink);
                    return done ? (Game.Red?"Red":"Black")+" wins" : "Hearts and diamonds count as red.";
                case Higher:
                    Shine(page,"FIRST CARD",93,boardY+8,240,48,26,Gold);
                    Shine(page,"NEXT CARD",387,boardY+8,240,48,26,Gold);
                    BonusCard(213,67,176,Game.Card(0));
                    houseCard=BonusCard(507,67,176,done?Game.Card(1):-1);
                    OptionsRow("Higher","Lower");
                    return "Call the next rank. Aces are high.";
                case Inside:
                    CaptionRow("WILL THE MIDDLE CARD FIT?",8);
                    BonusCard(151,77,154,Game.Card(0));
                    houseCard=BonusCard(360,65,170,done?Game.Card(2):-1);
                    BonusCard(569,77,154,Game.Card(1));
                    OptionsRow("Inside","Outside");
                    return "Aces are high. Matching either end is a tie.";
                case Quick21:
                    CaptionRow("DEALER"+(done?"    "+Game.Dealer21:""),-4);
                    bool third=done && Game.DealerHits;
                    BonusCard(third?246:303,43,95,Game.Card(3));
                    houseCard=BonusCard(third?360:417,43,95,done?Game.Card(4):-1);
                    if (third) BonusCard(474,43,95,Game.Card(5));
                    third=done && Game.Pick==0;
                    for(int i=0;i<(third?3:2);i++)
                        BonusCard((third?246:303)+114*i,201,95,Game.Card(i));
                    if (done) CaptionRow("YOU    "+Game.Player21,365,White);
                    else OptionsRow("Hit once","Stand");
                    return done ? Game.Player21>21 ? "You went over 21." : Game.Dealer21>21 ?
                        "Dealer went over 21." : "Closest to 21 wins." :
                        "You have "+Game.Player21+". Dealer hits once below 17.";
                case Dice: return DiceBoard();
                case Memory: return MemoryBoard();
                case Safe: return SafeBoard();
                case Ace: return AceBoard();
                case CountChips: return CountBoard();
                case BonusKind.Gold: return GoldBoard();
                case Last: return LastBoard();
                default: throw new System.InvalidOperationException();
            }
        }

        readonly RectTransform[] diceViews=new RectTransform[4];
        string DiceBoard()
        {
            CaptionRow(Game.Done?"DEALER    "+Game.DealerDice:"DEALER",0);
            CaptionRow("YOU    "+Game.PlayerDice,165,White);
            for (int i=0;i<4;i++)
            {
                int die=i;
                float x=220+i%2*162, y=boardY+(i<2?214:49);
                bool hidden=i>=2 && !Game.Done;
                var tile=Box(page,x,y,118,118,hidden?Navy:White,22,hidden?Dark:"CCD9EB");
                diceViews[i]=tile.rectTransform;
                if (hidden) Shine(tile.transform,"?",0,0,118,118,56,Gold);
                else Pips(tile.transform,Game.Die(i));
                if (i<2 && !Game.Done) Tap(tile,()=>BonusAction(die));
            }
            if (!Game.Done) OptionsRow("Roll left","Roll right","Keep");
            else CaptionRow(Game.Pick==2?"KEPT BOTH":"REROLLED "+(Game.Pick==0?"LEFT":"RIGHT"),380);
            return "Reroll one die or keep both. Higher total wins.";
        }

        void Pips(Transform die,int n)
        {
            void Dot(int x,int y) => Box(die,49+31*x,49+31*y,20,20,n==1?"CF2040":Ink,10);
            if (n%2==1) Dot(0,0);
            if (n>=2) { Dot(-1,-1); Dot(1,1); }
            if (n>=4) { Dot(-1,1); Dot(1,-1); }
            if (n==6) { Dot(-1,0); Dot(1,0); }
        }

        IEnumerator RollDice()
        {
            Sound("pulse");
            for (float s=0;s<1;s+=Time.unscaledDeltaTime/.72f)
            {
                float t=1-(1-s)*(1-s);
                for(int i=0;i<4;i++)
                    if(i>=2 || i==Game.Pick)
                    {
                        diceViews[i].localRotation=Quaternion.Euler(0,0,360*t*(i%2==0?1:-1));
                        diceViews[i].localScale=Vector3.one*(1+.15f*Mathf.Sin(s*Mathf.PI));
                    }
                yield return null;
            }
            Sound("reveal");
        }

        string MemoryBoard()
        {
            bool preview=Game.Step==0;
            CaptionRow(preview?"REMEMBER THE PAIRS":Game.Done?"YOUR PICKS":Game.First<0?"PICK A TILE":"FIND ITS MATCH",0);
            for(int i=0;i<6;i++)
            {
                int pick=i;
                bool selected=Game.First==i || Game.Done && Game.Pick==i;
                bool shown=preview || selected || Game.Done;
                float y=boardY+58+i/3*145;
                var edge=Box(page,78+i%3*192,y,180,132,selected?Gold:"7195A5",21);
                Box(edge.transform,4,4,172,124,shown?"FAFAFF":"203D5E",18,shown?"C9DAE8":Dark);
                if (shown) Icon(edge.transform,Suits[Game.Tile(i)],50,26,80,SuitColor(Game.Tile(i)));
                else
                {
                    Shine(edge.transform,(i+1).ToString(),0,0,180,132,42);
                    Tap(edge,()=>BonusAction(pick));
                }
            }
            if (preview) OptionsRow("Hide tiles");
            else CaptionRow(Game.Done?(Game.Extra>0?"MATCH!":"DIFFERENT SUITS"):Game.First<0?"0  /  2":"1  /  2",373,White);
            return "Pick two tiles with the same suit.";
        }

        string SafeBoard()
        {
            CaptionRow(Game.Done?"VAULT OPEN":Game.First<0?"PICK TWO SAFES":"ONE MORE SAFE",17);
            for(int i=0;i<5;i++)
            {
                int pick=i;
                bool selected=Game.First==i || Game.Done && Game.Pick==i;
                bool open=selected || Game.Done;
                float x=i<3?95+i*182:186+(i-3)*182;
                var safe=Box(page,x,boardY+84+i/3*181,166,166,selected?Gold:"7190A8",28,"4A5B70");
                Box(safe.transform,5,5,156,156,open?Ink:"365674",24,Dark);
                if (open && i==Game.Trap) Shine(safe.transform,"TRAP",0,0,166,166,32,"FF9389");
                else if (open) Art(safe.transform,8,15,16,134);
                else
                {
                    Icon(safe.transform,"lock-keyhole",50,25,66,Gold);
                    Shine(safe.transform,(i+1).ToString(),0,93,166,52,27);
                    Tap(safe,()=>BonusAction(pick));
                }
                if (selected && i!=Game.Trap) Icon(safe.transform,"check",123,6,32,Mint);
            }
            return Game.Done ? Game.Extra>0?"Two safe picks!":"You found the trap." : "Find two chips. One safe hides a trap.";
        }

        string AceBoard()
        {
            bool preview=Game.Step==0;
            int ace=Game.AceAt;
            CaptionRow(preview?"WATCH THE ACE":Game.Done?"THE ACE WAS IN SLOT "+(ace+1):"WHERE IS THE ACE?",0);
            for(int i=0;i<3;i++)
            {
                int face=Game.AceCard(i,preview);
                choices[i]=BonusCard(158+202*i,84,161,preview || Game.Done ? face : -1,preview?-1:i,Game.Done && Game.Pick==i);
            }
            if(preview) OptionsRow(player.reduced?"Show swaps":"Shuffle");
            else
            {
                for(int i=0;i<3;i++)
                    Shine(page,(i+1).ToString(),78+202*i,boardY+333,160,50,29,White);
                if(player.reduced)
                {
                    string swaps="";
                    for(int i=0;i<BonusRound.Swaps;i++)
                        swaps+=(i==0?"":"    •    ")+(Game.SwapLeft(i)+1)+" & "+(Game.SwapRight(i)+1);
                    CaptionRow(swaps,396);
                }
            }
            return player.reduced ? "Track the swaps from left to right." : "Follow the ace through four swaps.";
        }

        IEnumerator ShuffleAce()
        {
            foreach (var card in choices)
            {
                foreach(Transform child in card) child.gameObject.SetActive(false);
                CardBack(card,card.rect.width);
            }
            yield return new WaitForSecondsRealtime(.32f);
            for(int s=0;s<BonusRound.Swaps;s++)
            {
                int a=Game.SwapLeft(s), b=Game.SwapRight(s);
                var left=choices[a]; var right=choices[b];
                var from=left.anchoredPosition; var to=right.anchoredPosition;
                left.SetAsLastSibling();
                actor.WatchCards((a+b-2)*.5f);
                Sound("deal");
                for(float t=0;t<1;t+=Time.unscaledDeltaTime/.65f)
                {
                    float k=Mathf.SmoothStep(0,1,t);
                    float arc=Mathf.Sin(Mathf.PI*t);
                    left.anchoredPosition=Vector2.Lerp(from,to,k)+Vector2.up*(76*arc);
                    right.anchoredPosition=Vector2.Lerp(to,from,k)-Vector2.up*(76*arc);
                    left.localScale=Vector3.one*(1+.10f*arc);
                }
                left.anchoredPosition=to;
                right.anchoredPosition=from;
                left.localScale=Vector3.one;
                choices[a]=right;
                choices[b]=left;
                yield return new WaitForSecondsRealtime(.12f);
            }
        }

        void NumberChip(float x,float y,int value)
        {
            string tint=value>=7?"842E59":value>=4?"0D5776":"144F45";
            var ring=Box(page,x-65,boardY+y,130,130,"FFE791",65,"B67823").transform;
            Box(ring,4,4,122,122,tint,61);
            for (int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Box(ring,59+51*Mathf.Cos(a),59+51*Mathf.Sin(a),12,12,Gold,4).transform.localRotation=Quaternion.Euler(0,0,-30*i);
            }
            Box(ring,23,23,84,84,Ink,42);
            Shine(ring,value.ToString(),22,22,86,86,46);
        }

        string CountBoard()
        {
            CaptionRow(Game.Done?"TOTAL    "+Game.Sum:"ADD THE CHIPS",2);
            for(int i=0;i<5;i++)
            {
                float x=i<3 ? 204+156*i : 282+156*(i-3);
                float y=i<3 ? 56 : 201;
                if (Game.Step==1)
                {
                    Art(page,8,x-71,boardY+y-6,142);
                }
                else NumberChip(x,y,Game.Tile(i));
            }
            if(Game.Step==0) OptionsRow("Hide chips");
            else OptionsRow(Game.Answer(0).ToString(),Game.Answer(1).ToString(),Game.Answer(2).ToString());
            return Game.Step==0 ? "Add all five values, then hide the chips." : "Which total did you count?";
        }

        string GoldBoard()
        {
            CaptionRow(Game.Done?"YOUR STOP":"STOP IN THE GOLD ZONE",16);
            var bar=Box(page,39,boardY+133,642,129,Dark,19).transform;
            for(int i=0;i<10;i++)
            {
                bool gold=Mathf.Abs(i-Game.Target)<=1;
                Box(bar,13+62*i,12,58,105,gold?"FFE786":"315A76",9,gold?"C67D18":"132C49");
                if (gold) Icon(bar,"diamond",24+62*i,47,36,Ink);
            }
            var marker=Icon(bar,"spade",15,-47,54,White).rectTransform;
            var state=Shine(page,"",30,boardY+270,660,54,33);
            void Position(int i)
            {
                goldPosition=i;
                bool gold=Mathf.Abs(i-Game.Target)<=1;
                marker.gameObject.SetActive(!player.reduced || Game.Done);
                marker.anchoredPosition=new Vector2(42+i*62,20);
                state.text=gold?"GOLD":"BLUE";
                state.color=C(gold?Gold:"9FD3FF");
            }
            if(Game.Done)
            {
                Position(Game.Pick);
                CaptionRow(Game.Extra>0?"ON TARGET":"OUTSIDE THE ZONE",371);
            }
            else
            {
                Position(0);
                ActionButton("Stop",60,boardY+358,600,100,()=>BonusAction(goldPosition));
                StartCoroutine(Sweep(page,Game,Position));
            }
            return player.reduced ? "Tap Stop when the label reads GOLD." : "Tap Stop when the spade is over gold.";
        }

        IEnumerator Sweep(RectTransform owner,BonusRound game,System.Action<int> position)
        {
            float start=Time.unscaledTime;
            int last=0;
            while(owner && owner.gameObject.activeInHierarchy && !game.Done)
            {
                int tick=(int)((Time.unscaledTime-start)/(player.reduced?.42f:.155f))%18;
                int next=tick>9 ? 18-tick : tick;
                if (next!=last) { position(next); last=next; }
                yield return null;
            }
        }

        string LastBoard()
        {
            int n=Game.Remaining;
            if (Game.Done)
            {
                CaptionRow("LAST CHIP",35);
                Art(page,8,227,boardY+87,266);
                CaptionRow(Game.Taken==0?"YOU TOOK THE LAST CHIP":"THE DEALER TOOK THE LAST CHIP",365,White);
                return "The last chip wins.";
            }
            CaptionRow(n+(n==1?" CHIP LEFT":" CHIPS LEFT"),10);
            for(int i=0;i<n;i++)
            {
                int rowSize=Mathf.Min(n-i/6*6,6);
                float x=360+(i%6-(rowSize-1)*.5f)*101;
                Art(page,8,x-58,boardY+67+(n<=6?55:i/6*106),116);
            }
            string move=Game.Step==0?"YOU GO FIRST":
                "YOU TOOK "+(Game.Pick+1)+"    /    DEALER TOOK "+Game.Taken;
            CaptionRow(move,289,White);
            if (n==1) OptionsRow("Take 1");
            else OptionsRow("Take 1","Take 2");
            return "Take turns removing 1 or 2. Take the last to win.";
        }
    }
}
