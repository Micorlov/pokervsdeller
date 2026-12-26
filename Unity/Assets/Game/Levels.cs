using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        View levelsOrigin;
        string LevelCounter => player.LevelXP+"/"+Career.XPPerLevel+" XP";

        void ShowLevels()
        {
            levelsOrigin=view;
            Open(View.Levels);
        }

        string Promotion()
        {
            int level=player.Level;
            string text="LEVEL "+level+"   +"+Money(player.lastHand.levelPrize)+" chips";
            int city=System.Array.IndexOf(Career.Required,level);
            if (city>=0) return text+"   •   "+Career.Cities[city]+" unlocked";
            var rank=Career.Ranks[player.RankIndex];
            return rank.level==level ? text+"   •   "+rank.title : text+"   •   Level up!";
        }

        void Levels()
        {
            IconButton("chevron-left",24,18,Back);
            Label(page,"Levels",120,14,285,82,43,White,MiddleLeft,bold);
            Label(page,Money(player.xp)+" total XP",400,14,294,82,25,Gold,MiddleRight);

            int level=player.Level, rank=player.RankIndex;
            var frame=Box(page,24,118,672,232,"BC9045",26,"365473").transform;
            var card=Box(frame,2,2,668,228,"193959",24,"0B1B32").transform;
            Art(card,7,4,5,158);
            Shine(card,level.ToString(),31,54,104,62,40);
            Shine(card,Career.Ranks[rank].title,176,14,280,60,34,White,MiddleLeft);
            Label(card,LevelCounter,460,17,180,56,23,Mint,MiddleRight);
            Meter(card,176,82,464,17,player.Progress);
            Label(card,player.XPTo(level+1)+" XP to level "+(level+1),176,106,464,50,24,White,MiddleLeft);
            Box(card,22,162,624,2,Line);
            Label(card,"Next level",28,164,262,60,24,Muted,MiddleLeft);
            var prize=Label(card,"+"+Money(Career.LevelPrize(level+1))+" chips",336,164,304,60,27,Gold,MiddleRight,bold);
            Art(card,8,570-prize.preferredWidth,162,64);

            Divider("PLAYER RANKS",362+extra*.08f,24);
            float y=416+extra*.1f;
            float row=(H-322-y)/Career.Ranks.Length;
            for (int i=0;i<Career.Ranks.Length;i++)
            {
                var step=Career.Ranks[i];
                bool current=i==rank, reached=i<=rank;
                float h=row-10;
                string ink=current?Mint:reached?Gold:Muted;
                int city=System.Array.IndexOf(Career.Required,step.level);
                if (current) Box(page,22,y-2,676,h+4,Mint,20);
                var t=Box(page,24,y,672,h,current?"113F44":Navy,18).transform;
                if (city>=0)
                {
                    City(t,city,0,0,672,h,18);
                    Box(t,0,0,672,h,current?"082F32FF":"061428FA",18,"071629A8").horizontal=true;
                }
                string range=i+1<Career.Ranks.Length ? step.level+"–"+(Career.Ranks[i+1].level-1) : step.level+"+";
                Box(t,14,h/2-23,126,46,Dark,23);
                Label(t,"LV "+range,18,h/2-23,118,46,20,ink,MiddleCenter,bold);
                if (city>=0)
                {
                    string rooms=Career.Cities[city];
                    for (int j=city+1;j<Career.Required.Length && Career.Required[j]==step.level;j++)
                        rooms+=" + "+Career.Cities[j];
                    Label(t,rooms,158,h/2,302,33,20,White,MiddleLeft);
                }
                Label(t,step.title,158,h/2-(city>=0?35:22),302,44,26,White,MiddleLeft,bold);
                if (reached) Icon(t,current?"trophy":"check",466,h/2-16,32,ink);
                Label(t,current?"Current":reached?"Earned":Money(player.XPTo(step.level))+" XP left",
                    502,0,148,h,22,ink,MiddleRight,bold);
                y+=row;
            }

            var award=player.lastHand;
            bool played=player.LastXP>0;
            var details=Box(page,24,H-304,672,278,Navy,24,"0C1F35").transform;
            Label(details,played?"Last hand":"How to earn XP",24,8,400,66,30,White,MiddleLeft,bold);
            if (played) Label(details,"+"+player.LastXP+" XP",430,8,218,66,30,Mint,MiddleRight,bold);
            Box(details,24,75,624,2,Line);
            Row(84,"Finish a hand",Career.HandXP,award.played);
            Row(132,"Win the pot outright",Career.WinXP,award.won);
            Row(180,"Make two pair or better",Career.StrongXP,award.strong);
            Label(details,award.levelPrize>0 ? Promotion() : "Earn XP in Solo, Duel and rooms with bots.",
                14,228,644,42,21,award.levelPrize>0?Gold:Muted);

            void Row(float top,string label,int points,int earned)
            {
                Label(details,label,24,top,436,46,23,White,MiddleLeft);
                if (earned>0) Icon(details,"check",466,top+8,30,Mint);
                string value=played ? earned+" / "+points : "+"+points;
                Label(details,value+" XP",506,top,142,46,23,!played?Gold:earned>0?Mint:Muted,MiddleRight);
            }
        }
    }
}
