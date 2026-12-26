using System;

namespace Dealer
{
    // Card id = suit * 13 + face, with deuce first. Bit i in a hold mask keeps card i.
    public static class Poker
    {
        public static readonly string[] Names = { "High card", "One pair", "Two pair", "Three of a kind",
            "Straight", "Flush", "Full house", "Four of a kind", "Straight flush", "Royal flush" };
        public static readonly string[] Faces = { "2","3","4","5","6","7","8","9","10","J","Q","K","A" };
        public static int Rank(int card) => card % 13 + 2;
        public static int Category(int score) => score >> 20;

        // Category followed by five four-bit ranks in poker comparison order.
        public static int Score(int[] cards)
        {
            Span<int> freq = stackalloc int[15];
            freq.Clear();
            bool flush = true;
            int bits = 0, pair = 0, lower = 0, trips = 0, four = 0, singles = 0, n = 0;
            foreach (var card in cards)
            {
                int rank = Rank(card);
                freq[rank]++;
                bits |= 1 << rank;
                flush &= card / 13 == cards[0] / 13;
            }
            for (int r = 14; r >= 2; r--)
            {
                switch (freq[r])
                {
                    case 4: four = r; break;
                    case 3: trips = r; break;
                    case 2: if (pair == 0) pair = r; else lower = r; break;
                    case 1: singles = (singles << 4) | r; n++; break;
                }
            }
            int straight = 0;
            if (n == 5)
            {
                int top = singles >> 16;
                if (top >= 6 && bits == (31 << (top - 4))) straight = top;
                if (bits == ((1 << 14) | 60)) straight = 5;
            }
            if (flush && straight > 0) return ((straight == 14 ? 9 : 8) << 20) | straight;
            if (four > 0) return (7 << 20) | (four << 16) | singles;
            if (trips > 0 && pair > 0) return (6 << 20) | (trips << 16) | pair;
            if (flush) return (5 << 20) | singles;
            if (straight > 0) return (4 << 20) | straight;
            if (trips > 0) return (3 << 20) | (trips << 16) | singles;
            if (lower > 0) return (2 << 20) | (pair << 16) | (lower << 12) | singles;
            if (pair > 0) return (1 << 20) | (pair << 16) | singles;
            return singles;
        }

        public static int Strategy(int[] cards)
        {
            int category = Category(Score(cards));
            if (category >= 4) return 31;
            if (category > 0)
            {
                int keep = 0;
                for (int a = 0; a < 5; a++)
                    for (int b = a + 1; b < 5; b++)
                        if (Rank(cards[a]) == Rank(cards[b])) keep |= (1 << a) | (1 << b);
                return keep;
            }
            for (int skip = 0; skip < 5; skip++)
            {
                int suit = -1, min = 14, max = 0;
                bool same = true;
                for (int i = 0; i < 5; i++)
                {
                    if (i == skip) continue;
                    if (suit < 0) suit = cards[i] / 13;
                    same &= cards[i] / 13 == suit;
                    min = Math.Min(min, Rank(cards[i]));
                    max = Math.Max(max, Rank(cards[i]));
                }
                if (same || max - min == 3) return 31 ^ (1 << skip);
            }
            int high = 0;
            for (int i = 0; i < 5; i++) if (Rank(cards[i]) >= 11) high |= 1 << i;
            return high;
        }
    }

    [Serializable]
    public sealed class Seat
    {
        public int[] cards = new int[5];
        public int score, payout;
        public string Title => Poker.Names[Poker.Category(score)];
    }

    [Serializable]
    public sealed class Round
    {
        public Seat[] seats; // player first, dealer last
        public int[] deck = new int[52];
        public int cursor, stake, held, winners;
        public int Pot => stake * seats.Length;
        public int DealerIndex => seats.Length - 1;

        public Round(int players, int ante, Random rng) : this(players,ante)
        {
            for (int i = 0; i < 52; i++)
            {
                int j = rng.Next(i + 1);
                deck[i] = deck[j];
                deck[j] = i;
            }
            Deal();
        }

        Round(int players, int ante)
        {
            if (players < 1 || players > 3 || ante <= 0) throw new ArgumentOutOfRangeException();
            stake = ante;
            seats = new Seat[players + 1];
        }

        // A separate deck keeps the lesson out of the career and its random stream.
        public static Round Practice()
        {
            var hand = new Round(1, Career.Stakes[0]);
            int[] opening = {
                27,24,5,37,42,  // 3 K 7 K 5
                7,15,33,48,0,  // 9 4 9 J 2
                51,11,19,      // A K 8
                14,8,43        // 3 10 6
            };
            opening.CopyTo(hand.deck,0);
            int next = opening.Length;
            for (int card=0;card<52;card++)
                if (Array.IndexOf(opening,card)<0) hand.deck[next++]=card;
            hand.Deal();
            return hand;
        }

        void Deal()
        {
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i] = new Seat();
                Exchange(seats[i], 0);
            }
        }

        void Exchange(Seat seat, int mask)
        {
            for (int i = 0; i < 5; i++)
                if ((mask & (1 << i)) == 0) seat.cards[i] = deck[cursor++];
            seat.score = Poker.Score(seat.cards);
        }

        // Only pause if the player is still in contention and both winning
        // and losing to the house are possible. Test the real last card plus
        // the undealt deck, without consuming randomness or moving any cards.
        public bool LastCardMatters() => LastCardMatters(out _);

        public bool LastCardMatters(out string clue)
        {
            clue = "Can the dealer beat your hand?";
            int target = seats[0].score;
            for (int seat = 1; seat < DealerIndex; seat++)
                if (seats[seat].score > target) return false;
            var test = (int[])seats[DealerIndex].cards.Clone();
            int wins=0, nonWins=0;
            bool ahead=false;
            void Check(int id)
            {
                test[4]=id;
                int score=Poker.Score(test);
                int bit=1 << (id%13);
                if (score > target) wins |= bit;
                else nonWins |= bit;
                if (score < target) ahead=true;
            }
            Check(test[4]);
            for (int i=cursor;i<deck.Length;i++) Check(deck[i]);
            if (!ahead || wins==0) return false;
            // A rank-only hint would be misleading if suits can change the outcome.
            if ((wins & nonWins)==0)
            {
                var ranks=new System.Collections.Generic.List<string>();
                for (int i=0;i<13;i++)
                    if ((wins & (1<<i))!=0) ranks.Add(Poker.Faces[i]);
                if (ranks.Count<=4) clue="Dealer wins with " + string.Join(" or ",ranks);
            }
            return true;
        }

        public void Draw(Random rng)
        {
            if (winners != 0) throw new InvalidOperationException();
            int best = 0;
            for (int i = 0; i < seats.Length; i++)
            {
                Seat seat = seats[i];
                Exchange(seat, i == 0 ? held : Poker.Strategy(seat.cards));
                best = Math.Max(best, seat.score);
            }
            foreach (var s in seats) if (s.score == best) winners++;
            // A random starting seat gets the first odd chip in a tied pot.
            int extra = Pot % winners, start = rng.Next(seats.Length);
            for (int i = 0; i < seats.Length; i++)
            {
                var seat = seats[(start + i) % seats.Length];
                if (seat.score == best) seat.payout = Pot / winners + (extra-- > 0 ? 1 : 0);
            }
        }
    }
}
