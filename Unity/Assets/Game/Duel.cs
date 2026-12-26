using System;

namespace Dealer
{
    [Serializable]
    public sealed class Duel
    {
        public int you, dealer, titles, played;
        public bool rallied;
        public bool Finished => you == 3 || dealer == 3;
        public bool Decider => you == 2 && dealer == 2;
        public string Score => you + " – " + dealer;

        public void BeginHand()
        {
            if (!Finished) return;
            you = dealer = 0;
            rallied = false;
        }

        public void Record(Round hand)
        {
            if (Finished || hand.DealerIndex != 1 || hand.winners == 0)
                throw new InvalidOperationException("Expected a settled heads-up hand in an open duel.");
            if (hand.winners > 1) return;
            if (hand.seats[0].payout > 0) you++;
            else dealer++;
            if (dealer == 2 && you == 0) rallied = true;
            if (!Finished) return;
            played++;
            if (you == 3) titles++;
        }

        public string Intro => Decider ? "deciding" : you == 2 ? "yourPoint" : dealer == 2 ? "myPoint" :
            you + dealer == 0 ? "challenge" : null;
        public string Outcome => you == 3 ? (rallied ? "comeback" : "duelWon") : dealer == 3 ? "duelLost" :
            you == dealer ? "even" : you == dealer + 1 ? "lead" : null;
    }
}
