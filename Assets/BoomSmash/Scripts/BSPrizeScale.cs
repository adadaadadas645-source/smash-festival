using UnityEngine;

namespace BoomSmash
{
    /// The races' prizes are the same for everyone; the coins the player holds only change how a race ends for them, as
    /// the levels' own prizes follow how the player is doing. The Duck Race: the server lets a winning leader with plenty
    /// of coins finish second (rules.ts, TOP_BELOW). The Jump Race: the coins held at the last jump say how many share its
    /// fixed grand prize (BSJumpRace.LastFloat).
    public static class BSPrizeScale
    {
        public static int CoinsNow => BSGameManager.Instance != null ? BSGameManager.Instance.Coins : PlayerPrefs.GetInt("bs_coins", 100);
    }
}
