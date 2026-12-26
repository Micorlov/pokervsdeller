using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        static readonly Dictionary<string,string> Lines = new Dictionary<string,string>
        {
            { "doubleOffer", "One more card? Beat mine and I'll double your win!" },
            { "colorCall", "Red or black? Call my card." },
            { "higherCall", "Will the next card be higher or lower?" },
            { "insideCall", "Inside or outside? You decide." },
            { "quickCall", "Let's play a quick hand of twenty-one." },
            { "diceCall", "How about a roll of the dice?" },
            { "memoryCall", "Can you remember where the pairs are?" },
            { "safeCall", "One trap. Two picks. Feeling lucky?" },
            { "aceCall", "Keep your eyes on the ace." },
            { "countCall", "Think you can count my chips?" },
            { "goldCall", "Can you stop right on gold?" },
            { "lastCall", "Who gets the last chip?" },
            { "beatMe", "Think you can beat me again?" },
            { "pickCard", "Pick a card." },
            { "doubleWin", "You got me! Double it!" },
            { "mayaInvite", "Challenge a friend. I'll deal them the same five hands." },
            { "mayaPerfectInvite", "Five for five! Challenge a friend to match that." },
            { "mayaSand", "I take my shoes off and walk home on the sand. Even when it rains." },
            { "mayaPostcards", "A photo tells you where I was. I write down what made me laugh." },
            { "mayaWriting", "Mostly to myself. My handwriting gets worse in every city." },
            { "mayaLastLine", "You get the last line. Make me laugh." },
            { "mayaApology", "I owe that little card an apology. I barely looked at it." },
            { "mayaPodium", "I had a very good speech ready. Would you mind giving it for me?" },
            { "mayaBreath", "That last card decided it. I was holding my breath, too." },
            { "mayaHeart", "Just your name. Then I drew a heart and tried to turn it into a spade." },
            { "mayaSpade", "Terrible spade. Very convincing heart." },
            { "mayaCoffees", "I was going to order two coffees. Then I realized I don't know how you take yours." },
            { "storyDoor", "I drew my dad's diner in Miami. On a napkin. I was nine." },
            { "storyCrooked", "And yes, the door really was that crooked." },
            { "storyPrint", "Dad turned it into five hundred postcards. We sold one." },
            { "storyBuyer", "Me. He charged me full price." },
            { "storyKnocks", "After closing, he'd tap the counter twice. Tell me one good thing, Maya." },
            { "storyStack", "When I left to deal in Vegas, I packed the rest." },
            { "storyStairs", "That night I dropped the deck twice, I called Dad from the stairwell." },
            { "storyBrave", "I was crying so hard, I couldn't get a word out." },
            { "storyPhone", "Then I heard two little taps on his end of the phone." },
            { "storyOvation", "So I said, Dad, I got a standing ovation on opening night." },
            { "storyWinter", "Dad died that winter. I kept writing him postcards." },
            { "storyAddress", "I mailed them to myself. I needed them to get somewhere." },
            { "storyTin", "Last week I went back to empty the diner. I found his recipe box." },
            { "storyPencil", "Behind the pancake recipe, a list. One good thing, every day." },
            { "storyFirst", "The night I called from Vegas, he'd written three words. She called me." },
            { "storyProud", "I spent years trying to impress him. He just liked hearing my voice." },
            { "storyWindow", "I'm opening the diner on Fridays to teach cards. What goes in the window?" },
            { "storyLamp", "I left your light on. My first student came straight off the night shift." },
            { "storySign", "Your sign worked. My first student had never held a deck." },
            { "storyApplause", "She dropped every single card. I stood up and applauded." },
            { "storyRedraw", "I drew the diner again. The door's still crooked." },
            { "storyFriend", "My one good thing today? I got to tell you about my dad." },
            { "storyDate", "See those two coffees in the window? I was picturing you across from me." },
            { "storyPocket", "I keep a postcard in my apron. It's older than my first deck." },
            { "storyLeft", "I'm left-handed. Dad taught me to shuffle by sitting across from me, like a mirror." },
            { "storyPancake", "My dad made pancakes shaped like hearts. Mine always looked like potatoes." },
            { "storyHabit", "I still tap twice before I do something that scares me. Even now." },
            { "storyHome", "In Vegas, I slept with the radio on. I missed the noise of the diner." },
            { "storyCover", "I told you the funny part about dropping those cards. I left something out." },
            { "storyStamp", "Every Friday, I wrote Dad one good thing from my week. Even the tiny ones." },
            { "storyRecipe", "I tried his pancake recipe this morning. Still potatoes. I ate all six." },
            { "storyFriday", "My first student came in on Friday. She was more nervous than I was." },
            { "mayaVegas", "My first night in Vegas, I dropped the whole deck. Twice." },
            { "mayaHelp", "Even the second time?" },
            { "mayaBow", "I took a bow. They applauded." },
            { "mayaQueen", "Fifty-one. I found the queen of hearts in my shoe." },
            { "mayaShow", "Finally. Someone who appreciates good theater." },
            { "mayaSaved", "You know, I could've used a friend like you that night." },
            { "mayaCoffee", "Coffee? Deal. I know a place that does midnight pancakes." },
            { "mayaTell", "Want to know my tell?" },
            { "mayaCaught", "You noticed? I start smiling before you even sit down." },
            { "mayaTrade", "I smile when I like someone. What gives you away?" },
            { "mayaQuietSmile", "Then let's sit here a minute. I like the quiet with you." },
            { "mayaListen", "Good. I like a story with a few detours." },
            { "mayaBlush", "Well, there goes my plan to play it cool." },
            { "mayaSecret", "Our little secret, then. Just us." },
            { "mayaHearts", "I checked my shoes. All fifty-two are here." },
            { "mayaGrin", "I practiced my poker face. Then you showed up." },
            { "mayaTie", "We make a pretty good pair, you and I." },
            { "mayaRooting", "You got me. I caught myself rooting for you." },
            { "mayaCompany", "You know what I like about this table? The company." },
            { "mayaHello", "I'm Maya. I deal, and I play to win." },
            { "mayaDuel", "You won our last duel. I've been practicing." },
            { "mayaRally", "I still remember that comeback. Two down, and you won." },
            { "mayaClose", "Our last duel went the distance. Good game." },
            { "mayaFirst", "Your first win at my table. Nicely done!" },
            { "mayaSpeech", "I was already writing my victory speech." },
            { "mayaSweep", "Three to nothing. I'm retiring that deck." },
            { "mayaKicker", "One little kicker. That was close." },
            { "mayaKind", "That one's mine. Good game." },
            { "mayaSplit", "Great minds think alike." },
            { "mayaFive", "All five? I admire the confidence." },
            { "mayaDraw", "One card to go. Make it count." },
            { "mayaPair", "I'd keep the pair and draw three." },
            { "mayaTwo", "Two pair. I'd change the fifth card." },
            { "mayaTrips", "Keep the three of a kind. Draw two." },
            { "mayaWarm", "That's the move I was hoping you wouldn't see." },
            { "mayaWit", "My poker face needs work." },
            { "mayaFocus", "Take your time. I'm not going anywhere." },
            { "mayaBold", "I like a little competition." },
            { "mayaFlirt", "I was hoping you'd pick me." },
            { "mayaCharm", "Careful. That smile might work on me." },
            { "mayaGlad", "There you are. You just made my day." },
            { "mayaQuiet", "Just the cards. Got it." },
            { "mayaKeep", "Good call. You kept the right cards." },
            { "mayaStreak", "Three wins in a row. What's your secret?" },
            { "mayaReturn", "Welcome back. I remember your first win here." },
            { "lastCard", "One last card." },
            { "deciding", "Two apiece. This is it." },
            { "yourPoint", "One more, and you beat me." },
            { "myPoint", "Match point. Can you stop me?" },
            { "comeback", "What a comeback!" },
            { "duelWon", "You won the duel. Well played!" },
            { "duelLost", "This duel is mine." },
            { "challenge", "First to three. You're on." },
            { "even", "We're all square." },
            { "lead", "You took the lead!" },
            { "rareHand", "Now that's a hand!" },
            { "welcome", "There you are. I saved you a seat." },
            { "return", "Back for the cards, or the company?" },
            { "deal", "Just you and me. Ready?" },
            { "deal2", "Show me that poker face." },
            { "hold", "Keeping all five? Bold." },
            { "hint", "I'll let you in on a little secret." },
            { "win", "That smile gave you away. But you still got me." },
            { "win2", "Well played, gorgeous." },
            { "win3", "You win. And yes, I'm impressed." },
            { "streak", "Is it warm in here, or are you on fire?" },
            { "lose", "Caught you looking at me." },
            { "lose2", "This one's mine, sweetheart." },
            { "lose3", "You almost had me. Almost." },
            { "split", "A perfect match. Imagine that." },
            { "bot", "Someone just stole our spotlight." },
            { "level", "Look at you, moving up in the world." },
            { "gift", "A little something, just for you." },
            { "tap", "My eyes are up here. Your cards are down there." },
        };
        AudioSource speech;
        float nextRemark;
        string lastLine = "";
        int taps;
        GameObject bubble;
        float captionUntil;
        Coroutine announcement;

        int storyCaption=-1;

        void Speak(string key, bool requested = false, int storyIndex=-1)
        {
            if (speech.isPlaying) return;
            if (!requested && (Time.unscaledTime < nextRemark || key == lastLine)) return;
            var clip=Resources.Load<AudioClip>("Voice/"+key);
            if (!clip) return;
            FinishStory();
            if (!player.quiet)
            {
                speech.clip=clip;
                speech.Play();
            }
            lastLine=key;
            storyCaption=storyIndex;
            nextRemark=Time.unscaledTime+clip.length+2;
            if (view==View.Table || view==View.Lobby)
            {
                captionUntil=Time.unscaledTime+Mathf.Max(clip.length+.15f,Lines[key].Length*.068f,2.2f);
                if (storyIndex>=0) captionUntil=Mathf.Max(captionUntil,Time.unscaledTime+7);
                Caption();
            }
        }

        // Android may resize the canvas shortly after launch when the banner loads.
        void Caption()
        {
            string text=Lines[lastLine];
            if (bubble) Destroy(bubble);
            bool lobby=view==View.Lobby;
            float width=lobby ? 380 : 226;
            bool story=storyCaption>=0;
            float height=story ? (lobby ? 198 : 258) : (lobby ? 103 : 158);
            float y=lobby ? 96+316+extra*.16f-height : 115;
            var panel=Box(page,11,y,width,height,"09132CFB",22,"152940FF");
            bubble=panel.gameObject;
            if (story)
            {
                var moment=MayaStory.Moment(player,storyCaption);
                string title=lastLine=="storyWindow" ? "Tap to choose" : moment.title;
                Label(panel.transform,title+"  ›",12,7,width-24,38,21,Gold,TextAnchor.MiddleCenter,bold);
                Tap(panel,ResumeStory);
            }
            else if (lobby) Tap(panel,MeetMaya);
            float top=story ? 44 : 4;
            var line=Label(panel.transform,text,10,top,width-20,height-top-4,22);
            line.fontSize=22;
            line.horizontalOverflow=HorizontalWrapMode.Wrap;
            line.verticalOverflow=VerticalWrapMode.Truncate;
            line.resizeTextForBestFit=true;
            line.resizeTextMinSize=16;
            line.resizeTextMaxSize=22;
            Destroy(bubble,captionUntil-Time.unscaledTime);
        }

        void TalkToMaya()
        {
            if (announcement!=null || player.talk==TableTalk.CardsOnly) return;
            // A one-off callback to the Vegas story, only on a voluntary tap before the draw.
            if (shoeJokePending && result==null && HeldCount()==0)
            {
                shoeJokePending=false;
                StopAnnouncement();
                Speak("mayaHearts",true);
                return;
            }
            string line=Maya.Comment(player,round,result,HeldCount(),taps++);
            if (line==null) return;
            if (line==lastLine) line=Maya.Comment(player,round,result,HeldCount(),taps++);
            StopAnnouncement();
            Speak(line,true);
        }

        void StopAnnouncement()
        {
            FinishStory();
            if (announcement != null) StopCoroutine(announcement);
            announcement = null;
            speech.Stop();
            captionUntil=0;
            if (bubble) Destroy(bubble);
        }

        void ReactToHand()
        {
            StopAnnouncement();
            taps=0;
            string line = Maya.Moment(player,round,followedStrategy,result);
            if (line == null) AnnounceResult();
            else Speak(line,true);
        }

        void AnnounceResult()
        {
            if (player.quiet || result == null) return;
            // A hint or a previous remark must never suppress the result.
            StopAnnouncement();
            var full = result.FullLine == null ? null : Resources.Load<AudioClip>("Voice/Result/"+result.FullLine);
            var clips = full ? new[] {full} : new AudioClip[result.Voice.Length];
            // The persistent result panel already contains the complete caption.
            for (int i=0;!full && i<clips.Length;i++)
            {
                clips[i] = Resources.Load<AudioClip>("Voice/Result/"+result.Voice[i]);
                if (!clips[i]) { Debug.LogWarning("Missing result voice "+result.Voice[i]); return; }
            }
            announcement = StartCoroutine(PlayResult(clips));
        }

        IEnumerator PlayResult(AudioClip[] clips)
        {
            foreach (var clip in clips)
            {
                speech.clip = clip;
                speech.Play();
                do { yield return null; } while (speech.isPlaying);
            }
            announcement = null;
        }

    }
}
