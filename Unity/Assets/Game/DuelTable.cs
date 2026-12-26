using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        void Scoreboard(Transform felt, float y)
        {
            var match = player.Match(player.room);
            bool won = match.you == 3;
            string accent = won ? Gold : Mint;
            string status = won ? "DUEL WON" : match.Finished ? "DEALER WINS" :
                match.Decider ? "DECIDER" : match.you == 2 || match.dealer == 2 ? "MATCH POINT" : "FIRST TO 3";
            var frame = Box(felt,42,y-18,636,144,won?"FFEC9B":"6288A6",26,won?"B26C18":"183552").transform;
            Box(frame,2,2,632,140,"122743",24,"071325");
            Box(frame,192,23,2,98,Line);
            Box(frame,442,23,2,98,Line);
            Side(0,"YOU",match.you,Mint);
            Side(444,"DEALER",match.dealer,"FF9E90");
            Icon(frame,won?"trophy":"diamond",301,17,34,Gold);
            Shine(frame,status,199,54,238,44,27,accent);
            Label(frame,match.Finished ? "Titles here   "+match.titles :
                match.Decider ? "Tied at 2 – 2" : match.you==2 ? "You lead" :
                match.dealer==2 ? "Dealer leads" : "Ties don’t count",199,97,238,34,20,Muted);

            void Side(float x,string name,int score,string color)
            {
                Label(frame,name,x+4,13,184,41,22,color,MiddleCenter,bold);
                Label(frame,score.ToString(),x+4,44,184,57,46,White,MiddleCenter,bold);
                for (int i=0;i<3;i++)
                    Box(frame,x+39+i*40,110,34,10,i<score?color:"314965",5);
            }
        }
    }
}
