using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        bool playingBonus;
        BonusRound Game => player.Challenge;
        RectTransform houseCard;
        readonly RectTransform[] choices = new RectTransform[3];
        Text keepLabel;
        float boardY;
        int goldPosition;
        bool announcedBonus;

        IEnumerator InviteAfterResult(BonusRound offer)
        {
            yield return new WaitForSecondsRealtime(.45f);
            while (view==View.Table && Game==offer && !playingBonus)
            {
                if (announcement==null && !speech.isPlaying)
                {
                    Speak(offer.Voice,true);
                    announcedBonus=true;
                    yield break;
                }
                yield return null;
            }
        }

        void BonusOffer(BonusRound offer)
        {
            int banked=offer.Profit+player.LastBonus;
            string prompt=offer.Title+"    /    Double your "+Money(offer.Profit)+" profit";
            Shine(page,prompt,14,H-185,692,64,27,Gold);
            ActionButton("Keep +"+Money(banked),24,H-111,257,90,CloseBonus,false);
            ActionButton("Play for +"+Money(banked+offer.Profit),297,H-111,399,90,() => {
                bool speaking=announcedBonus && speech.isPlaying && lastLine==offer.Voice;
                if (!speaking) StopAnnouncement();
                Track("bonus_start",("game",offer.Kind.ToString()));
                playingBonus=true;
                Redraw();
                Sound("deal");
                if (!announcedBonus) Speak(offer.Voice,true);
                else if (offer.Kind==BonusKind.HighCard && !speaking) Speak("pickCard",true);
            });
        }

        void CloseBonus()
        {
            StopAnnouncement();
            playingBonus=false;
            player.DismissChallenge();
            Redraw();
        }

        void BonusTable(float top)
        {
            bool done=Game.Done, won=Game.Extra>0;
            int banked=Game.Profit+player.LastBonus;
            var edge=Box(page,40,top+5,640,124,won?"FFF8AC":"DBBB7D",24,"9C681F");
            var panel=Box(edge.transform,2,2,636,120,"16344B",22,"051321").transform;
            string title=!done ? Game.Title : won ? "Win doubled!" : Game.Tied ? "Tie! You keep your win" : "You keep your win";
            Shine(panel,title,10,4,616,54,36,Gold);
            string amount=done ? "+"+Money(banked)+" chips" : "+"+Money(banked)+"   to   +"+Money(banked+Game.Profit);
            Shine(panel,amount,10,53,616,60,41,Mint);
            boardY=(top+132+H-212-480)*.5f;
            houseCard=null;
            System.Array.Clear(choices,0,choices.Length);
            string hint=BonusBoard();
            Shine(page,hint,18,H-212,684,52,26);
            string note=done ? Game.Title+"    /    "+(won?"Extra  +"+Money(Game.Extra):"No chips lost") :
                "Your win is safe"+(player.LastBonus>0 ? "   •   Includes +"+Money(player.LastBonus)+" bonus" : "");
            Label(page,note,12,H-160,696,38,23,Muted);
            keepLabel=ActionButton(done?"Continue":"Keep +"+Money(banked),64,H-108,592,86,CloseBonus,done);
        }

        void BonusAction(int index)
        {
            if (!playingBonus || busy || !player.PlayBonus(index)) return;
            StopAnnouncement();
            if (Game.Done)
            {
                Save();
                Track("bonus_complete",("game",Game.Kind.ToString()),("chips",Game.Extra),
                    ("outcome",Game.Extra>0?"win":Game.Tied?"tie":"loss"));
            }
            StartCoroutine(BonusReveal(Game));
        }

        IEnumerator BonusReveal(BonusRound game)
        {
            busy=true;
            if (!player.reduced)
            {
                actor.WatchCards(0);
                keepLabel.text=game.Done ? "Revealing…" : "Your move…";
                keepLabel.color=C(Gold);
                keepLabel.GetComponentInParent<Button>().interactable=false;
                if (game.Kind==BonusKind.Ace && !game.Done) yield return ShuffleAce();
                else if (game.Done && houseCard)
                {
                    if (game.Kind==BonusKind.HighCard)
                    {
                        actor.WatchCards(game.Pick-1);
                        yield return Turn(choices[game.Pick],game.Card(1+game.Pick));
                        actor.WatchCards(0);
                    }
                    Sound("pulse");
                    yield return new WaitForSecondsRealtime(.48f);
                    int hidden=game.Kind==BonusKind.Inside ? 2 : game.Kind==BonusKind.Higher ? 1 :
                        game.Kind==BonusKind.Quick21 ? 4 : 0;
                    yield return Turn(houseCard,game.Card(hidden));
                }
                else if (game.Kind==BonusKind.Dice) yield return RollDice();
                else if (game.Done && game.Kind==BonusKind.Ace)
                    yield return Turn(choices[game.Pick],game.AceCard(game.Pick,false));
                else
                {
                    Sound(game.Done ? "reveal":"chip");
                    yield return new WaitForSecondsRealtime(game.Done ? .32f:.16f);
                }
            }
            Redraw();
            busy=false;
            if (!game.Done) yield break;
            if (game.Extra>0)
            {
                actor.Respond(round,true);
                Haptic(win:true);
                Sound("win");
                Speak("doubleWin",true);
                if (!player.reduced) StartCoroutine(Collect(page,round));
            }
            else
            {
                Sound("chip");
                if (player.talk != TableTalk.CardsOnly) Speak(game.Tied?"mayaSplit":"mayaKind",true);
            }
        }

        IEnumerator Turn(RectTransform card,int id)
        {
            Sound("flip");
            bool faceUp=false;
            for (float t=0;t<1 || !faceUp;t+=Time.unscaledDeltaTime/.42f)
            {
                float turn=Mathf.Clamp01(t);
                if (!faceUp && turn>=.5f)
                {
                    foreach (Transform child in card) child.gameObject.SetActive(false);
                    Face(card,id,card.rect.width);
                    Sound("reveal");
                    faceUp=true;
                }
                card.localRotation=Quaternion.Euler(0,180*(turn<.5f?turn:turn-1),0);
                card.localScale=Vector3.one*(1+.11f*Mathf.Sin(turn*Mathf.PI));
                yield return null;
            }
            card.localRotation=Quaternion.identity;
            card.localScale=Vector3.one;
        }
    }
}
