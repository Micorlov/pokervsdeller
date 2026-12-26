using System;
using System.Linq;
using UnityEngine;
using Dealer;
using Random = System.Random;

public static class DuelChecks
{
    static void Require(bool ok,string description)
    {
        if (!ok) throw new Exception(description);
    }

    public static void Run()
    {
        var rng = new Random(422);
        var legacy = JsonUtility.FromJson<Career>("{\"players\":1,\"chips\":1300}");
        Require(!legacy.InDuel && legacy.Match(0).you==0 && legacy.chips==1300,"Legacy save");
        var career = new Career {duelMode=true};
        var match = career.Match(0);
        var sample = new Round(1,25,rng){winners=1};
        match.Record(sample);
        match.Record(sample);
        Require(match.Intro=="myPoint" && match.rallied,"Dealer on match point");
        sample.seats[0].payout=50;
        match.Record(sample);
        match.Record(sample);
        sample.winners=2;
        match.Record(sample);
        Require(match.Decider && match.Intro=="deciding","Ties replay");
        career.Deal(0,rng).held=9;
        career=JsonUtility.FromJson<Career>(JsonUtility.ToJson(career));
        Require(career.InDuel && career.inHand && career.Match(0).Decider && career.pending.held==9,"Duel resume");
        var end=career.Finish(rng);
        Require(career.Match(0).Finished==(end.winners==1) && career.Match(1).you==0,"Per-room score");
        sample.winners=1;
        match.Record(sample);
        Require(match.Outcome=="comeback" && match.titles==1 && match.played==1,"Comeback title");
        match.BeginHand();
        Require(match.you+match.dealer==0 && match.titles==1 && !match.rallied,"Rematch");
        sample.seats[0].payout=0;
        for(int i=0;i<3;i++) match.Record(sample);
        Require(match.Outcome=="duelLost" && match.titles==1 && match.played==2,"Lost duel");
        var a=new Career {duelMode=true, chips=1000000};
        var b=new Career {chips=1000000};
        var randomA=new Random(592); var randomB=new Random(592);
        int close=0;
        for(int i=0;i<2000;i++)
        {
            var r=a.Deal(i%2,randomA);
            var s=b.Deal(i%2,randomB);
            r.held=s.held=i%32;
            a.Finish(randomA);
            b.Finish(randomB);
            if(r.LastCardMatters()) close++;
            Require(r.deck.SequenceEqual(s.deck) && r.seats.SelectMany(x=>x.cards).SequenceEqual(s.seats.SelectMany(x=>x.cards))
                && r.seats[0].payout==s.seats[0].payout && a.chips==b.chips && a.xp==b.xp,"Unchanged play");
        }
        Require(close>0 && close<2000 && b.Match(0).played==0,"Conditional last card");
        sample.seats[0].score=Poker.Score(new[]{11,24,1,30,41});
        sample.seats[1].cards=new[]{7,20,4,5,13};
        sample.deck=new[]{33,12};
        sample.cursor=1;
        Require(!sample.LastCardMatters(),"No discarded cards");
        sample.deck[1]=46;
        Require(sample.LastCardMatters(out string ranks) && ranks=="Dealer wins with 9","Nine can win");
        sample.seats[1].cards=new[]{0,3,6,8,25};
        sample.deck=new[]{13,12};
        Require(sample.LastCardMatters(out string suited) && !suited.Contains("wins with"),"Suit matters");
        sample.deck=new[]{12,25,38};
        sample.seats[0].score=Poker.Score(new[]{8,9,10,11,12});
        Require(!sample.LastCardMatters(),"No pause for a lock");
        foreach(string name in "lastCard deciding yourPoint myPoint comeback duelWon duelLost challenge even lead rareHand".Split(' '))
            Require(Resources.Load<AudioClip>("Voice/"+name),name);
        Require(Resources.Load<AudioClip>("pulse"),"Heartbeat");
        Debug.Log("PASS duel resume, comeback, titles, rematch, legacy, split, "+close+" contested out of 2000 identical paired games");
    }
}
