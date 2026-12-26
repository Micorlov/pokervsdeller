namespace Dealer
{
    public sealed class Showdown
    {
        static readonly string[] Ranks = {"","","2","3","4","5","6","7","8","9","10","Jack","Queen","King","Ace"};
        static string Plural(int rank) => Ranks[rank] + "s";

        public static string Describe(int score)
        {
            int top = (score >> 16) & 15;
            switch (Poker.Category(score))
            {
                case 0: return Ranks[top]+" high";
                case 1: return "Pair of "+Plural(top);
                case 2: return Plural(top)+" and "+Plural((score >> 12) & 15);
                case 3: return "Three "+Plural(top);
                case 4: return Ranks[score & 15]+"-high straight";
                case 5: return Ranks[top]+"-high flush";
                case 6: return Plural(top)+" full of "+Plural(score & 15);
                case 7: return "Four "+Plural(top);
                case 8: return Ranks[score & 15]+"-high straight flush";
                default: return "Royal flush";
            }
        }

        public readonly string Title, Reason, Announcement;
        public readonly string[] Voice;
        public readonly string FullLine;
        public readonly bool Kicker;
        // For Maya's "little card" remark, use the deciding rank, not the lowest card held.
        public bool LowKicker => Kicker && ((best >> difference) & 15) <= 7;
        readonly int best, second, difference = -1;

        public static string SeatName(Round hand, int seat) =>
            seat == hand.DealerIndex ? "Dealer" : seat == 0 ? "You" : seat == 1 ? "Mia" : "Leo";

        // Use the same ordered score as settlement. Compare against the closest
        // opponent, even if a bot finishes between the player and the dealer.
        public Showdown(Round hand)
        {
            var names = new System.Collections.Generic.List<string>();
            int mask = 0;
            for (int i = 0; i < hand.seats.Length; i++)
            {
                int score = hand.seats[i].score;
                if (score > best) { second = best; best = score; }
                else if (score > second) second = score;
                if (hand.seats[i].payout == 0) continue;
                names.Add(SeatName(hand,i));
                // Stable voice IDs for You, Mia, Leo and Dealer across table sizes.
                mask |= 1 << (i == hand.DealerIndex ? 3 : i);
            }
            if (hand.winners > 1)
            {
                Title = names.Count == 4 ? "Everyone splits the pot" : string.Join(" + ", names) + " split the pot";
                Announcement = Title;
                Reason = Describe(best) + "   /   All ranks match";
                Voice = new[] { "tie"+mask, "same" };
                return;
            }

            Title = names[0]=="You" ? "You win!" : names[0]+" wins";
            Announcement = names[0]=="Dealer" ? "I win this one." : Title;
            string winner = names[0].ToLowerInvariant();
            int category = Poker.Category(best);
            bool plural = category == 2 || category == 3 || category == 6 || category == 7;
            Reason = Describe(best) + (plural ? " beat " : " beats ") + Describe(second);
            if (category != Poker.Category(second))
            {
                int runnerUp = Poker.Category(second);
                Voice = new[] { winner, "beats"+category, "hand"+runnerUp };
                // These outcomes have a continuous recording in addition to individual cues.
                if ((winner=="you" || winner=="dealer") &&
                    (category<=2 || (category==3 && runnerUp>=1)))
                    FullLine = winner + category + runnerUp;
                return;
            }

            // Each significant rank occupies one nibble, most important first.
            difference = 16;
            while (difference > 0 && (best >> difference) == (second >> difference)) difference -= 4;
            int a = (best >> difference) & 15, b = (second >> difference) & 15;
            Kicker = (category == 1 || category == 3 || category == 7) && difference < 16
                || category == 2 && difference == 0;
            if (Kicker)
            {
                Reason = Ranks[a]+" kicker beats "+Ranks[b]+" kicker";
                Voice = new[] { winner, "kicker", "rankBeats"+a, "rank"+b };
            }
            else if (category == 0 || category == 5)
            {
                Reason = (category == 5 ? "Both flushes" : "High card") + "   /   "+Ranks[a]+" beats "+Ranks[b];
                Voice = new[] { winner, "rankBeats"+a, "rank"+b };
            }
            else if (category == 1 || category == 2)
            {
                if (category == 2) Reason = "Two pair   /   "+Plural(a)+" beat "+Plural(b);
                Voice = new[] { winner, "pairBeats"+a, "pair"+b };
            }
            else
            {
                string key = category == 3 ? "trips" : category == 4 ? "run" :
                    category == 6 ? "full" : category == 7 ? "quads" : "sf";
                Voice = new[] { winner, key };
            }
        }

        public bool Contender(Seat seat) => seat.score==best || seat.score==second;

        // Light the made hand on every seat, plus a deciding side card if needed.
        public int Highlights(Seat seat)
        {
            int score = seat.score, category = Poker.Category(score);
            if (category >= 4 && category != 7) return 31;
            int main = (score >> 16) & 15;
            int lowPair = category == 2 ? (score >> 12) & 15 : 0;
            int deciding = difference >= 0 && (score == best || score == second)
                ? (score >> difference) & 15 : 0;
            int mask = 0;
            for (int i = 0; i < seat.cards.Length; i++)
            {
                int rank = Poker.Rank(seat.cards[i]);
                if (rank == main || rank == lowPair || rank == deciding) mask |= 1 << i;
            }
            return mask;
        }
    }
}
