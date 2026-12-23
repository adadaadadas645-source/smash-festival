using System;
using UnityEngine;

namespace BoomSmash
{
    /// Jump Race: a 100-player seaside festival survival challenge across 3 stages (Design/ZiplamaYarisi).
    /// Beat the stage's levels in a row on the first try (7, 10, 15) to reach the Golden Festival Stage and win a share of
    /// its grand prize (1500, 3500, 5000). Players drop out step by step until 3-12 are left on the last float.
    /// Failing drops the player into the sea and starts a 30-minute cooldown before they can join a new race with the bots.
    /// A round won leaves its prize waiting for the home page, where it is shown like the month's prizes.
    public static class BSJumpRace
    {
        public const int TotalPlayers = 100;
        public const int CooldownMinutes = 30;
        public static readonly int[] StagePrizes = { 1500, 3500, 5000 };
        public static readonly int[] StageSteps = { 7, 10, 15 };
        public const int MaxSteps = 15;
        /// The race opens at this level; before it, its badge is locked.
        public const int OpensAt = 78;
        public static bool Open => Mathf.Max(1, PlayerPrefs.GetInt("bs_level", 1)) >= OpensAt;
        public static int StageCount => StagePrizes.Length;

        /// The levels to beat on the current stage.
        public static int TotalSteps => StepsOf(Stage);
        public static int StepsOf(int stage) => StageSteps[Mathf.Clamp(stage, 0, StageSteps.Length - 1)];

        const int EventHours = 24;
        static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        const string CycleKey = "bs_jump_cycle";
        const string StateKey = "bs_jump_state";       // 0 = Idle, 1 = Active, 2 = Cooldown
        const string StageKey = "bs_jump_stage";       // 0..2
        const string StepKey = "bs_jump_step";         // 0..7
        const string ShownStepKey = "bs_jump_sstep";   // 0..7
        const string PlayersKey = "bs_jump_players";   // 1..100
        const string ShownPlKey = "bs_jump_splayers";  // 1..100
        const string FallKey = "bs_jump_fall";         // 1 when a loss animation is waiting to play
        const string TryKey = "bs_jump_tries";         // 0 = first attempt, 1 = used Try Again
        const string CoolEndKey = "bs_jump_cool_end";  // UTC ticks when cooldown ends
        const string SeedKey = "bs_jump_seed";
        const string PrizeKey = "bs_jump_prize";         // coins of a round won, not yet shown
        const string PrizeRoundKey = "bs_jump_prize_round"; // 1..3, the round they were won in
        const string PrizeWinnersKey = "bs_jump_prize_winners"; // how many shared it
        const string EndedKey = "bs_jump_ended";         // 1: the day's race ended while the player was in it

        public enum RunState { Idle = 0, Active = 1, Cooldown = 2 }

        static int CurrentCycle => (int)Math.Floor((DateTime.UtcNow - Epoch).TotalHours / EventHours);

        public static TimeSpan EventLeft
        {
            get
            {
                var end = Epoch.AddHours((CurrentCycle + 1) * (double)EventHours);
                var left = end - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public static TimeSpan CooldownLeft
        {
            get
            {
                long ticks = 0;
                long.TryParse(PlayerPrefs.GetString(CoolEndKey, "0"), out ticks);
                if (ticks <= 0) return TimeSpan.Zero;
                var left = new DateTime(ticks, DateTimeKind.Utc) - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        static void Roll()
        {
            int cycle = CurrentCycle;
            if (PlayerPrefs.GetInt(CycleKey, -1) != cycle)
            {
                // New event cycle: reset stage and cooldown unless a win/fall animation is currently pending.
                bool pending = PlayerPrefs.GetInt(FallKey, 0) == 1 ||
                               (PlayerPrefs.GetInt(StateKey, 0) == (int)RunState.Active &&
                                PlayerPrefs.GetInt(StepKey, 0) > PlayerPrefs.GetInt(ShownStepKey, 0));
                if (!pending)
                {
                    if (PlayerPrefs.GetInt(StateKey, 0) == (int)RunState.Active && PlayerPrefs.GetInt(StepKey, 0) > 0)
                        PlayerPrefs.SetInt(EndedKey, 1);
                    PlayerPrefs.SetInt(CycleKey, cycle);
                    PlayerPrefs.SetInt(StateKey, (int)RunState.Idle);
                    PlayerPrefs.SetInt(StageKey, 0);
                    PlayerPrefs.SetInt(StepKey, 0);
                    PlayerPrefs.SetInt(ShownStepKey, 0);
                    PlayerPrefs.SetInt(PlayersKey, TotalPlayers);
                    PlayerPrefs.SetInt(ShownPlKey, TotalPlayers);
                    PlayerPrefs.SetInt(FallKey, 0);
                    PlayerPrefs.SetInt(TryKey, 0);
                    PlayerPrefs.DeleteKey(CoolEndKey);
                    PlayerPrefs.Save();
                }
            }

            // Expire cooldown automatically once its timer finishes.
            if (PlayerPrefs.GetInt(StateKey, 0) == (int)RunState.Cooldown && CooldownLeft <= TimeSpan.Zero)
            {
                PlayerPrefs.SetInt(StateKey, (int)RunState.Idle);
                PlayerPrefs.SetInt(TryKey, 0);
                PlayerPrefs.DeleteKey(CoolEndKey);
                PlayerPrefs.Save();
            }
        }

        public static RunState State { get { Roll(); return (RunState)PlayerPrefs.GetInt(StateKey, 0); } }
        public static int Stage { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(StageKey, 0), 0, StagePrizes.Length - 1); } }
        public static int Step { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(StepKey, 0), 0, TotalSteps); } }
        public static int ShownStep { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(ShownStepKey, 0), 0, TotalSteps); } }
        /// The race of the day ended with the player still in it: the home page says so once.
        public static bool EndedWaits { get { Roll(); return PlayerPrefs.GetInt(EndedKey, 0) == 1; } }
        public static void SeenEnded() { PlayerPrefs.DeleteKey(EndedKey); PlayerPrefs.Save(); }
        public static int Players { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(PlayersKey, TotalPlayers), 1, TotalPlayers); } }
        public static int ShownPlayers { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(ShownPlKey, TotalPlayers), 1, TotalPlayers); } }
        public static bool PendingFall { get { Roll(); return PlayerPrefs.GetInt(FallKey, 0) == 1; } }
        public static int AttemptsUsed { get { Roll(); return PlayerPrefs.GetInt(TryKey, 0); } }
        public static int Seed => PlayerPrefs.GetInt(SeedKey, 1337);
        /// A stage's grand prize: fixed, the same for everyone. What the player's coins change is how many share it (LastFloat).
        public static int GrandPrize => StagePrizes[Stage];
        public static int PrizeOf(int stage) => StagePrizes[Mathf.Clamp(stage, 0, StagePrizes.Length - 1)];

        /// How many are left on the last float, decided at the last jump by the coins the player holds then: short of coins,
        /// few share the grand prize (a big share); with plenty, many (Dec 23 2026, on the owner's word: a player with 2000
        /// coins shares 5000 among 10, 500 each). Under 1000: 3, under 2000: 5, under 5000: 10, more: 12.
        public static int LastFloat(int coins) => coins < 1000 ? 3 : coins < 2000 ? 5 : coins < 5000 ? 10 : 12;

        /// True when the player won a level and the jump animation on the track has not been shown yet.
        public static bool JumpWaits => State == RunState.Active && Step > ShownStep && !PendingFall;

        /// True when the player can be offered a "Try Again" retry after this failure.
        public static bool CanRetry => AttemptsUsed == 0;

        /// Begins a fresh 100-player run on the current stage.
        public static void StartRun(bool isRetry = false)
        {
            Roll();
            PlayerPrefs.SetInt(StateKey, (int)RunState.Active);
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.SetInt(ShownStepKey, 0);
            PlayerPrefs.SetInt(PlayersKey, TotalPlayers);
            PlayerPrefs.SetInt(ShownPlKey, TotalPlayers);
            PlayerPrefs.SetInt(FallKey, 0);
            PlayerPrefs.SetInt(TryKey, isRetry ? 1 : 0);
            PlayerPrefs.SetInt(SeedKey, UnityEngine.Random.Range(100, 999999));
            PlayerPrefs.DeleteKey(CoolEndKey);
            PlayerPrefs.Save();
        }

        /// Called when a level is won. Only advances if Jump Rush is active and won on the first try.
        public static void Won(bool firstTry)
        {
            Roll();
            if (State != RunState.Active || PendingFall) return;
            if (!firstTry) return;
            int step = Step;
            if (step >= TotalSteps) return;

            int nextStep = step + 1;
            int curPlayers = Players;
            int nextPlayers = NextSurvivors(curPlayers, nextStep, TotalSteps);

            PlayerPrefs.SetInt(StepKey, nextStep);
            PlayerPrefs.SetInt(PlayersKey, nextPlayers);
            PlayerPrefs.Save();
        }

        /// From 100 down step by step, whatever the stage's length, until only 3-12 are left on the last float (LastFloat).
        /// Before it, always a few more than the last float will hold (two more each step from the end), so it is reached.
        static int NextSurvivors(int current, int nextStep, int steps)
        {
            int top = Mathf.Max(1, current - 1), last = LastFloat(BSPrizeScale.CoinsNow);
            if (nextStep >= steps) return Mathf.Clamp(last, 1, top);
            float left = 1f - nextStep / (float)steps;
            int lo = Mathf.Max(Mathf.RoundToInt(4f + 88f * Mathf.Pow(left, 1.7f)), last + 2 * (steps - nextStep));
            lo = Mathf.Clamp(lo, 1, top);
            int hi = Mathf.Clamp(Mathf.Max(Mathf.RoundToInt(6f + 92f * Mathf.Pow(left, 1.5f)), lo + 2), lo, top);
            return UnityEngine.Random.Range(lo, hi + 1);
        }

        /// Called when a level is lost or abandoned. Marks a pending fall animation if a run is active.
        public static void Lost()
        {
            Roll();
            if (State != RunState.Active || PendingFall) return;
            if (Step >= TotalSteps) return; // the round is already won, its finish just not shown yet
            PlayerPrefs.SetInt(FallKey, 1);
            PlayerPrefs.Save();
        }

        /// Marks the latest jump animation as viewed.
        public static void MarkJumpShown()
        {
            PlayerPrefs.SetInt(ShownStepKey, Step);
            PlayerPrefs.SetInt(ShownPlKey, Players);
            PlayerPrefs.Save();
        }

        /// Completes the stage win: computes the player's coin share, advances to the next stage, and returns to Idle.
        public static int CompleteStageWin()
        {
            int survivors = Mathf.Max(1, Players);
            int prize = GrandPrize;
            int share = Mathf.Max(50, Mathf.RoundToInt(prize / (float)survivors));
            int stage = Stage, nextStage = (stage + 1) % StagePrizes.Length;

            PlayerPrefs.SetInt(PrizeKey, PlayerPrefs.GetInt(PrizeKey, 0) + share);
            PlayerPrefs.SetInt(PrizeRoundKey, stage + 1);
            PlayerPrefs.SetInt(PrizeWinnersKey, survivors);
            PlayerPrefs.SetInt(StageKey, nextStage);
            PlayerPrefs.SetInt(StateKey, (int)RunState.Idle);
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.SetInt(ShownStepKey, 0);
            PlayerPrefs.SetInt(PlayersKey, TotalPlayers);
            PlayerPrefs.SetInt(ShownPlKey, TotalPlayers);
            PlayerPrefs.SetInt(FallKey, 0);
            PlayerPrefs.SetInt(TryKey, 0);
            PlayerPrefs.Save();
            return share;
        }

        /// A round won whose prize the home page has not shown yet.
        public static bool PrizeWaits => PlayerPrefs.GetInt(PrizeKey, 0) > 0;
        public static int PrizeCoins => PlayerPrefs.GetInt(PrizeKey, 0);
        public static int PrizeRound => Mathf.Clamp(PlayerPrefs.GetInt(PrizeRoundKey, 1), 1, StagePrizes.Length);
        public static int PrizeWinners => Mathf.Max(1, PlayerPrefs.GetInt(PrizeWinnersKey, 5));

        /// The prize was shown and taken.
        public static void TakePrize()
        {
            PlayerPrefs.DeleteKey(PrizeKey);
            PlayerPrefs.DeleteKey(PrizeRoundKey);
            PlayerPrefs.DeleteKey(PrizeWinnersKey);
            PlayerPrefs.Save();
        }

        /// Leaves the race on the player's own wish: no cooldown, they can join a new one at once, from Stage 1.
        public static void Abandon()
        {
            PlayerPrefs.SetInt(StateKey, (int)RunState.Idle);
            PlayerPrefs.SetInt(StageKey, 0);
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.SetInt(ShownStepKey, 0);
            PlayerPrefs.SetInt(PlayersKey, TotalPlayers);
            PlayerPrefs.SetInt(ShownPlKey, TotalPlayers);
            PlayerPrefs.SetInt(FallKey, 0);
            PlayerPrefs.SetInt(TryKey, 0);
            PlayerPrefs.Save();
        }

        /// Ends the failed run into the 30-minute cooldown; the next race starts again from Stage 1.
        public static void EnterCooldown()
        {
            var end = DateTime.UtcNow.AddMinutes(CooldownMinutes);
            PlayerPrefs.SetInt(StateKey, (int)RunState.Cooldown);
            PlayerPrefs.SetInt(StageKey, 0);          // a fall, in any stage, starts the next race again from Stage 1
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.SetInt(ShownStepKey, 0);
            PlayerPrefs.SetInt(PlayersKey, TotalPlayers);
            PlayerPrefs.SetInt(ShownPlKey, TotalPlayers);
            PlayerPrefs.SetInt(FallKey, 0);
            PlayerPrefs.SetInt(TryKey, 0);
            PlayerPrefs.SetString(CoolEndKey, end.Ticks.ToString());
            PlayerPrefs.Save();
        }

        public static string FormatSpan(TimeSpan left)
        {
            if (left <= TimeSpan.Zero) return "0m 0s";
            if (left.TotalHours >= 1.0) return $"{(int)left.TotalHours}h {left.Minutes:00}m";
            return $"{left.Minutes}m {left.Seconds:00}s";
        }
    }
}
