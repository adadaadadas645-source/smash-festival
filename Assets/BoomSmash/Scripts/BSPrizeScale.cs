using System;
using UnityEngine;

namespace BoomSmash
{
    /// The races' coin prizes go by the coins the player holds, as the levels' own prizes follow how the player is doing:
    /// short of coins, more; with plenty, a little less. The same table as the server's (rules.ts, COIN_STEPS): under 1000
    /// x1.25, under 3000 x1, under 8000 x0.9, more x0.75. The Duck Race goes by the coins held when its race was joined
    /// (the server keeps them too and pays by them). The Jump Race keeps its grand prize fixed: the coins held at the last
    /// jump say how many share it (BSJumpRace.LastFloat).
    public static class BSPrizeScale
    {
        public static float FactorOf(int coins) => coins < 1000 ? 1.25f : coins < 3000 ? 1f : coins < 8000 ? 0.9f : 0.75f;

        public static int CoinsNow => BSGameManager.Instance != null ? BSGameManager.Instance.Coins : PlayerPrefs.GetInt("bs_coins", 100);

        /// `prize` times the factor of `held`, to the nearest `step` coins (halves up, as on the server).
        public static int Scale(int prize, int held, int step = 5) =>
            Mathf.Max(step, (int)Math.Floor(prize * (double)FactorOf(held) / step + 0.5) * step);
    }
}
