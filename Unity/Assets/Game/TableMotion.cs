using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        readonly Coroutine[] lifts = new Coroutine[5];
        bool skipFlip;

        void Lift(int index, bool held)
        {
            if (lifts[index]!=null) StopCoroutine(lifts[index]);
            var card=heroCards[index];
            tags[index].SetActive(held);
            var end=card.anchoredPosition;
            end.y=-card.rect.height*.5f+(held?18:0);
            if (player.reduced) card.anchoredPosition=end;
            else lifts[index]=StartCoroutine(Slide(card,end));
        }

        IEnumerator Slide(RectTransform card, Vector2 end)
        {
            var start=card.anchoredPosition;
            for (float t=0;t<1;t+=Time.unscaledDeltaTime/.12f)
            {
                if (!card) yield break;
                float settle=1-Mathf.Exp(-6*t)*Mathf.Cos(t*6.8f);
                card.anchoredPosition=Vector2.LerpUnclamped(start,end,settle);
                yield return null;
            }
            if (card) card.anchoredPosition=end;
        }

        IEnumerator DealAnimation()
        {
            busy=true;
            if(entering && view==View.Table)
            {
                entering=false;
                foreach(var card in heroCards) card.localScale=Vector3.zero;
                StartCoroutine(Arrival(page));
                yield return new WaitForSecondsRealtime(.48f);
            }
            actor.DealCards();
            var from = new Vector3[5];
            var landings=new Vector3[5];
            for(int i=0;i<5;i++) landings[i]=heroCards[i].localPosition;
            var shadows=new RectTransform[5];
            var rest=new Vector2[5];
            for(int i=0;i<5;i++)
            {
                shadows[i]=(RectTransform)heroCards[i].GetChild(0);
                rest[i]=shadows[i].anchoredPosition;
            }
            int released = 0;
            while(actor.DealTime<DealerActor.ReleaseTime(4)+.426f)
            {
                float time=actor.DealTime;
                if(released<5 && time>=DealerActor.ReleaseTime(released))
                {
                    Sound("deal");
                    var origin=heroCards[0].parent.InverseTransformPoint(actor.ReleasePoint());
                    origin.z=0;
                    do { from[released++]=origin; } while(released<5 && time>=DealerActor.ReleaseTime(released));
                }
                for(int i=0;i<5;i++)
                {
                    float age=time-DealerActor.ReleaseTime(i);
                    float t=Mathf.Clamp01(age/.34f);
                    // Decelerate across the felt, then spring back from the landing.
                    float k=1-(1-t)*(1-t);
                    float flight=ChipFlight.Bounce(Mathf.Clamp01(age/.42f));
                    float skid=Mathf.Sin(Mathf.PI*Mathf.Clamp01((age-.27f)/.15f));
                    var card=heroCards[i];
                    card.localPosition=Vector3.Lerp(from[i],landings[i],k)+
                        new Vector3(14*(i-2)*4*t*(1-t),76*flight-7*skid,0);
                    float scale=age<0?0:.32f+.68f*k+.045f*flight;
                    card.localScale=Vector3.one*scale;
                    card.localRotation=Quaternion.Euler(68*(1-k)+12*flight,9*(i-2)*flight,(1-k)*(14*i-24)+2*skid);
                    shadows[i].anchoredPosition=rest[i]+new Vector2(9,-36)*flight;
                }
                yield return null;
            }
            for(int i=0;i<5;i++)
            {
                shadows[i].anchoredPosition=rest[i];
                heroCards[i].localPosition=landings[i];
                heroCards[i].localScale=Vector3.one;
                heroCards[i].localRotation=Quaternion.identity;
            }
            busy=false;
        }

        IEnumerator FlipRows(Round hand)
        {
            // The round is already settled. The overlay accepts a skip without forwarding
            // that press to a button on the next screen.
            skipFlip=false;
            var overlay=Box(page,0,0,W,H,"00000000");
            overlay.raycastTarget=true;
            var skip=overlay.gameObject.AddComponent<Button>();
            skip.transition=Selectable.Transition.None;
            skip.navigation=new Navigation { mode=Navigation.Mode.None };
            skip.onClick.AddListener(()=>skipFlip=true);
            string clue=null;
            bool suspense = view==View.Table && hand.LastCardMatters(out clue);
            if (view==View.Table)
            {
                var bar=Box(overlay.transform,0,H-172,W,172,Ink,0,Dark).transform;
                Box(bar,127,54,466,76,"1C3349",38,"102336");
                Shine(bar,"Tap anywhere to reveal",140,54,440,76,26);
            }
            for(int seat=0;seat<hand.seats.Length;seat++)
            {
                if (seat==1)
                {
                    heroRank.text=Showdown.Describe(hand.seats[0].score);
                    heroRank.resizeTextForBestFit=true;
                    heroRank.resizeTextMinSize=14;
                    heroRank.resizeTextMaxSize=28;
                }
                int mask=seat==0 ? (31 & ~hand.held) : suspense && seat==hand.DealerIndex ? 15 : 31;
                if(mask==0) continue;
                int shown=0;
                Sound("reveal");
                for(float time=0;time<.39f || shown!=mask;time+=Time.unscaledDeltaTime)
                {
                    if(skipFlip) yield break;
                    for(int i=0;i<5;i++)
                    {
                        int bit=1<<i;
                        if ((mask&bit)==0) continue;
                        var card=(RectTransform)rows[seat].GetChild(i);
                        float t=Mathf.Clamp01((time-i*.043f)/.21f);
                        if(t>=.5f && (shown&bit)==0)
                        {
                            for(int j=card.childCount-1;j>=0;j--) card.GetChild(j).gameObject.SetActive(false);
                            Face(card,hand.seats[seat].cards[i],card.rect.width);
                            shown|=bit;
                        }
                        float arc=Mathf.Sin(t*Mathf.PI);
                        card.localScale=Vector3.one*(1+arc*.074f);
                        card.localRotation=Quaternion.Euler(7*arc,(t<.5f?t:t-1)*180,arc*(i-2)*1.8f);
                    }
                    yield return null;
                }
                for (int i=0;i<5;i++)
                {
                    var card=rows[seat].GetChild(i);
                    card.localScale=Vector3.one;
                    card.localRotation=Quaternion.identity;
                }
            }
            if (suspense && !skipFlip) yield return FinalCard(hand,clue);
        }

        IEnumerator FinalCard(Round hand,string clue)
        {
            var card=(RectTransform)rows[hand.DealerIndex].GetChild(4);
            var origin=card.anchoredPosition;
            var size=card.rect.size;
            var rim=Box(card,-5,-5,size.x+10,size.y+10,"FFF1A0",13,"F1A039");
            rim.transform.SetAsFirstSibling();
            foreach(Transform child in potDisplay) child.gameObject.SetActive(false);
            Box(potDisplay,91,10,538,111,"091930F2",27,"0B2038E3");
            Shine(potDisplay,"ONE LAST CARD",105,16,510,53,32,Gold);
            Label(potDisplay,clue,105,64,510,44,26,White);
            actor.WatchCards(.85f,1.28f);
            StopAnnouncement();
            if (player.talk!=TableTalk.CardsOnly && lastLine!="lastCard" && (player.InDuel || player.hands%3==1)) Speak("lastCard",true);
            Sound("pulse");
            bool flipped=false;
            for(float t=0;t<1.46f || !flipped;t+=Time.unscaledDeltaTime)
            {
                if(skipFlip) { fx.Stop(); yield break; }
                float lift=Mathf.SmoothStep(0,1,t/.38f)*Mathf.SmoothStep(1,0,(t-1.13f)/.33f);
                float turn=Mathf.SmoothStep(0,1,(t-.99f)/.42f);
                if (!flipped && turn>=.5f)
                {
                    foreach(Transform child in card) child.gameObject.SetActive(false);
                    Face(card,hand.seats[hand.DealerIndex].cards[4],size.x);
                    Sound("reveal");
                    flipped=true;
                }
                card.anchoredPosition=origin+new Vector2(21,14)*lift;
                card.localRotation=Quaternion.Euler(9*lift,180*(turn<.5f?turn:turn-1),-5*lift);
                card.localScale=Vector3.one*(1+.16f*lift);
                yield return null;
            }
        }

        IEnumerator Collect(RectTransform owner,Round hand)
        {
            int category=Poker.Category(hand.seats[0].score);
            if (player.InDuel && player.Match(player.room).you==3) category=Mathf.Max(category,7);
            if(!playingBonus && Poker.Category(hand.seats[0].score)>=6)
                StartCoroutine(WinningTitle(owner,Poker.Category(hand.seats[0].score)));
            int count=category>=9 ? 18 : category>=6 ? 12 : 8;
            var chips=Node(owner,"Payout",0,0,W,H).gameObject.AddComponent<ChipFlight>();
            // Run along the empty rail instead of crossing the score or dealer’s face.
            int winners=playingBonus ? 0 : result.Highlights(hand.seats[0]);
            var effects=Node(owner,"Win light",0,0,W,H).gameObject.AddComponent<WinLight>();
            effects.Configure(category,winners);
            float duration=category==9?2.25f:category>=6?1.68f:1.08f;
            for(float time=0;time<duration;time+=Time.unscaledDeltaTime)
            {
                if(!owner || !owner.gameObject.activeInHierarchy) yield break;
                effects.Animate(time/duration);
                chips.Play(count,time);
                yield return null;
            }
            if(chips) Destroy(chips.gameObject);
            if(effects) Destroy(effects.gameObject);
        }
    }
}
