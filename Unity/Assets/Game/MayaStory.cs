using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public enum WindowChoice { None, Lamp, Sign }

    public static class MayaStory
    {
        // Save files store the number of moments already shared. Keep their order stable.
        static readonly (string key, string title, int art)[] memories = {
            ("storyPocket", "In my apron", 0),
            ("storyDoor", "The postcard", 0),
            ("storyCrooked", "My drawing", 0),
            ("storyPrint", "That napkin", 0),
            ("storyBuyer", "Who bought one?", 0),
            ("storyLeft", "Learning cards", 0),
            ("storyPancake", "Sunday mornings", 1),
            ("storyKnocks", "Dad’s ritual", 1),
            ("storyHabit", "Two taps", 1),
            ("storyStack", "499 postcards", 1),
            ("storyHome", "Far from Miami", 1),
            ("mayaVegas", "My first shift", 2),
            ("mayaBow", "Cards everywhere", 2),
            ("storyCover", "After the applause", 2),
            ("storyStairs", "After my shift", 2),
            ("storyBrave", "Calling Dad", 2),
            ("storyPhone", "The silent call", 2),
            ("storyOvation", "One good thing", 2),
            ("storyStamp", "Letters home", 3),
            ("storyWinter", "That winter", 3),
            ("storyAddress", "Letters to Dad", 3),
            ("storyTin", "Back in Miami", 3),
            ("storyPencil", "Dad’s recipe box", 3),
            ("storyFirst", "Dad’s list", 4),
            ("storyProud", "Three words", 4),
            ("storyRecipe", "Heart pancakes", 4),
            ("storyWindow", "Friday nights", 5),
            ("storyFriday", "My first class", 5),
            ("storyApplause", "My first student", 5),
            ("storyRedraw", "A new postcard", 6),
            ("storyFriend", "Two little taps", 6),
            ("storyDate", "At the window", 6)
        };

        public static int Count(TableTalk talk) => talk==TableTalk.CardsOnly ? 0 :
            memories.Length - (talk==TableTalk.Flirty ? 0 : 1);

        public static int Shared(Career p) => Mathf.Clamp(p.storyStep,0,Count(p.talk));

        public static (string key, string title, int art) Moment(Career p,int index)
        {
            var m=memories[index];
            if (m.key=="storyFriday")
            {
                if (p.storyWindow==WindowChoice.Sign) m.key="storySign";
                if (p.storyWindow==WindowChoice.Lamp) m.key="storyLamp";
            }
            if (m.art==6 && p.storyWindow==WindowChoice.Sign) m.art=7;
            return m;
        }
    }

    public sealed partial class PokerApp
    {
        float storyDelay=5;
        bool storyReady=true;
        int postcard;
        float finishStoryAt;
        View storyOrigin;

        void MaybeShareStory()
        {
            if (!Application.isFocused) return;
            if (finishStoryAt>0 && Time.unscaledTime>=finishStoryAt) FinishStory();
            if ((view!=View.Lobby && view!=View.Table) ||
                player.storyStep>=MayaStory.Count(player.talk)) return;
            // New activity is required between memories. Never run through the story at idle.
            if (Input.GetMouseButtonDown(0)) storyReady=true;
            storyDelay-=Mathf.Min(.25f,Time.unscaledDeltaTime);
            if (!storyReady || storyDelay>0 || speech.isPlaying || announcement!=null ||
                Time.unscaledTime<nextRemark || Time.unscaledTime<captionUntil) return;
            if (view==View.Table && (!player.inHand || playingBonus || result!=null ||
                hintApplied || round.held!=0)) return;

            var moment=MayaStory.Moment(player,player.storyStep);
            Speak(moment.key,true,player.storyStep);
            if (storyCaption!=player.storyStep || !bubble) return;
            finishStoryAt=player.quiet ? captionUntil-.5f : Time.unscaledTime+speech.clip.length;
            storyReady=false;
            storyDelay=75;
        }

        // A draw, hint or navigation may cut the voice short. Retry that memory later.
        void FinishStory(bool opened=false)
        {
            if (finishStoryAt<=0) return;
            if (opened || Time.unscaledTime>=finishStoryAt-.15f)
            {
                player.storyStep++;
                Save();
            }
            else
            {
                storyDelay=20;
                storyReady=true;
            }
            finishStoryAt=0;
        }

        void PostcardArt(Transform parent,int cell,float x,float y,float w,float h)
        {
            Box(parent,x,y,w,h,"FFFFFF",6,null,"MayaPostcards",
                new Rect((cell%2)*.5f+.004f,(3-cell/2)*.25f+.003f,.492f,.244f));
        }

        void ResumeStory()
        {
            FinishStory(true);
            postcard=MayaStory.Shared(player)-1;
            if (postcard<0) return;
            storyOrigin=view;
            Open(View.Postcards);
            Speak(MayaStory.Moment(player,postcard).key,true);
        }

        void BrowseStory(int offset)
        {
            StopAnnouncement();
            postcard+=offset;
            Redraw();
            Speak(MayaStory.Moment(player,postcard).key,true);
        }

        void PickWindow(WindowChoice choice)
        {
            player.storyWindow=choice;
            Save();
            Redraw();
        }

        void Postcards()
        {
            int count=MayaStory.Shared(player);
            var m=MayaStory.Moment(player,postcard);
            IconButton("chevron-left",20,10,Back);
            Label(page,"One Good Thing",115,6,444,80,38,White,MiddleLeft,bold);
            Label(page,(postcard+1)+" / "+count,558,6,134,80,25,Muted,MiddleRight);
            float h=424+extra*.42f;
            MayaPortrait(m.key,m.title.ToUpperInvariant(),h,true);
            float y=96+h;
            bool choose=m.key=="storyWindow" && postcard==count-1;
            float height=Mathf.Min(430,(H-139-y-(choose ? 140 : 70)));
            float width=height*1.5f;
            var card=Box(page,(W-width)/2,y+5,width,height,"FFF4D8",12);
            PostcardArt(card.transform,m.art,9,9,width-18,height-18);
            Tap(card,()=>{ StopAnnouncement(); Speak(m.key,true); });
            if (choose)
            {
                ActionButton("A light at night",24,H-246,328,96,()=>PickWindow(WindowChoice.Lamp),
                    player.storyWindow==WindowChoice.Lamp);
                ActionButton("Beginners welcome",368,H-246,328,96,()=>PickWindow(WindowChoice.Sign),
                    player.storyWindow==WindowChoice.Sign);
            }
            else Label(page,player.quiet ? "MAYA’S POSTCARDS" : "Tap the postcard to hear Maya again",
                24,y+height+15,672,56,23,Muted);
            if (postcard>0) ActionButton("Earlier",24,H-126,328,96,()=>BrowseStory(-1),false);
            if (postcard<count-1) ActionButton("Later",368,H-126,328,96,()=>BrowseStory(1),false);
            else ActionButton("Done",postcard==0?24:368,H-126,postcard==0?672:328,96,Back);
        }
    }
}
