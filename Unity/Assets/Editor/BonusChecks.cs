using System;
using System.Linq;
using System.Collections.Generic;
using Dealer;
using UnityEngine;
using Random = System.Random;

public static class BonusChecks
{
    static void Require(bool condition,string description)
    {
        if (!condition) throw new Exception("Bonus: "+description);
    }

    public static void Run()
    {
        var rng=new Random(711);
        var profile=JsonUtility.FromJson<Career>("{\"players\":1,\"wins\":16,\"chips\":1000000}");
        int offers=0,won=0,tied=0,lost=0,declined=0,previous=0;
        const int count=BonusRound.Count;
        var cycle=new HashSet<BonusKind>();
        var winners=new HashSet<BonusKind>();
        var losers=new HashSet<BonusKind>();
        var voices=new HashSet<string>();
        BonusKind? last=null;
        Require(count==12 && Enum.GetValues(typeof(BonusKind)).Length==count,"twelve games");
        Require(BonusRound.Total21(12,25,8)==12 && BonusRound.Total21(12,11)==21,"soft aces");
        for(int i=0;i<6000;i++)
        {
            profile.players=i%3+1;
            profile.duelMode=true;
            var hand=profile.Deal(0,rng);
            Require(!profile.PlayBonus(0),"no replay on deal");
            hand.held=Poker.Strategy(hand.seats[0].cards);
            int due=profile.nextHighCardWin;
            long initial=profile.chips;
            profile.Finish(rng);
            var game=profile.Challenge;
            int payout=hand.seats[0].payout;
            Require(profile.chips==initial+payout+profile.LastBonus,"banked");
            Require((game!=null)==(payout>0 && hand.winners==1 && profile.wins>=due),"eligibility");
            if (game==null) continue;
            if (offers%count==0) cycle.Clear();
            Require(cycle.Add(game.Kind) && game.Kind!=last && game.Number==cycle.Count,"rotation");
            last=game.Kind;
            if (voices.Add(game.Voice)) Require(Resources.Load<AudioClip>("Voice/"+game.Voice),game.Voice);
            offers++;
            Require(previous==0 ? profile.wins==17 : profile.wins-previous>=2 && profile.wins-previous<=4,"spacing");
            previous=profile.wins;
            long bank=profile.chips;
            int bonus=profile.LastBonus, xp=profile.xp, streak=profile.streak;
            string score=profile.Match(0).Score;
            Require(game.Profit==payout-hand.stake,"net only");
            if (offers%5==0)
            {
                declined++;
                profile.DismissChallenge();
                Require(!profile.PlayBonus(1) && bank==profile.chips,"decline");
            }
            else
            {
                while (!game.Done)
                {
                    Require(game.Step<10 && game.Options>0 && profile.chips==bank,"progress");
                    Require(!profile.PlayBonus(-1) && !profile.PlayBonus(game.Options),"invalid action");
                    if (game.First>=0) Require(!profile.PlayBonus(game.First),"same tile");
                    int pick;
                    do { pick=rng.Next(game.Options); } while (pick==game.First);
                    Require(profile.PlayBonus(pick),"valid action");
                }
                Require(!profile.PlayBonus(0),"settle once");
                CheckResult(hand,game);
                if (game.Extra>0) { winners.Add(game.Kind); won++; }
                else if (game.Tied) tied++;
                else { losers.Add(game.Kind); lost++; }
                Require(profile.chips==bank+game.Extra && profile.LastBonus==bonus+game.Extra,"credit");
                Require(profile.xp==xp && profile.streak==streak && profile.Match(0).Score==score && profile.hands==i+1,"poker unaffected");
            }
            var saved=JsonUtility.FromJson<Career>(JsonUtility.ToJson(profile));
            Require(saved.chips==profile.chips && saved.nextHighCardWin==profile.nextHighCardWin &&
                saved.bonusMask==profile.bonusMask && saved.lastBonusGame==profile.lastBonusGame &&
                saved.Challenge==null && !saved.PlayBonus(0),"save and reload");
            profile=saved;
        }
        Require(winners.Count==count && losers.Count==count && voices.Count==count && tied>0 && declined>0,"outcome coverage");
        Debug.Log($"PASS all 12 bonuses, {offers} offers, {won} doubled, {tied} tied, {lost} lost, {declined} declined");
    }

    static void CheckResult(Round hand,BonusRound g)
    {
        int p=g.Pick, result;
        int Rank(int i) => Poker.Rank(g.Card(i));
        switch (g.Kind)
        {
            case BonusKind.HighCard:
                Require(g.Card(0)==hand.deck[hand.cursor] && g.Card(1+p)==hand.deck[hand.cursor+1+p],"fixed draw");
                result=Rank(1+p)-Rank(0);
                break;
            case BonusKind.Color: result=(g.Card(0)/13%2==1 ? 0 : 1)==p ? 1:-1; break;
            case BonusKind.Higher: result=p==0 ? Rank(1)-Rank(0) : Rank(0)-Rank(1); break;
            case BonusKind.Inside:
                Require(Rank(1)-Rank(0)>=2 && g.Card(2)==hand.deck[hand.cursor+2],"bounds");
                result=(Rank(2)-Rank(0))*(Rank(1)-Rank(2))*(p==0?1:-1);
                break;
            case BonusKind.Quick21: result=g.Player21>21?-1:g.Dealer21>21?1:g.Player21-g.Dealer21; break;
            case BonusKind.Dice:
                Require(Enumerable.Range(0,5).All(i=>g.Die(i)>=1 && g.Die(i)<=6),"dice range");
                result=g.Die(0)+g.Die(1)-g.Die(2)-g.Die(3);
                break;
            case BonusKind.Memory:
                Require(Enumerable.Range(0,6).GroupBy(g.Tile).All(x=>x.Count()==2),"three pairs");
                result=g.Tile(g.First)==g.Tile(p)?1:-1;
                break;
            case BonusKind.Safe: result=p==g.Trap?-1:1; break;
            case BonusKind.Ace:
                var positions=new[]{false,true,false};
                for(int j=0;j<BonusRound.Swaps;j++)
                {
                    int a=g.SwapLeft(j),b=g.SwapRight(j);
                    (positions[a],positions[b])=(positions[b],positions[a]);
                }
                result=positions[p]?1:-1;
                break;
            case BonusKind.CountChips: result=g.Answer(p)==Enumerable.Range(0,5).Sum(g.Tile)?1:-1; break;
            case BonusKind.Gold: result=p>=g.Target-1 && p<=g.Target+1?1:-1; break;
            case BonusKind.Last: Require(g.Remaining==0,"last chip"); result=g.Taken==0?1:-1; break;
            default: throw new Exception("Unknown bonus");
        }
        Require((result==0)==g.Tied && g.Extra==(result>0?g.Profit:0),g.Title);
    }
}
