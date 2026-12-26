using System;
using System.Globalization;

namespace Dealer
{
    [Serializable]
    public sealed class HandRecord
    {
        public const int Limit = 20;
        public Round hand;
        public long utcSeconds;
        public bool duel;
        public int number, city, xp, bonus;
        public int Net => hand.seats[0].payout - hand.stake + bonus;
        // The deck is never reordered after dealing. Its first five cards
        // record the original player hand even after the replacements.
        public int[] Opening
        {
            get
            {
                var cards = new int[5];
                Array.Copy(hand.deck,cards,5);
                return cards;
            }
        }
    }

    // This five-hand match owns its shuffle and never calls Career.Deal or Finish.
    [Serializable]
    public sealed class DailyRun
    {
        public const int Count = 5;
        public int played, held, wonMask, tiedMask;
        public bool showingResult;
        public bool Complete => played == Count;
        public int Index => showingResult ? played - 1 : played;
        public int Wins
        {
            get
            {
                int total = 0;
                for (int i=0;i<played;i++) if (Won(i)) total++;
                return total;
            }
        }
        public bool Won(int i) => (wonMask & (1<<i)) != 0;
        public bool Tied(int i) => (tiedMask & (1<<i)) != 0;

        public static string DayLabel(int day) => new DateTime(2000,1,1).AddDays(day)
            .ToString("MMM d, yyyy",CultureInfo.InvariantCulture);

        // Alternate a pair, a high-card decision, a four-card draw,
        // two pair or better, and an unrestricted final deal.
        public static Round Deal(int day, int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            var rng = new Random(unchecked(day*7919 + index*101));
            for (int attempt=0;;attempt++)
            {
                var hand = new Round(1,1,rng);
                var hero = hand.seats[0];
                int rank = Poker.Category(hero.score);
                if (attempt == 512 || index==4 || index==0 && rank==1 ||
                    index==1 && rank==0 || index==3 && rank>=2) return hand;
                if (index==2 && rank==0)
                {
                    int replace = 31 ^ Poker.Strategy(hero.cards);
                    if (replace!=0 && (replace & (replace-1))==0) return hand;
                }
            }
        }

        public Round Current(int day)
        {
            if (Complete && !showingResult) return null;
            var hand=Deal(day,Index);
            hand.held=held;
            if (showingResult) hand.Draw(new Random(day+Index));
            return hand;
        }

        public Round Submit(int day)
        {
            if (Complete || showingResult) return null;
            var hand=Current(day);
            hand.Draw(new Random(day+Index));
            if (hand.winners>1) tiedMask |= 1<<played;
            else if (hand.seats[0].payout>0) wonMask |= 1<<played;
            played++;
            showingResult=true;
            return hand;
        }

        public void Advance()
        {
            if (!showingResult) return;
            showingResult=false;
            held=0;
        }

        // The card's QR encodes the same public campaign. No per-player identifiers.
        public const string DownloadUrl = "https://play.google.com/store/apps/details?id=com.micorlov.pokervsdealer&referrer=utm_source%3Dfriend%26utm_medium%3Dreferral%26utm_campaign%3Dmaya_daily";
        public string Challenge => Wins==Count ? "Can you match my score?" : "Can you beat my score?";
        public string InviteLine => !Complete ? null : Wins==Count ? "mayaPerfectInvite" : "mayaInvite";

        public string ShareText(int day)
        {
            if (!Complete) return "";
            return "I scored "+Wins+"/"+Count+" against Maya! "+Challenge+
                "\nDownload "+UnityEngine.Application.productName+" and open Daily for the "+DayLabel(day)+" UTC challenge."+
                "\n"+DownloadUrl;
        }
    }
}
