namespace Dealer
{
    // Zero is also the default for saves made before Maya had a conversation style.
    public enum TableTalk { Friendly, Flirty, CardsOnly }
    public enum MayaMemory { None, FirstWin, DuelWin, Comeback, CloseDuel }

    public static class Maya
    {
        // Profile conversations are available before the first hand. No reply is saved.
        public static string Opening(TableTalk style) =>
            style == TableTalk.CardsOnly ? null : style == TableTalk.Flirty ? "mayaTell" : "mayaVegas";

        public static (string text, string next)[] Topics(TableTalk style)
        {
            if (style == TableTalk.CardsOnly) return System.Array.Empty<(string, string)>();
            var topics = new System.Collections.Generic.List<(string, string)> {
                ("Why collect postcards?", "mayaPostcards"),
                ("Miami after work?", "mayaSand"),
                ("First night in Vegas?", "mayaVegas")
            };
            if (style == TableTalk.Flirty) topics.Add(("What's your tell?", "mayaTell"));
            return topics.ToArray();
        }

        public static (string text, string next)[] Replies(TableTalk style, string line)
        {
            if (style != TableTalk.CardsOnly)
            {
                switch (line)
                {
                    case "mayaPostcards":
                    case "mayaWriting":
                        var replies = new System.Collections.Generic.List<(string, string)>();
                        if (line=="mayaPostcards") replies.Add(("Who do you send them to?", "mayaWriting"));
                        replies.Add(("Let's write one together.", "mayaLastLine"));
                        if (style==TableTalk.Flirty) replies.Add(("What did you write about me?", "mayaHeart"));
                        return replies.ToArray();
                    case "mayaHeart" when style == TableTalk.Flirty:
                        return new[] { ("Did it look like a spade?", "mayaSpade") };
                    case "mayaLastLine":
                        var joke=("Maya shuffled. Gravity helped.", "mayaShow");
                        return style==TableTalk.Flirty
                            ? new[] { joke, ("P.S. The dealer stole my heart.", "mayaBlush") }
                            : new[] { joke };
                    case "mayaCoffee" when style == TableTalk.Flirty:
                        return new[] { ("So, about that coffee...", "mayaCoffees") };
                    case "mayaVegas": return new[] {
                        ("What did you do?", "mayaBow"),
                        ("I'd have helped you pick it up.", "mayaHelp") };
                    case "mayaBow": return new[] {
                        ("Did you find all 52?", "mayaQueen"),
                        ("I'd have given you a standing ovation.", "mayaShow") };
                    case "mayaHelp": return new[] {
                        ("Both times. I'd shuffle, too.", "mayaSaved"),
                        ("Only if you buy me coffee.", "mayaCoffee") };
                    case "mayaTell" when style == TableTalk.Flirty: return new[] {
                        ("It's your smile, isn't it?", "mayaCaught"),
                        ("I'll trade you mine for yours.", "mayaTrade") };
                    case "mayaCaught" when style == TableTalk.Flirty: return new[] {
                        ("That's why I take my time sitting down.", "mayaBlush"),
                        ("I won't tell a soul.", "mayaSecret") };
                    case "mayaTrade" when style == TableTalk.Flirty: return new[] {
                        ("I get quiet.", "mayaQuietSmile"),
                        ("I start telling stories that never end.", "mayaListen") };
                }
            }
            return System.Array.Empty<(string, string)>();
        }

        public static string Greeting(Career player)
        {
            if (player.talk == TableTalk.CardsOnly) return null;
            switch (player.memory)
            {
                case MayaMemory.FirstWin: return "mayaReturn";
                case MayaMemory.DuelWin: return "mayaDuel";
                case MayaMemory.Comeback: return "mayaRally";
                case MayaMemory.CloseDuel: return "mayaClose";
            }
            if (player.hands == 0) return "mayaHello";
            if (player.talk != TableTalk.Flirty) return "welcome";
            return player.hands % 2 == 0 ? "mayaGrin" : "mayaGlad";
        }

        // Called only after settlement. A later duel supersedes references to "our last duel".
        public static void Remember(Career player, bool win)
        {
            if (player.talk == TableTalk.CardsOnly)
            {
                if (player.InDuel && player.Match(player.room).Finished) player.memory=MayaMemory.None;
                return;
            }
            if (win && player.wins == 1) player.memory = MayaMemory.FirstWin;
            if (!player.InDuel) return;
            var duel = player.Match(player.room);
            if (!duel.Finished) return;
            if (win) player.memory = duel.rallied ? MayaMemory.Comeback : MayaMemory.DuelWin;
            else player.memory = duel.you == 2 ? MayaMemory.CloseDuel : MayaMemory.None;
        }

        public static string Hint(int initialScore)
        {
            switch (Poker.Category(initialScore))
            {
                case 1: return "mayaPair";
                case 2: return "mayaTwo";
                case 3: return "mayaTrips";
                default: return "hint";
            }
        }

        public static string Moment(Career player, Round hand, bool followedStrategy, Showdown result = null)
        {
            if (player.talk == TableTalk.CardsOnly || hand.winners != 1) return null;
            bool won = hand.seats[0].payout > 0;
            if (player.InDuel)
            {
                var duel = player.Match(player.room);
                if (duel.Finished)
                {
                    if (!won) return duel.you==2 && hand.LastCardMatters() ? "mayaBreath" : "mayaKind";
                    if (duel.rallied) return "mayaSpeech";
                    if (duel.dealer==2) return "mayaPodium";
                    if (duel.dealer == 0) return "mayaSweep";
                    return "duelWon";
                }
                if (duel.Decider) return "deciding";
                if (!won && duel.you==duel.dealer) return "even";
            }
            if (!won) return null;
            if (player.wins == 1) return "mayaFirst";
            if (player.streak == 3) return "mayaStreak";
            if (hand.DealerIndex==1 && (result ?? new Showdown(hand)).LowKicker) return "mayaApology";
            if (Poker.Category(hand.seats[0].score) >= 5) return "rareHand";
            if (followedStrategy && player.wins % 3 == 2)
                return player.wins % 2 == 0 ? "mayaKeep" : "mayaWarm";
            if (player.InDuel) return player.Match(player.room).Outcome;
            if (player.wins % 4 == 0) return player.talk == TableTalk.Flirty ? "mayaRooting" : "mayaWit";
            return null;
        }

        // Optional comments never consult the dealer's private cards during play.
        public static string Comment(Career player, Round hand, Showdown result, int held, int turn)
        {
            if (player.talk == TableTalk.CardsOnly) return null;
            bool flirt = player.talk == TableTalk.Flirty;
            if (result == null)
            {
                if (turn % 2 == 0 && held == 5) return "mayaFive";
                if (turn % 2 == 0 && held == 4) return "mayaDraw";
                if (flirt && turn % 2 == 0)
                    return (player.hands + turn / 2) % 2 == 0 ? "mayaCharm" : "mayaCompany";
                return turn % 2 == 0 ? "mayaBold" : "mayaFocus";
            }
            if (hand.winners > 1)
            {
                if (hand.seats[0].payout == 0 || hand.seats[hand.DealerIndex].payout == 0) return "split";
                return flirt && hand.winners == 2 && turn % 2 == 0 ? "mayaTie" : "mayaSplit";
            }
            if (player.InDuel && turn==0 && player.Match(player.room).you==3 &&
                player.Match(player.room).rallied) return "mayaPodium";
            if (hand.DealerIndex == 1 && result.Kicker && turn % 2 == 0)
                return hand.seats[0].payout>0 && result.LowKicker ? "mayaApology" : "mayaKicker";
            if (hand.seats[0].payout > 0)
            {
                if (flirt && turn % 3 == 1) return "mayaRooting";
                return turn % 2 == 0 ? "mayaWit" : "win3";
            }
            if (hand.seats[hand.DealerIndex].payout == 0) return "bot";
            return turn % 2 == 0 ? "mayaKind" : "mayaBold";
        }
    }
}
