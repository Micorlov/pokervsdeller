using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        View mayaOrigin;
        string previewLine;
        string chatLine, lastReply;
        bool shoeJokePending, showTopics;
        static string StyleName(TableTalk style) =>
            style == TableTalk.CardsOnly ? "Just the cards" : style == TableTalk.Flirty ? "Light flirting" : "Friendly rivalry";
        static string StyleLine(TableTalk style) =>
            style == TableTalk.CardsOnly ? "mayaQuiet" : style == TableTalk.Flirty ? "mayaFlirt" : "mayaBold";

        void MeetMaya()
        {
            mayaOrigin=view;
            chatLine=lastReply=null;
            previewLine = StyleLine(player.talk);
            Open(View.MayaProfile);
            Speak(previewLine,true);
        }

        void ChooseStyle(TableTalk style)
        {
            StopAnnouncement();
            player.talk=style;
            if (style==TableTalk.CardsOnly) shoeJokePending=false;
            previewLine=StyleLine(style);
            Save();
            Redraw();
            Speak(previewLine,true);
        }

        void WelcomeBack()
        {
            string greeting = Maya.Greeting(player);
            if (greeting == null) return;
            Speak(greeting,true);
            if (player.memory != MayaMemory.None && bubble)
            {
                player.memory=MayaMemory.None;
                Save();
            }
        }

        void ChatWithMaya(string line, string reply=null)
        {
            StopAnnouncement();
            chatLine=line;
            lastReply=reply;
            showTopics=false;
            if (line=="mayaQueen") shoeJokePending=true;
            Redraw();
            if (line!=null) Speak(line,true);
        }

        void MayaConversation(float y)
        {
            if (lastReply!=null)
            {
                Label(page,"YOU",32,y+15,650,40,21,Mint,MiddleLeft,bold);
                Label(page,lastReply,32,y+54,650,54,27,White,MiddleLeft);
                y+=124;
            }
            var replies=Maya.Replies(player.talk,chatLine);
            bool topics=showTopics || replies.Length==0;
            if (replies.Length>0)
            {
                var toggle=Box(page,503,12,193,72,Navy,24);
                Label(toggle.transform,topics ? "Replies" : "Topics",0,0,193,72,25,Mint,MiddleCenter,bold);
                Tap(toggle,()=>{ showTopics=!showTopics; Redraw(); });
            }
            Label(page,topics ? "Ask Maya" : "Your reply",32,y+14,650,62,32,Gold,MiddleLeft,bold);
            y+=96;
            if (topics)
            {
                var choices=Maya.Topics(player.talk);
                for (int i=0;i<choices.Length;i++)
                {
                    var choice=choices[i];
                    bool single=i%2==0 && i==choices.Length-1;
                    ActionButton(choice.text,24+344*(i%2),y+118*(i/2),single ? 672 : 328,100,
                        ()=>ChatWithMaya(choice.next,choice.text),false);
                }
            }
            else foreach (var reply in replies)
            {
                ActionButton(reply.text,24,y,672,100,()=>ChatWithMaya(reply.next,reply.text),false);
                y+=118;
            }
            ActionButton("Back to profile",24,H-128,672,96,Back);
        }

        void MayaProfile()
        {
            IconButton("chevron-left",20,10,Back);
            Label(page,"Maya",118,6,300,80,40,White,MiddleLeft,bold);
            bool chatting=chatLine!=null;
            if (!chatting && MayaStory.Shared(player)>0)
            {
                var story=Box(page,358,11,338,74,Navy,21);
                PostcardArt(story.transform,0,10,7,90,60);
                Label(story.transform,"Maya's story  ›",106,0,221,74,25,Gold,MiddleCenter,bold);
                Tap(story,ResumeStory);
            }
            string line=chatLine ?? previewLine;
            float h=(chatting ? 440 : 326)+extra*.4f;
            MayaPortrait(line,chatting ? "MAYA" : "AT YOUR TABLE",h,chatting);
            float y=100+h;
            if (chatting)
            {
                MayaConversation(y);
                return;
            }
            MayaSettings(y);
        }

        void MayaPortrait(string line,string heading,float h,bool longQuote)
        {
            var stage=HostStage(h,false);
            Tap(stage,()=>{ StopAnnouncement(); Speak(line,true); });
            Box(page,0,95,W,3,Gold,0,"926835");
            Box(page,0,96,434,h,"07142600",0,"071426FA").horizontal=true;
            Label(page,heading,32,96+h*.18f,342,52,21,Gold,MiddleLeft,bold);
            var quote=Label(page,Lines[line],32,96+h*.18f+55,310,longQuote ? 244 : 155,30,White,UpperLeft,bold);
            quote.fontSize=30;
            quote.horizontalOverflow=HorizontalWrapMode.Wrap;
            quote.verticalOverflow=VerticalWrapMode.Truncate;
            quote.resizeTextForBestFit=true;
            quote.resizeTextMinSize=22;
            quote.resizeTextMaxSize=30;
            Box(page,0,96+h-50,W,50,"07122000",0,Ink);
        }

        void MayaSettings(float y)
        {
            Label(page,"How should we play?",30,y,660,68,33,White,MiddleLeft,bold);
            y+=80;
            string[] detail={
                "A friendly challenge and a little dry humor.",
                "A playful compliment now and then.",
                "Skip the small talk. Keep hints and results."
            };
            for(int i=0;i<3;i++)
            {
                TableTalk style=(TableTalk)i;
                bool on=player.talk==style;
                float height=118+extra*.08f;
                var tile=Box(page,24,y,672,height,on?Mint:Line,22);
                var body=Box(tile.transform,2,2,668,height-4,on?"143F42":Navy,20,on?"0D3035":Dark).transform;
                Label(body,StyleName(style),22,10,530,48,29,on?Mint:White,MiddleLeft,bold);
                Label(body,detail[i],22,55,618,height-65,22,on?White:Muted,MiddleLeft);
                var circle=Box(body,604,17,39,39,on?Mint:Line,20);
                if(on) Icon(circle.transform,"check",6,6,27,OnMint);
                else Box(circle.transform,3,3,33,33,Dark,17);
                Tap(tile,()=>ChooseStyle(style));
                y+=height+14;
            }
            if(player.memory!=MayaMemory.None)
            {
                string highlight=player.memory==MayaMemory.FirstWin ? "your first win" :
                    player.memory==MayaMemory.Comeback ? "your comeback from 0–2" :
                    player.memory==MayaMemory.CloseDuel ? "your close duel" : "your duel victory";
                Label(page,"Maya remembers "+highlight+".",24,y,672,56,24,Gold);
                ActionButton("Forget this moment",24,y+63,672,80,()=>{
                    player.memory=MayaMemory.None;
                    Save();
                    Redraw();
                },false);
            }
            else if (player.talk!=TableTalk.CardsOnly)
                Label(page,"Maya can remember a win for your next visit.\nSaved only on this device.",24,y,672,108,23,Muted);
            else Label(page,"Maya won’t save new memories in this mode.",24,y,672,90,23,Muted);
            string opening=Maya.Opening(player.talk);
            if (opening!=null)
                ActionButton("Chat with Maya",24,H-128,390,96,()=>ChatWithMaya(opening),false);
            float left=opening==null ? 24 : 432;
            ActionButton("Done",left,H-128,W-24-left,96,Back);
        }
    }
}
