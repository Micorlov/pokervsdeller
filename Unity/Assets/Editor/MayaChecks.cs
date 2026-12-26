using Dealer;
using UnityEngine;
using System.Linq;

public static class MayaChecks
{
    static void Require(bool ok,string label)
    {
        if (!ok) throw new System.Exception("Maya: "+label);
    }

    static void CheckStory(TableTalk style, string start, params string[] endings)
    {
        var choices=Maya.Replies(style,start);
        Require(choices.Length==2 && Resources.Load<AudioClip>("Voice/"+start),start);
        for (int i=0;i<choices.Length;i++)
        {
            string next=choices[i].next;
            var followUp=Maya.Replies(style,next);
            Require(followUp.Length==2 && Resources.Load<AudioClip>("Voice/"+next),next);
            for (int j=0;j<followUp.Length;j++)
            {
                string end=followUp[j].next;
                int extra=end=="mayaCoffee" && style==TableTalk.Flirty ? 1 : 0;
                Require(end==endings[2*i+j] && Maya.Replies(style,end).Length==extra &&
                        Resources.Load<AudioClip>("Voice/"+end),end);
            }
        }
    }

    static void CheckPostcards()
    {
        var p=JsonUtility.FromJson<Career>("{\"wins\":3}");
        Require(MayaStory.Shared(p)==0 && p.storyWindow==WindowChoice.None,"legacy save");
        Require(Resources.Load<Texture2D>("MayaPostcards"),"postcard sheet");
        Require(MayaStory.Count(TableTalk.CardsOnly)==0,"no stories in cards only");
        int count=MayaStory.Count(TableTalk.Friendly);
        Require(count==31 && MayaStory.Count(TableTalk.Flirty)==count+1,"story length");
        foreach (var choice in new[]{WindowChoice.None, WindowChoice.Lamp, WindowChoice.Sign})
        {
            p=new Career { talk=TableTalk.Flirty, memory=MayaMemory.FirstWin };
            var seen=new System.Collections.Generic.HashSet<string>();
            for (int i=0;i<=count;i++)
            {
                var m=MayaStory.Moment(p,i);
                Require(MayaStory.Shared(p)==i && seen.Add(m.key) && Resources.Load<AudioClip>("Voice/"+m.key),m.key);
                Require(m.art>=0 && m.art<=7 && (m.art!=4 || seen.Contains("storyFirst")),"spoiler "+m.key);
                if (m.key=="storyWindow") p.storyWindow=choice;
                if (m.key=="storyRedraw") Require(m.art==(choice==WindowChoice.Sign?7:6),"window illustration");
                p.storyStep++;
                p=JsonUtility.FromJson<Career>(JsonUtility.ToJson(p));
                Require(MayaStory.Moment(p,i).key==m.key && p.memory==MayaMemory.FirstWin,"replay "+m.key);
            }
            Require(seen.Contains(choice==WindowChoice.None?"storyFriday":choice==WindowChoice.Lamp?"storyLamp":"storySign"),"first student");
            p.talk=TableTalk.CardsOnly;
            Require(MayaStory.Shared(p)==0,"hide archive");
            p.talk=TableTalk.Friendly;
            Require(MayaStory.Shared(p)==count && MayaStory.Moment(p,count-1).key=="storyFriend","friendly ending");
            p.talk=TableTalk.Flirty;
            Require(MayaStory.Shared(p)==count+1 && MayaStory.Moment(p,count).key=="storyDate","coffee ending");
        }
        Debug.Log("PASS Maya story order, voices, save and resume, optional window, privacy and endings");
    }

    static void CheckNewLines()
    {
        var friendly=TableTalk.Friendly;
        var flirt=TableTalk.Flirty;
        Require(Maya.Topics(TableTalk.CardsOnly).Length==0,"quiet topics");
        foreach (var style in new[]{friendly,flirt})
        {
            var topics=Maya.Topics(style);
            Require(topics.Any(t=>t.next=="mayaSand") && topics.Any(t=>t.next=="mayaPostcards"),"new topics");
            Require(topics.Any(t=>t.next=="mayaTell")==(style==flirt),"tell requires flirting");
            Require(Maya.Replies(style,"mayaPostcards").Any(r=>r.next=="mayaWriting"),"postcard recipient");
            Require(Maya.Replies(style,"mayaLastLine").Length==(style==flirt ? 2 : 1),"choose a last line");
            foreach (var line in new[]{"mayaPostcards","mayaWriting"})
            {
                var replies=Maya.Replies(style,line);
                Require(replies.Any(r=>r.next=="mayaLastLine") &&
                        replies.Any(r=>r.next=="mayaHeart")==(style==flirt),"postcard branches");
            }
        }
        Require(Maya.Replies(flirt,"mayaHeart").Single().next=="mayaSpade" &&
                Maya.Replies(flirt,"mayaCoffee").Single().next=="mayaCoffees" &&
                Maya.Replies(friendly,"mayaHeart").Length==0,"private callbacks");
        foreach (var key in "mayaSand mayaPostcards mayaWriting mayaLastLine mayaHeart mayaSpade mayaCoffees mayaApology mayaPodium mayaBreath".Split(' '))
            Require(Resources.Load<AudioClip>("Voice/"+key),key);

        var p=new Career { wins=4 };
        var h=Round.Practice();
        h.winners=1;
        h.seats[0].payout=h.Pot;
        h.seats[0].score=Poker.Score(new[]{0,13,12,11,5});
        h.seats[1].score=Poker.Score(new[]{26,39,25,24,17});
        Require(Maya.Moment(p,h,false)=="mayaApology","seven beats six");
        h.seats[0].score=Poker.Score(new[]{0,13,12,11,6});
        Require(Maya.Moment(p,h,false)!="mayaApology","eight is not a low kicker");
        p.duelMode=true;
        var d=p.Match(0);
        d.you=3; d.dealer=2;
        Require(Maya.Moment(p,h,false)=="mayaPodium","3-2 win");
        d.you=2; d.dealer=3;
        h.seats[0].payout=0;
        h.seats[1].payout=h.Pot;
        h.seats[1].cards=new[]{7,20,4,5,33};
        h.seats[1].score=Poker.Score(h.seats[1].cards);
        h.seats[0].score=Poker.Score(new[]{11,24,1,30,41});
        h.deck=new[]{12}; h.cursor=0;
        Require(Maya.Moment(p,h,false)=="mayaBreath","2-3 on last card");
        p.talk=TableTalk.CardsOnly;
        Require(Maya.Moment(p,h,false)==null,"silent decider");
        p.talk=friendly;
        h.deck=new[]{46};
        Require(Maya.Moment(p,h,false)=="mayaKind","last card could not change the outcome");
        Debug.Log("PASS Maya ten clips, topic choices, coffee, postcards, low kicker and deciding card");
    }

    static void CheckConversation()
    {
        Require(Maya.Opening(TableTalk.CardsOnly)==null &&
                Maya.Replies(TableTalk.CardsOnly,"mayaVegas").Length==0,"no chat in cards only");
        Require(Maya.Opening(TableTalk.Friendly)=="mayaVegas" &&
                Maya.Replies(TableTalk.Friendly,"mayaTell").Length==0,"friendly story");
        foreach (var style in new[]{TableTalk.Friendly, TableTalk.Flirty})
            CheckStory(style,"mayaVegas","mayaQueen","mayaShow","mayaSaved","mayaCoffee");
        Require(Maya.Opening(TableTalk.Flirty)=="mayaTell","opt-in story");
        CheckStory(TableTalk.Flirty,"mayaTell","mayaBlush","mayaSecret","mayaQuietSmile","mayaListen");

        var p=new Career { talk=TableTalk.Flirty, hands=2 };
        var r=Round.Practice();
        Require(Maya.Greeting(p)=="mayaGrin" && Maya.Comment(p,r,null,0,2)=="mayaCompany","playful return");
        Require(Maya.Comment(p,r,null,4,2)=="mayaDraw" && Maya.Comment(p,r,null,5,2)=="mayaFive","hold priority");
        r.held=10;
        r.Draw(new System.Random(5));
        p.wins=4;
        Require(Maya.Moment(p,r,false)=="mayaRooting","playful win");
        r.winners=2;
        r.seats[0].payout=r.seats[1].payout=25;
        r.seats[1].score=r.seats[0].score;
        var tied=new Showdown(r);
        Require(Maya.Comment(p,r,tied,0,0)=="mayaTie" && Maya.Comment(p,r,tied,0,1)=="mayaSplit","shared pot");
        p.talk=TableTalk.Friendly;
        Require(Maya.Comment(p,r,tied,0,0)=="mayaSplit" && Maya.Greeting(p)=="welcome","return to friendly");
        Debug.Log("PASS Maya conversations, voice clips, style boundaries and table comments");
    }

    public static void Run()
    {
        CheckConversation();
        CheckNewLines();
        CheckPostcards();
        var p=JsonUtility.FromJson<Career>("{\"players\":1,\"chips\":800}");
        Require(p.talk==TableTalk.Friendly && Maya.Greeting(p)=="mayaHello","legacy friendly");
        Round r=Round.Practice();
        Require(Maya.Hint(r.seats[0].score)=="mayaPair" &&
                Maya.Hint(2<<20)=="mayaTwo" && Maya.Hint(3<<20)=="mayaTrips","strategy");
        Require(Maya.Comment(p,r,null,0,0)=="mayaBold","friendly intro");
        p.talk=TableTalk.Flirty;
        Require(Maya.Comment(p,r,null,0,0)=="mayaCharm","opt in");
        r.held=10;
        r.Draw(new System.Random(5));
        p.wins=1;
        Maya.Remember(p,true);
        Require(Maya.Moment(p,r,true)=="mayaFirst" && Maya.Greeting(p)=="mayaReturn","first win");
        p.duelMode=true;
        var d=p.Match(0);
        d.dealer=2; d.you=3; d.rallied=true;
        Maya.Remember(p,true);
        Require(Maya.Moment(p,r,true)=="mayaSpeech","comeback");
        Require(Maya.Comment(p,r,new Showdown(r),0,0)=="mayaPodium","speech after a comeback");
        p=JsonUtility.FromJson<Career>(JsonUtility.ToJson(p));
        Require(p.talk==TableTalk.Flirty && Maya.Greeting(p)=="mayaRally","saved comeback");
        d=p.Match(0);
        d.rallied=false;
        d.dealer=0;
        Maya.Remember(p,true);
        Require(Maya.Moment(p,r,true)=="mayaSweep" && Maya.Greeting(p)=="mayaDuel","sweep");
        d.dealer=3; d.you=2;
        r.seats[0].payout=0;
        r.seats[1].payout=50;
        Maya.Remember(p,false);
        Require(Maya.Moment(p,r,false)=="mayaKind" && Maya.Greeting(p)=="mayaClose","close loss");
        p.talk=TableTalk.CardsOnly;
        Maya.Remember(p,false);
        Require(p.memory==MayaMemory.None && Maya.Greeting(p)==null && Maya.Moment(p,r,true)==null &&
                Maya.Comment(p,r,null,0,0)==null,"cards only");
        p.talk=TableTalk.Friendly;
        r.seats[0].score=Poker.Score(new[]{11,24,0,4,6});
        r.seats[1].score=Poker.Score(new[]{37,50,12,17,19});
        Require(Maya.Comment(p,r,new Showdown(r),0,0)=="mayaKicker","kicker");
        Require(Maya.Comment(p,r,new Showdown(r),0,1)=="mayaBold","respectful loss");
        r.winners=2;
        Require(Maya.Moment(p,r,true)==null,"split pot");
        Debug.Log("PASS Maya preferences, legacy save, first win, comeback, sweep, close loss, respect and hints");
    }
}
