using System;
using System.Linq;
using Dealer;
using UnityEngine;
using Random=System.Random;

public static class FirstUpdateChecks
{
    static void Require(bool ok,string message)
    {
        if (!ok) throw new Exception("First update: "+message);
    }

    static Career Reload(Career p) => JsonUtility.FromJson<Career>(JsonUtility.ToJson(p));

    public static void Run()
    {
        var invite=new DailyRun();
        Require(invite.ShareText(9800)=="" && invite.InviteLine==null,"no early invitation");
        for (int score=0;score<=DailyRun.Count;score++)
        {
            invite.played=DailyRun.Count;
            invite.wonMask=(1<<score)-1;
            string text=invite.ShareText(9800);
            Require(text.Contains(score+"/5") && text.Contains(DailyRun.DayLabel(9800)) &&
                text.EndsWith("\n"+DailyRun.DownloadUrl) && text.Contains(score==5?"match":"beat") &&
                invite.InviteLine==(score==5?"mayaPerfectInvite":"mayaInvite") &&
                Resources.Load<AudioClip>("Voice/"+invite.InviteLine),"invitation "+score);
        }
        Require(Resources.Load<Texture2D>("Dealer") && Resources.Load<Texture2D>("InviteQR"),"share artwork");
        Require(DailyRun.DownloadUrl.StartsWith("https://play.google.com/store/apps/details?id=com.micorlov.pokervsdealer&referrer=")
            && Uri.UnescapeDataString(DailyRun.DownloadUrl).Contains("utm_campaign=maya_daily"),"store campaign");
        var rng=new Random(101);
        var p=JsonUtility.FromJson<Career>("{\"players\":1,\"day\":9800,\"chips\":3250,\"xp\":100}");
        p.Tick(9800);
        Require(p.history.Count==0 && p.feltStyle==0 && p.backStyle==0 && p.faceStyle==0,"old profile");
        p.duelMode=true;
        p.Deal(0,rng).held=9;
        string pending=JsonUtility.ToJson(p.pending);
        p.feltStyle=2; p.backStyle=3; p.faceStyle=1;
        for (int i=0;i<DailyRun.Count;i++)
        {
            var deal=DailyRun.Deal(p.day,i);
            var example=p.daily.Current(p.day);
            Require(deal.deck.SequenceEqual(example.deck) && deal.deck.Distinct().Count()==52 &&
                !deal.deck.SequenceEqual(DailyRun.Deal(p.day+1,i).deck),"shared shuffle");
            p.daily.held=i+2;
            p=Reload(p);
            Require(p.daily.Current(p.day).held==i+2,"restore selection");
            var done=p.daily.Submit(p.day);
            Require(done!=null && p.daily.played==i+1 && p.daily.Submit(p.day)==null,"only one draw");
            p=Reload(p);
            Require(JsonUtility.ToJson(p.daily.Current(p.day))==JsonUtility.ToJson(done),"resume result");
            Require(p.daily.Won(i)==(done.winners==1 && done.seats[0].payout>0) &&
                p.daily.Tied(i)==(done.winners==2),"score");
            p.daily.Advance();
        }
        Require(p.daily.Complete && p.daily.Current(p.day)==null && p.daily.Submit(p.day)==null &&
            p.daily.ShareText(p.day).Contains(p.daily.Wins+"/5"),"complete");
        Require(p.chips==3225 && p.xp==100 && p.hands==0 && p.history.Count==0 && p.Match(0).played==0 &&
            JsonUtility.ToJson(p.pending)==pending,"separate career");
        Require(p.feltStyle==2 && p.backStyle==3 && p.faceStyle==1,"saved styles");
        p.Tick(9801);
        Require(p.daily.played==0 && p.daily.held==0 && p.daily.Wins==0,"new UTC challenge");
        var first=p.Finish(rng);
        Require(p.history[0].duel && p.history[0].hand.held==9 && first.seats.Length==2,"duel replay");
        for (int i=0;i<25;i++)
        {
            p.players=1+i%3;
            long balance=p.chips;
            var hand=p.Deal(0,rng);
            hand.held=i;
            var before=(int[])hand.seats[0].cards.Clone();
            p.Finish(rng);
            p=Reload(p);
            var record=p.history[0];
            Require(record.Opening.SequenceEqual(before) && record.Net==p.chips-balance &&
                record.xp==p.LastXP && JsonUtility.ToJson(record.hand)==JsonUtility.ToJson(hand),"saved replay");
        }
        Require(p.history.Count==20 && p.history[0].number==26 && p.history[19].number==7,"bounded history");
        Debug.Log("PASS daily challenge, day rollover, score, styles, history, replay and legacy profiles");
    }
}
