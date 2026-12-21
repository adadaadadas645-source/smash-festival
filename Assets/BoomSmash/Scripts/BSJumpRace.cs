using System;
using UnityEngine;

namespace BoomSmash
{
    /// Jump Rush: a 100-player, 7-step seaside festival survival challenge across 3 stages.
    /// Beat 7 levels in a row on the first try to reach the Golden Festival Stage and win a share of the grand prize
    /// (Stage 1: 1500, Stage 2: 3000, Stage 3: 3000). Players drop out step by step until 3-5 are left on the last float.
    /// Failing drops the player into the sea and starts a 30-minute cooldown before they can join a new race with the bots.
    /// A round won leaves its prize waiting for the home page, where it is shown like the month's prizes.
    public static class BSJumpRace
    {
        public const int TotalSteps = 7;
        public const int TotalPlayers = 100;
        public const int CooldownMinutes = 30;
        public static readonly int[] StagePrizes = { 1500, 3000, 3000 };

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
        public static int Players { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(PlayersKey, TotalPlayers), 1, TotalPlayers); } }
        public static int ShownPlayers { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(ShownPlKey, TotalPlayers), 1, TotalPlayers); } }
        public static bool PendingFall { get { Roll(); return PlayerPrefs.GetInt(FallKey, 0) == 1; } }
        public static int AttemptsUsed { get { Roll(); return PlayerPrefs.GetInt(TryKey, 0); } }
        public static int Seed => PlayerPrefs.GetInt(SeedKey, 1337);
        public static int GrandPrize => StagePrizes[Stage];
        public static int PrizeOf(int stage) => StagePrizes[Mathf.Clamp(stage, 0, StagePrizes.Length - 1)];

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
            int nextPlayers = NextSurvivors(curPlayers, nextStep);

            PlayerPrefs.SetInt(StepKey, nextStep);
            PlayerPrefs.SetInt(PlayersKey, nextPlayers);
            PlayerPrefs.Save();
        }

        static int NextSurvivors(int current, int nextStep)
        {
            // From 100 down step by step, until only 3-5 are left on the last float.
            int[] targetMin = { 100, 60, 38, 22, 13, 8, 5, 3 };
            int[] targetMax = { 100, 74, 50, 32, 20, 12, 8, 5 };
            int lo = Mathf.Clamp(targetMin[nextStep], 1, Mathf.Max(1, current - 1));
            int hi = Mathf.Clamp(targetMax[nextStep], lo, Mathf.Max(lo, current - 1));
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

        /// The prize was shown and taken.
        public static void TakePrize()
        {
            PlayerPrefs.DeleteKey(PrizeKey);
            PlayerPrefs.DeleteKey(PrizeRoundKey);
            PlayerPrefs.Save();
        }

        /// Ends the failed run into the 30-minute cooldown.
        public static void EnterCooldown()
        {
            var end = DateTime.UtcNow.AddMinutes(CooldownMinutes);
            PlayerPrefs.SetInt(StateKey, (int)RunState.Cooldown);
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
