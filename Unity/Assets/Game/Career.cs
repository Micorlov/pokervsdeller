using System;

namespace Dealer
{
    [Serializable]
    public sealed class Career
    {
        public static readonly string[] Cities = { "Miami", "Las Vegas", "Monte Carlo", "Dubai" };
        public static readonly int[] Stakes = { 25, 100, 500, 2000 };
        public static readonly int[] Required = { 1, 1, 3, 6 };
        public static readonly int[] Gifts = { 150, 200, 250, 300, 400, 500, 1000 };
        public static readonly int[] Targets = { 5, 2, 1 };
        public static readonly int[] Prizes = { 100, 150, 250 };
        public static readonly string[] Missions = { "Play 5 hands", "Win 2 pots outright", "Make two pair or better" };
        public int players = 1, room, xp, hands, wins, ties, streak, record, largest, bestScore;
        public long chips = 2500;
        public const int EveningChips = 100;
        public int lastEvening;
        public TableTalk talk;
        public MayaMemory memory;
        public int storyStep;
        public WindowChoice storyWindow;

        // One local 20:00-to-20:00 window. An older save has no prior entitlement.
        public int CollectEvening(DateTime local)
        {
            int window = (int)(local.AddHours(-20).Date.Ticks / TimeSpan.TicksPerDay);
            if (lastEvening >= window) return 0;
            bool firstMorning = lastEvening == 0 && local.Hour < 20;
            lastEvening = window;
            if (firstMorning) return 0;
            chips += EveningChips;
            return EveningChips;
        }
        public bool muted, quiet, reduced, vibrationOff, inHand, fourColors;
        public int feltStyle, backStyle, faceStyle;
        public DailyRun daily = new DailyRun();
        public System.Collections.Generic.List<HandRecord> history = new System.Collections.Generic.List<HandRecord>();
        public Round pending;
        public bool duelMode;
        // Only the schedule persists. The original win is banked before the
        // invitation, and a closed result can never be played again.
        public int nextHighCardWin;
        public int bonusMask, lastBonusGame;
        public BonusRound Challenge { get; private set; }
        public Duel[] duels;
        // Old saves have no duel data. Each room resumes independently.
        public Duel Match(int city)
        {
            if (duels == null || duels.Length != Cities.Length) Array.Resize(ref duels, Cities.Length);
            return duels[city] ??= new Duel();
        }
        public bool InDuel => duelMode && players == 1;
        public int day, giftDay, giftCount, claims, mastered;
        public int[] today = new int[3], seen = new int[10], cityWins = new int[4];
        public const int XPPerLevel = 100, HandXP = 10, WinXP = 15, StrongXP = 5;
        public static readonly (int level, string title)[] Ranks = {
            (1,"Rookie"), (Required[2],"Regular"), (Required[3],"High Roller"),
            (10,"Pro"), (20,"Ace"), (50,"Legend")
        };
        public int Level => 1 + xp / XPPerLevel;
        public int LevelXP => xp % XPPerLevel;
        public float Progress => (float)LevelXP / XPPerLevel;
        public int XPTo(int level) => Math.Max(0, (level-1)*XPPerLevel - xp);
        public int RankIndex => Array.FindLastIndex(Ranks, rank => Level >= rank.level);
        public static int LevelPrize(int level) => 100 * level;
        public bool GiftReady => day > giftDay;
        public int GiftIndex => GiftReady ? (day == giftDay + 1 ? giftCount % 7 : 0) : Math.Max(0, giftCount - 1);
        public bool CanClaim(int i) => today[i] >= Targets[i] && (claims & (1 << i)) == 0;
        public bool CanPlay(int i) => Level >= Required[i] && chips >= Stakes[i];

        public void Tick(int date)
        {
            history ??= new System.Collections.Generic.List<HandRecord>();
            daily ??= new DailyRun();
            if (date <= day) return;
            day = date;
            daily = new DailyRun();
            Array.Clear(today, 0, 3);
            claims = 0;
        }

        public int Claim(int i)
        {
            int value;
            if (i < 0)
            {
                if (!GiftReady) return 0;
                value = Gifts[GiftIndex];
                giftCount = GiftIndex + 1;
                giftDay = day;
            }
            else
            {
                if (!CanClaim(i)) return 0;
                claims |= 1 << i;
                value = Prizes[i] + (claims == 7 ? 200 : 0);
            }
            chips += value;
            return value;
        }

        public bool Refill()
        {
            if (inHand || chips >= Stakes[0]) return false;
            chips += 500;
            return true;
        }

        public Round Deal(int city, Random rng)
        {
            if (inHand || !CanPlay(city)) return null;
            Challenge = null;
            room = city;
            if (InDuel) Match(room).BeginHand();
            pending = new Round(players, Stakes[city], rng);
            chips -= pending.stake;
            inHand = true;
            return pending;
        }

        public int LastBonus { get; private set; }
        // A receipt, never a pending reward. Older saves have an empty receipt.
        [Serializable]
        public struct HandXPReceipt
        {
            public int played, won, strong, levelPrize;
            public int Total => played + won + strong;
        }
        public HandXPReceipt lastHand;
        public int LastXP => lastHand.Total;

        public void DismissChallenge() => Challenge = null;

        public bool PlayBonus(int index)
        {
            if (Challenge == null || !Challenge.Choose(index)) return false;
            if (!Challenge.Done) return true;
            chips += Challenge.Extra;
            LastBonus += Challenge.Extra;
            if (history.Count > 0) history[0].bonus = LastBonus;
            return true;
        }

        // A bit is consumed on invitation, even if the player passes.
        // Keep the last game out of the first draw of the next cycle only.
        BonusKind NextBonus(Random rng)
        {
            const int all = (1 << BonusRound.Count) - 1;
            bonusMask &= all;
            if (bonusMask == all) bonusMask = 0;
            int blocked = bonusMask;
            if (blocked == 0 && lastBonusGame == 0 && nextHighCardWin > 0) blocked = 1 << (int)BonusKind.HighCard;
            if (blocked == 0 && lastBonusGame > 0 && lastBonusGame <= BonusRound.Count)
                blocked |= 1 << (lastBonusGame - 1);
            int chosen = 0, available = 0;
            for (int i = 0; i < BonusRound.Count; i++)
                if ((blocked & (1 << i)) == 0 && rng.Next(++available) == 0) chosen = i;
            bonusMask |= 1 << chosen;
            lastBonusGame = chosen + 1;
            return (BonusKind)chosen;
        }

        public Round Finish(Random rng)
        {
            if (!inHand) throw new InvalidOperationException();
            Round round = pending;
            round.Draw(rng);
            if (InDuel) Match(room).Record(round);
            var hero = round.seats[0];
            pending = null;
            inHand = false;
            hands++;
            today[0]++;
            int category = Poker.Category(hero.score);
            seen[category]++;
            bestScore = Math.Max(bestScore, hero.score);
            if (category >= 2) today[2]++;
            int oldLevel = Level;
            bool win = hero.payout > 0 && round.winners == 1;
            lastHand = new HandXPReceipt {
                played = HandXP, won = win ? WinXP : 0, strong = category >= 2 ? StrongXP : 0
            };
            xp += LastXP;
            if (Level > oldLevel) lastHand.levelPrize = LevelPrize(Level);
            LastBonus = lastHand.levelPrize;
            if (win)
            {
                wins++;
                if (wins >= nextHighCardWin)
                {
                    var kind = NextBonus(rng);
                    Challenge = new BonusRound(round,kind,bonusMask,rng);
                    nextHighCardWin = wins + rng.Next(2, 5);
                }
                today[1]++;
                streak++;
                record = Math.Max(record, streak);
                if (streak % 3 == 0) LastBonus += round.stake;
                if (++cityWins[room] == 5)
                {
                    mastered |= 1 << room;
                    LastBonus += 5 * round.stake;
                }
            }
            else
            {
                if (hero.payout > 0) ties++;
                streak = 0;
            }
            Maya.Remember(this,win);
            largest = Math.Max(largest, hero.payout);
            chips += hero.payout + LastBonus;
            history.Insert(0, new HandRecord {
                hand = round, city = room, number = hands, duel = InDuel,
                bonus = LastBonus, xp = LastXP, utcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
            if (history.Count > HandRecord.Limit) history.RemoveAt(HandRecord.Limit);
            return round;
        }
    }
}
