using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The Jump Race opens at level 78 (BSJumpRace.OpensAt): before that its home badge is locked. The first time the player is
    /// back on the home page at that level, once the coins have flown in and nothing else is showing, the race's card opens by
    /// itself; and while the race is open, the card opens by itself when the app starts (or comes back after half an hour), to
    /// bring the player into the race.
    public partial class BSUIController
    {
        const string JumpUnlockSeenKey = "bs_jump_unlock_seen";
        const float JumpPushQuiet = 1.2f;                       // the home page free this long first, so it never cuts in
        static readonly TimeSpan JumpPushAway = TimeSpan.FromMinutes(30);

        GameObject _jumpLock;
        CanvasGroup _jumpBadgeGroup;
        bool _jumpPushLaunch = true;                            // once at the app's start
        float _jumpPushWait;
        DateTime _jumpAwaySince;

        /// The badge locked (dim, a padlock, "Level 78") until the race opens.
        void RefreshJumpLock()
        {
            var badge = _menuRoot != null ? _menuRoot.transform.Find("EventJump") : null;
            if (badge == null) return;
            if (_jumpBadgeGroup == null)
            {
                _jumpBadgeGroup = badge.GetComponent<CanvasGroup>() ?? badge.gameObject.AddComponent<CanvasGroup>();
                var lockArt = MakeArt(badge, "Lock", "Festival/btn_booster_locked", Color.white);
                lockArt.raycastTarget = false;
                Place(lockArt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(92f, 92f));
                lockArt.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
                _jumpLock = lockArt.gameObject;
            }
            bool open = BSJumpRace.Open;
            _jumpBadgeGroup.alpha = open ? 1f : 0.55f;
            if (_jumpLock.activeSelf == open) _jumpLock.SetActive(!open);
            _jumpLock.transform.SetAsLastSibling();
        }

        /// Opens the race's card by itself when it is due: the race just opened, or the app just started.
        void TickJumpPush()
        {
            if (!BSJumpRace.Open) { _jumpPushLaunch = false; _jumpPushWait = 0f; return; }
            bool unlock = PlayerPrefs.GetInt(JumpUnlockSeenKey, 0) == 0;
            var state = BSJumpRace.State;
            bool launch = _jumpPushLaunch && state != BSJumpRace.RunState.Cooldown;
            if (!unlock && !launch) { _jumpPushLaunch = false; return; }
            bool free = !_jumpBusy && !_jumpPrizing && !_cupRising && !_balComing && !_balPrizing && !_balBadgeWaits && _balRun == null
                        && !_raceNext && BSBackend.RaceEnded == null && !BSJumpRace.JumpWaits && !BSJumpRace.PendingFall
                        && !BSJumpRace.PrizeWaits && !BSJumpRace.EndedWaits && HomeIsFree();
            _jumpPushWait = free ? _jumpPushWait + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
            if (_jumpPushWait < JumpPushQuiet) return;
            _jumpPushWait = 0f;
            _jumpPushLaunch = false;
            if (unlock)
            {
                PlayerPrefs.SetInt(JumpUnlockSeenKey, 1);
                PlayerPrefs.Save();
            }
            BSPerf.Log(unlock ? "JUMP race opened: its card shown" : "JUMP race card shown at the app's start");
            OpenJump();
        }

        const string JumpBadgeKey = "bs_jump_badge_step";
        bool _jumpBadgeRun;
        float _jumpBadgeWait;

        /// A level won in the race whose float has not gone into the home badge yet.
        bool JumpBadgeDue()
        {
            if (!BSJumpRace.JumpWaits) return false;
            int seen = PlayerPrefs.GetInt(JumpBadgeKey, 0), step = BSJumpRace.Step;
            if (seen > step) { PlayerPrefs.SetInt(JumpBadgeKey, 0); seen = 0; }   // a new race
            return seen < step;
        }

        /// The race's float pops out beside its badge with "+1", goes in, and the badge punches out hard (BSUIBadgeWon.cs);
        /// then the race's page opens by itself as before to show the jump.
        System.Collections.IEnumerator JumpBadgeWon()
        {
            _jumpBadgeRun = true;
            PlayerPrefs.SetInt(JumpBadgeKey, BSJumpRace.Step);
            PlayerPrefs.Save();
            var badge = _menuRoot != null ? _menuRoot.transform.Find("EventJump") as RectTransform : null;
            yield return BadgeWon(badge, "jump_icon_hop", "jump_float_pad", "+1");
            yield return new WaitForSecondsRealtime(0.25f);
            _jumpBadgeRun = false;
        }

        void OnApplicationPause(bool away)
        {
            if (away) { _jumpAwaySince = DateTime.UtcNow; return; }
            if (_jumpAwaySince != default && DateTime.UtcNow - _jumpAwaySince >= JumpPushAway) _jumpPushLaunch = true;
        }
    }

    /// The Jump Race's own phone reminders, added to the game's (BSNotifications) while the race is in the build.
    static class BSJumpNotifications
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Join()
        {
            BSNotifications.FeatureEvents -= Add;
            BSNotifications.FeatureEvents += Add;
        }

        static void Add(DateTime now, List<(DateTime when, string title, string body)> events)
        {
            if (!BSJumpRace.Open) return;
            var left = BSJumpRace.EventLeft;
            // A new race each day: the next two.
            for (int d = 0; d < 2; d++)
                events.Add((BSNotifications.Daytime(now + left + TimeSpan.FromHours(24 * d)), "A new Jump Race has started! 🏝️",
                    $"Jump from float to float and win up to {BSJumpRace.PrizeOf(BSJumpRace.StageCount - 1):N0} coins!"));
            var state = BSJumpRace.State;
            // In the race: two hours before it ends.
            if (state == BSJumpRace.RunState.Active && BSJumpRace.Step > 0)
                BSNotifications.AddIfDay(events, now + left - TimeSpan.FromHours(2), "The Jump Race ends in 2 hours! ⏰",
                    $"You're on {BSJumpRace.Step}/{BSJumpRace.TotalSteps}. Jump to the prize before time runs out!");
            // Fallen in: when they may join again, if the race is still on then.
            if (state == BSJumpRace.RunState.Cooldown && BSJumpRace.CooldownLeft < left)
                BSNotifications.AddIfDay(events, now + BSJumpRace.CooldownLeft, "Ready to jump again! 🏝️", "The Jump Race is waiting. Join and reach the grand prize!");
        }
    }
}
