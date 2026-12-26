using System.Collections;
using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        const string PracticeKey = "dealer.practice.v1";
        const int FirstKing = 1, SecondKing = 3;
        const int Kings = (1<<FirstKing) | (1<<SecondKing);
        Round practice;
        int Lesson => practice == null ? 1 : practice.winners > 0 ? 5 :
            practice.held == 0 ? 2 : practice.held == Kings ? 4 : 3;

        static readonly string[] Instructions = {
            "Let's play a hand. It's on me.\nBest five cards take the pot. Tap Miami.",
            "See those two kings? That's a pair.\nTap one to keep it.",
            "That's it! Now tap the other king.",
            "You get one draw. Tap Draw to replace\nthe three cards you didn't hold.",
            "The pot's yours. Ready to pick a room?"
        };

        void StartPractice()
        {
            Track("tutorial_begin",("replay",PlayerPrefs.HasKey(PracticeKey)?1:0));
            Open(View.Practice);
            Narrate();
        }

        void EndPractice()
        {
            speech.Stop();
            Track(Lesson==5?"tutorial_complete":"tutorial_skip",("step",Lesson));
            practice = null;
            PlayerPrefs.SetInt(PracticeKey,1);
            PlayerPrefs.Save();
            Open(previous);
            if (view == View.Lobby && player.hands == 0) WelcomeBack();
        }

        void Narrate()
        {
            speech.Stop();
            if (player.quiet) return;
            speech.clip = Resources.Load<AudioClip>("Voice/lesson"+Lesson);
            if (speech.clip) speech.Play();
        }

        void PracticeDeal()
        {
            practice = Round.Practice();
            Redraw();
            if (player.reduced) Sound("deal");
            Narrate();
            if (!player.reduced) StartCoroutine(DealAnimation());
        }

        bool IsPracticeTarget(int index) => (Kings & ~practice.held & (1<<index)) != 0;

        void PracticeHold(int index)
        {
            if (!IsPracticeTarget(index)) return;
            practice.held |= 1 << index;
            Sound("chip");
            Redraw();
            if (!player.reduced)
            {
                heroCards[index].anchoredPosition-=Vector2.up*18;
                Lift(index,true);
            }
            actor.WatchCards((index-2)*.5f);
            Narrate();
        }

        void PracticeDraw()
        {
            speech.Stop();
            practice.Draw(new System.Random(0));
            StartCoroutine(Reveal(practice));
        }

        void PracticeHeader()
        {
            Shine(page,"FREE PRACTICE",24,5,254,54,28,Gold,MiddleLeft);
            for (int i=0;i<5;i++) Box(page,25+i*50,64,43,8,i<Lesson?Mint:Line,4);
            var voice = Box(page,352,12,184,70,Navy,24);
            Label(voice.transform,player.quiet?"Voice off":"Voice on",0,0,184,70,24);
            Tap(voice,()=>{
                player.quiet = !player.quiet;
                Save();
                Redraw();
                Narrate();
            });
            var skip = Box(page,550,12,146,70,Navy,24);
            Label(skip.transform,Lesson==5?"Done":"Skip",0,0,146,70,25,White,MiddleCenter,bold);
            Tap(skip,EndPractice);
        }

        void PracticeMessage(float center, Transform parent)
        {
            var edge = Box(parent,24,center-83,672,166,Gold,29,"B77536");
            var t = edge.transform;
            Box(t,3,3,666,160,"16234E",26,"090E28");
            Icon(t,"diamond",218,19,18,Gold);
            Icon(t,"diamond",436,19,18,Gold);
            Shine(t,"DEALER   "+Lesson+" / 5",238,6,196,43,22,Gold);
            Label(t,Instructions[Lesson-1],14,44,644,105,29);
            Tap(edge,Narrate);
        }

        void PracticeLobby()
        {
            PracticeHeader();
            float hero = 348+extra*.25f;
            var banner = HostStage(hero,false);
            Box(page,0,94,W,3,Gold);
            Box(page,0,96+hero-68,W,68,Ink+"00",0,Ink);
            Box(page,16,96+hero/2-144,364,288,"FFFFFF",0,null,"Logo");
            Tap(banner,Narrate);
            PracticeMessage(96+hero+95,page);
            float y = 744+extra*.56f;
            Divider("YOUR FIRST HAND",y-78,25);
            Box(page,21,y-3,678,172,"FFEA93",26,"A35B20");
            var miami = City(page,0,24,y,672,166,23);
            var t = miami.transform;
            Box(t,0,0,672,166,"06102A40",23,"040D24E3");
            Shine(t,"MIAMI",26,32,300,60,42,White,MiddleLeft);
            Shine(t,"Free practice",26,94,320,44,26,Gold,MiddleLeft);
            var play = Plated(t,415,36,232,94,true);
            Label(play.transform,"PLAY",0,0,232,94,34,OnMint,MiddleCenter,bold);
            Tap(miami,PracticeDeal);
            PointAt(628,y+109,PracticeDeal);
            float info = (H+y+225)/2;
            Shine(page,"How the pot works",25,info-83,670,56,32,Gold);
            Label(page,"In Miami, we each put in 25 chips.\nThat's 50 in the pot. Your balance stays\nthe same during practice.",26,info-23,668,130,27);
        }

        void PracticeActions()
        {
            if (Lesson==5)
            {
                bool resume = previous == View.Table;
                Shine(page,"Hint suggests which cards to keep.",18,H-184,598,60,24,Gold);
                ActionButton(resume?"Back to table":"Choose a room",24,H-111,672,90,EndPractice);
                PointAt(641,H-43,EndPractice,true);
                return;
            }
            if (Lesson==4)
            {
                Shine(page,"2 held    /    3 to replace",18,H-164,684,45,24,Mint);
                ActionButton("Draw 3 cards",24,H-111,672,90,PracticeDraw);
                PointAt(641,H-43,PracticeDraw,true);
                return;
            }
            int index = IsPracticeTarget(FirstKing) ? FirstKing : SecondKing;
            var center = page.InverseTransformPoint(heroCards[index].position);
            PointAt(center.x+W/2,H/2-center.y+56,()=>PracticeHold(index));
            Shine(page,Lesson==2?"Tap either king":"Keep both kings",24,H-110,672,75,33,Gold);
        }

        void PointAt(float x, float y, System.Action tap, bool fromAbove=false)
        {
            var target = Node(page,"Tap here",x,y,0,0);
            if (fromAbove) { target.localRotation = Quaternion.Euler(0,0,180); target.localScale = Vector3.one*.61f; }
            Box(target,-27,-27,54,54,"FFCB40A0",27);
            Box(target,-17,-17,34,34,"FFF9C9D0",17);
            var glove = Box(target,-33,-2,94,106,White,0,null,"Icons/point").rectTransform;
            // The palm extends beyond the button. Treat taps anywhere on it as the same action.
            Tap(Box(target,-33,-4,94,125,"00000000"),tap);
            if (!player.reduced) StartCoroutine(FloatHand(glove));
        }

        IEnumerator FloatHand(RectTransform glove)
        {
            var origin = glove.anchoredPosition;
            while (glove && glove.gameObject.activeInHierarchy)
            {
                float lift = .5f-.5f*Mathf.Cos(Time.unscaledTime*5);
                glove.anchoredPosition = origin + Vector2.down*(lift*16);
                yield return null;
            }
        }
    }
}
