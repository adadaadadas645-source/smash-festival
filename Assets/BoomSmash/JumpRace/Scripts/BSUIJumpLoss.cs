using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The Jump Race's "Are You Sure?" step, as the user's reference: when a level is left, or "Continue?" is turned down, in
    /// a running race, the race's own home page badge with its levels done and a red cross, and that the race is lost with it.
    /// It comes after the Duck Race's and the balloon's warnings, or alone when they have nothing to lose (BSUIFail, BSUIGameMenu).
    public partial class BSUIController
    {
        readonly List<Text> _jumpLossCounts = new List<Text>();

        partial void FeatureLoss(ref bool has)
        {
            var gm = BSGameManager.Instance;
            if (gm != null && !gm.Reviewing && !JumpComingSoon && BSJumpRace.State == BSJumpRace.RunState.Active) has = true;
        }

        partial void BuildFeatureLoss(Transform info, bool exit)
        {
            var badge = MakeLostBadge(info, "JumpRace", "badge_jump", out var count);
            Center((RectTransform)badge.transform, new Vector2(0.5f, 0.60f), Vector2.zero, Vector2.zero);
            badge.transform.localScale = Vector3.one * 1.12f;
            _jumpLossCounts.Add(count);
            var say = MakeTxt(info, "JumpSay", "You will <color=#D9201A>lose</color> your race progress!", 44, Navy, TextAnchor.MiddleCenter, false);
            Center(say.rectTransform, new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(650f, 60f));
            say.resizeTextForBestFit = true;
            say.resizeTextMinSize = 28;
            say.resizeTextMaxSize = 44;
        }

        partial void DressFeatureLoss()
        {
            string done = $"{BSJumpRace.Step}/{BSJumpRace.TotalSteps}";
            foreach (var t in _jumpLossCounts) if (t != null) t.text = done;
        }
    }
}
