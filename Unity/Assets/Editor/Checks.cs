using System;
using System.Linq;
using Dealer;
using UnityEngine;
using Random = System.Random;

public static class Checks
{
    static void CheckDealer()
    {
        var library = JsonUtility.FromJson<SpeechLibrary>(Resources.Load<TextAsset>("SpeechTiming").text);
        var clips = Resources.LoadAll<AudioClip>("Voice");
        var phrase=new SpeechTrack{frames=new int[80]};
        phrase.frames[20]=phrase.frames[26]=phrase.frames[46]=32<<24;
        Require(Math.Abs(phrase.PhraseBreak()-.72f)<.001f,"Speech pause ignores padding and short closures");
        phrase.frames[46]=0;
        Require(phrase.PhraseBreak()<0,"No pause in a single phrase");
        Require(library.tracks.Length == clips.Length, "Dealer speech coverage");
        foreach (var clip in clips)
        {
            var t = library.tracks.Single(track => track.clip == clip.name);
            Require(Math.Abs((t.frames.Length-1)/50f-clip.length)<.03f, "Timing "+clip.name);
            Require(t.frames.All(v=>v>=0 && v<(1<<30)) && t.frames.Any(v=>(v&63)>5),"Articulation "+clip.name);
            for(int i=0;i<t.frames.Length-1;i++)
            {
                var sample=t.Sample(i*.02f,out float power);
                Require(Math.Abs(sample.x*63-(t.frames[i]&63))<.01f && power>=0 && power<=1,"Lip sync "+clip.name);
            }
            Require(t.Sample(clip.length+.1f,out _) == Vector4.zero, "Rest pose "+clip.name);
        }
        for(int i=0;i<5;i++)
        {
            float at=DealerActor.ReleaseTime(i);
            Require(DealerActor.WristPulse(at)==1, "Card release "+i);
            Require(DealerActor.WristPulse(at-.065f)==0 && DealerActor.WristPulse(at+.101f)==0, "Wrist recovery "+i);
        }
        var mesh = JsonUtility.FromJson<HostMesh>(Resources.Load<TextAsset>("HostMesh").text);
        Require(mesh.indices.Length%3==0 && mesh.indices.All(i=>i>=0 && i<mesh.vertices.Length/3), "Dealer mesh");
        Require(PokerApp.Venues.Distinct().Count()==Career.Cities.Length,"Unique room per city");
        foreach (var asset in PokerApp.Venues.Concat(new[]{"Host","HostPoses","DealerHands","DealerQueen","Guests"}))
            Require(Resources.Load<Texture2D>(asset),asset);
        Require(Resources.Load<Shader>("DealerSkin") && Resources.Load<Shader>("LivingRoom"),"Character and room shaders");
        Require(ChipFlight.Bounce(0)==0 && ChipFlight.Bounce(1)==0 && ChipFlight.Bounce(.35f)>ChipFlight.Bounce(.81f)
            && ChipFlight.Bounce(.81f)>ChipFlight.Bounce(.96f),"Damped impacts");
        Require(Resources.Load<Shader>("DealerComposite"),"Composited dealer");
        var character=DealerModel.Geometry;
        var motions=TableCapture.Clips;
        Require(motions.Length==4 && character.vertexCount>45000,"Full figure and four motion clips");
        foreach(var clip in motions)
        {
            Require(clip.frames>=80,"Capture duration");
            for(int channel=0;channel<10;channel++)
            {
                float travel=0;
                var previous=clip.At(channel,0);
                for(int i=1;i<=clip.frames;i++)
                {
                    var current=clip.At(channel,i/30f);
                    var step=(current-previous).magnitude;
                    Require(step<10,"Capture discontinuity");
                    travel+=step;
                    previous=current;
                }
                Require(travel>.1f && (previous-clip.At(channel,0)).sqrMagnitude<.00001f,"Motion loop");
            }
        }
        Debug.Log("PASS four retargeted motion clips, ten channels each, finite looping samples");
        Require(DealerModel.Rest.Length==Enum.GetValues(typeof(DealerModel.Joint)).Length,"Rig definition");
        for(int i=1;i<DealerModel.Rest.Length;i++)
            Require(DealerModel.Parents[i]>=0 && DealerModel.Parents[i]<i, "Bone hierarchy");
        foreach(int i in new[]{(int)DealerModel.Joint.ShoulderR,(int)DealerModel.Joint.ShoulderL})
        {
            var points=DealerModel.Rest;
            float upper=Vector3.Distance(points[i+1],points[i]);
            float lower=Vector3.Distance(points[i+2],points[i+1]);
            for(int k=-24;k<=24;k++)
            {
                var wrist=points[i+2]+new Vector3(k*.0013f,.021f,-.012f);
                var shoulder=points[i]+Vector3.right*k*.00031f;
                var e=DealerActor.SolveElbow(shoulder,wrist,points[i+1],upper,lower);
                Require(Math.Abs(Vector3.Distance(e,wrist)-lower)<.00001f &&
                    Math.Abs(Vector3.Distance(e,shoulder)-upper)<.00001f,"Arm length under IK");
            }
        }
        var coarse=new DealerActor.Tracking();
        var fine=new DealerActor.Tracking();
        for(int i=0;i<12;i++) coarse.Follow(Vector3.one,9,1f/30);
        for(int i=0;i<48;i++) fine.Follow(Vector3.one,9,1f/120);
        Require((coarse.position-fine.position).magnitude<.00001f && coarse.position.x<1,"Pose damping across frame rates");
        Debug.Log("PASS arm contact geometry and pose damping at 30 and 120 Hz");
        Require(character.bindposes.Length==DealerModel.Parents.Length && character.blendShapeCount>=13 &&
            character.GetBlendShapeIndex("Inner brow lift")==11 && character.GetBlendShapeIndex("Lower lid lift")==12,
            "Character rig and expressions");
        Require(character.bounds.size.z>.35f && character.bounds.size.y>1.6f,"Volumetric figure");
        Require(character.boneWeights.All(w=>w.boneIndex0<character.bindposes.Length && w.boneIndex1<character.bindposes.Length
            && Math.Abs(w.weight0+w.weight1-1)<.001f),"Skinning weights");
        Debug.Log("PASS dealer rig "+character.vertexCount+" vertices, "+character.bindposes.Length+" joints, "+character.blendShapeCount+" expressions");
        Debug.Log("PASS dealer mesh and speech timing for "+clips.Length+" clips");
    }

    static void Require(bool ok, string test)
    {
        if (!ok) throw new Exception(test);
    }

    static void CheckLevels()
    {
        var rng = new Random(204);
        var player = new Career();
        Require(player.Level==1 && player.Progress==0 && player.LastXP==0 && player.XPTo(2)==100, "First level");
        foreach (var rank in Career.Ranks.Skip(1))
        {
            player.xp = (rank.level-1)*Career.XPPerLevel-1;
            Require(player.XPTo(rank.level)==1 && Career.Ranks[player.RankIndex].level<rank.level, "Before "+rank.title);
            player.xp++;
            Require(player.LevelXP==0 && Career.Ranks[player.RankIndex]==rank, "Reached "+rank.title);
        }
        player.xp=5000;
        Require(player.Level==51 && Career.Ranks[player.RankIndex].title=="Legend", "Levels continue");

        // Existing saves already have XP, but no breakdown. Use a fixed winning draw.
        player = new Career();
        JsonUtility.FromJsonOverwrite("{\"xp\":185}",player);
        Require(player.Level==2 && player.LastXP==0 && !player.CanPlay(2), "Old profile");
        player.Deal(0,rng);
        player.pending=Round.Practice();
        player.pending.held=10;
        player=JsonUtility.FromJson<Career>(JsonUtility.ToJson(player));
        player.Finish(rng);
        Require(player.Level==3 && player.LevelXP==15 && player.LastXP==30 && player.xp==215 &&
            player.lastHand.levelPrize==300 && player.chips==2825 && player.CanPlay(2), "Carry XP and unlock Monte Carlo");
        player=JsonUtility.FromJson<Career>(JsonUtility.ToJson(player));
        Require(player.chips==2825 && player.LastXP==30 && player.lastHand.levelPrize==300, "Saved award");
        player.Deal(0,rng).held=31;
        player.Finish(rng);
        Require(player.lastHand.levelPrize==0 && player.LastBonus==0, "No repeat level prize");

        player=new Career { xp=485, streak=2 };
        var split=player.Deal(0,rng);
        split.held=31;
        split.seats[0].cards=new[]{8,9,10,11,12};
        split.seats[1].cards=new[]{21,22,23,24,25};
        player.Finish(rng);
        Require(split.winners==2 && player.LastXP==15 && player.lastHand.won==0 && player.LevelXP==0 &&
            player.lastHand.levelPrize==600 && player.chips==3100 && player.CanPlay(3), "Split unlocks Dubai at exact XP");
        Debug.Log("PASS XP receipts, rank thresholds, level prizes, room unlocks and saved progress");
    }

    public static void Run()
    {
        var settings = JsonUtility.FromJson<Career>("{\"muted\":true,\"reduced\":true}");
        Require(!settings.vibrationOff && !new Career().vibrationOff, "Vibration defaults on for old and new profiles");
        settings.vibrationOff = true;
        settings.muted = false;
        settings = JsonUtility.FromJson<Career>(JsonUtility.ToJson(settings));
        Require(settings.vibrationOff && !settings.muted && settings.reduced, "Independent vibration setting persists");
        Debug.Log("PASS vibration defaults and saved preference");
        foreach (string code in new[] {"de","FRA","GB","CHE","NO","ISL","LI"})
            Require(AnalyticsPolicy.Resolve(code,0)==Collection.Ask,"Analytics opt-in "+code);
        foreach (string code in new[] {null,"","unknown","US","ITA","GB"})
        {
            Require(AnalyticsPolicy.Resolve(code,-1)==Collection.Off,"Analytics refusal");
            Require(AnalyticsPolicy.Resolve(code,1)==Collection.On,"Analytics permission");
        }
        Require(AnalyticsPolicy.Resolve(null,0)==Collection.Off &&
            AnalyticsPolicy.Resolve("unknown",0)==Collection.Off &&
            AnalyticsPolicy.Resolve("us",0)==Collection.On &&
            AnalyticsPolicy.Resolve("USA",0)==Collection.On,"Analytics region");
        var evening = new Career();
        var eight = new DateTime(2026,12,31,20,0,0);
        Require(evening.CollectEvening(eight.AddSeconds(-1))==0, "No retroactive evening on install");
        Require(evening.CollectEvening(eight)==100 && evening.CollectEvening(eight)==0, "8 PM once");
        evening.Deal(0,new Random(7)).held=10;
        evening=JsonUtility.FromJson<Career>(JsonUtility.ToJson(evening));
        Require(evening.CollectEvening(eight.AddHours(12))==0 && evening.CollectEvening(eight.AddDays(-1))==0, "Midnight and rollback");
        Require(evening.CollectEvening(eight.AddDays(1))==100 && evening.pending.held==10 && evening.chips==2675, "Resume with evening gift");
        Require(evening.CollectEvening(eight.AddDays(6).AddHours(4))==100 && evening.chips==2775 && evening.giftDay==0, "Missed days do not stack");
        Require(new Career().CollectEvening(eight)==100, "First launch after 8 PM");
        Debug.Log("PASS evening gift boundaries, save and resume");
        var ads = new Career { hands = 4 };
        Require(!PokerApp.AllowBreak(ads, 0, 300000), "Four hands even after five minutes");
        ads.hands++;
        Require(!PokerApp.AllowBreak(ads, 0, 119999) && PokerApp.AllowBreak(ads, 0, 120000), "First break");
        ads.hands = 9;
        Require(!PokerApp.AllowBreak(ads, 5, 300000), "Four new hands after dismissal");
        ads.hands++;
        Require(!PokerApp.AllowBreak(ads, 5, 119999) && PokerApp.AllowBreak(ads, 5, 120000), "Repeat break");
        ads.duelMode = true;
        ads.Match(0).you = ads.Match(0).dealer = 2;
        Require(!PokerApp.AllowBreak(ads, 5, 150000), "No mid-duel break");
        ads.Match(0).dealer++;
        Require(PokerApp.AllowBreak(ads, 5, 150000) && !PokerApp.AllowBreak(ads, 5, 100000)
            && !PokerApp.AllowBreak(ads, 6, 150000), "Both thresholds at duel end");
        ads.inHand = true;
        Require(!PokerApp.AllowBreak(ads, 5, 150000), "No active hand break");
        Debug.Log("PASS five hands, 120 seconds, repeat interval and duel boundaries");
        CheckDealer();
        CheckLevels();
        DuelChecks.Run();
        FirstUpdateChecks.Run();
        MayaChecks.Run();
        BonusChecks.Run();
        var lesson = Round.Practice();
        Require(lesson.deck.Distinct().Count()==52 && lesson.Pot==50, "Practice deck");
        Require(Showdown.Describe(lesson.seats[0].score)=="Pair of Kings", "Practice pair");
        Require(Showdown.Describe(Poker.Score(new[]{4,17,0,1,2}))=="Pair of 6s", "Numeric pair label");
        lesson.held = Poker.Strategy(lesson.seats[0].cards);
        Require(lesson.held==10, "Practice hold both kings");
        lesson.Draw(new Random(0));
        var practiceResult = new Showdown(lesson);
        Require(lesson.seats[0].payout==50 && practiceResult.Reason=="Three Kings beat Pair of 9s", "Practice win");
        Require(practiceResult.Highlights(lesson.seats[0]) == 14 &&
                practiceResult.Highlights(lesson.seats[1]) == 5, "Show both made hands");
        Require(practiceResult.Voice.SequenceEqual(new[]{"you","beats3","hand1"}), "Announce three of a kind");
        Require(practiceResult.FullLine=="you31", "Continuous practice announcement");
        var kicker = new Round(1,25,new Random(1)){winners=1};
        kicker.seats[0].cards = new[]{0,13,12,11,5};
        kicker.seats[1].cards = new[]{26,39,25,24,19};
        foreach (var seat in kicker.seats) seat.score = Poker.Score(seat.cards);
        kicker.seats[1].payout = kicker.Pot;
        var decision = new Showdown(kicker);
        Require(decision.Reason=="8 kicker beats 7 kicker" &&
                decision.Voice.SequenceEqual(new[]{"dealer","kicker","rankBeats8","rank7"}) &&
                kicker.seats.All(s=>decision.Highlights(s)==19), "Last kicker on both hands");
        var table = new Round(2,25,new Random(2)){winners=1};
        table.seats[0].cards = new[]{1,12,10,16,6};
        table.seats[1].cards = new[]{11,24,9,22,4};
        table.seats[2].cards = new[]{37,50,5,18,0};
        foreach (var seat in table.seats) seat.score = Poker.Score(seat.cards);
        table.seats[1].payout = table.Pot;
        var bot = new Showdown(table);
        Require(bot.Voice.SequenceEqual(new[]{"mia","pairBeats11","pair7"}) &&
                bot.Highlights(table.seats[0])==2 && bot.Highlights(table.seats[2])==15,
                "Bot wins on lower pair against closest opponent");
        for (int i=1;i<=5;i++)
            Require(Resources.Load<AudioClip>("Voice/lesson"+i), "Practice voice "+i);
        Require(Resources.Load<Texture2D>("Icons/point"), "Practice pointer");
        int[] counts = new int[10], hand = new int[5];
        for (hand[0] = 0; hand[0] < 48; hand[0]++)
        for (hand[1] = hand[0]+1; hand[1] < 49; hand[1]++)
        for (hand[2] = hand[1]+1; hand[2] < 50; hand[2]++)
        for (hand[3] = hand[2]+1; hand[3] < 51; hand[3]++)
        for (hand[4] = hand[3]+1; hand[4] < 52; hand[4]++)
            counts[Poker.Category(Poker.Score(hand))]++;
        Require(counts.SequenceEqual(new[]{1302540,1098240,123552,54912,10200,5108,3744,624,36,4}), "Category counts");
        Require(Poker.Score(new[]{12,0,1,2,16}) < Poker.Score(new[]{0,1,2,3,17}), "Wheel");
        Require(Poker.Score(new[]{0,13,1,2,12}) > Poker.Score(new[]{0,13,1,2,11}), "Kicker");
        Require(Poker.Score(new[]{0,13,1,14,25}) < Poker.Score(new[]{0,13,2,15,3}), "Two pair");
        var rng = new Random(935);
        var cues = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 12000; i++)
        {
            var r = new Round(1 + i%3, 25, rng) { held = i%32 };
            int[] before = (int[])r.seats[0].cards.Clone();
            r.Draw(rng);
            Require(r.deck.Distinct().Count() == 52 && r.cursor <= 40, "Shuffle");
            Require(r.seats.SelectMany(s=>s.cards).Distinct().Count() == r.seats.Length * 5, "Duplicate card");
            for (int j = 0; j < 5; j++)
                Require((before[j] == r.seats[0].cards[j]) == ((r.held & (1<<j)) != 0), "Hold");
            Require(r.seats.Sum(s=>s.payout) == r.Pot, "Pot");
            Require(r.seats.All(s=>(s.score == r.seats.Max(x=>x.score)) == (s.payout > 0)), "Winner");
            var result = new Showdown(r);
            cues.UnionWith(result.Voice);
            if (result.FullLine!=null) cues.Add(result.FullLine);
            Require(r.seats.All(s=>result.Highlights(s)>0), "Missing hand highlights");
        }
        foreach (string cue in cues)
            Require(Resources.Load<AudioClip>("Voice/Result/"+cue), "Missing announcement "+cue);
        var split = new Round(2,25,rng){held=31};
        split.seats[0].cards = new[]{8,9,10,11,12};
        split.seats[1].cards = new[]{21,22,23,24,25};
        split.seats[2].cards = new[]{26,27,28,29,30};
        split.Draw(rng);
        Require(split.winners == 2 && split.seats[0].payout + split.seats[1].payout == 75, "Split");
        var tie = new Showdown(split);
        Require(tie.Voice.SequenceEqual(new[]{"tie3","same"}) && tie.Title=="You + Mia split the pot" &&
                split.seats.All(s=>tie.Highlights(s)==31), "Named winners and five-card highlights");
        var p = new Career();
        for (int day=1; day<=8; day++)
        {
            p.Tick(day);
            Require(p.Claim(-1) == Career.Gifts[(day-1)%7] && p.Claim(-1) == 0, "Daily");
        }
        p.Tick(10);
        Require(p.Claim(-1) == 150, "Reset");
        p.today = new[]{5,2,1};
        Require(p.Claim(0)+p.Claim(2)+p.Claim(1) == 700 && p.Claim(0) == 0, "Missions");
        p.Tick(11);
        Require(p.Claim(0) == 0 && p.claims == 0, "Rollover");
        Require(p.Deal(2,rng) == null, "Lock");
        p.fourColors=true;
        p.chips = 25;
        p.Deal(0,rng).held = 31;
        p = JsonUtility.FromJson<Career>(JsonUtility.ToJson(p));
        Require(p.fourColors && !p.Refill() && p.Deal(0,rng) == null && p.pending.held == 31, "Resume");
        p.Finish(rng);
        Require(p.hands == 1 && p.xp >= 10 && !p.inHand, "Settlement");
        p.chips = 0;
        Require(p.Refill() && !p.Refill() && p.chips == 500, "Refill");
        Debug.Log("PASS practice, all 2598960 hands, 12000 rounds, splits, save, economy and daily checks");
    }
}
