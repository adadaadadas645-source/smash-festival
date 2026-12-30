using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// A stage won, laid out as the flow in the user's video and in the style of the game's own Congratulations screen
    /// (the Duck Race's): on the prize island "Tap to Claim"; then "Congratulations!", the island with its chest, "You won!",
    /// the coins counting up, the player and the winners they share with, "Tap to Continue"; then the coins alone,
    /// "Tap to Claim"; then the home page with the coins flying into the counter, and the next stage's card.
    public partial class BSUIController
    {
        GameObject _jumpCongrats;
        RectTransform _jumpCgTitle, _jumpCgIsland, _jumpCgCoinsBox, _jumpCgGlow, _jumpCgTap;
        CanvasGroup _jumpCgDetails;
        Text _jumpCgWon, _jumpCgCount, _jumpCgShare, _jumpCgTapTxt, _jumpCgSignVal;
        Image _jumpCgPile, _jumpCgChest, _jumpCgMe;
        Image[] _jumpCgWinners = new Image[5];
        bool _jumpCgTapped;

        void BuildJumpCongrats(Transform root)
        {
            var dim = MakePanel(root, "JumpCongrats", null, new Color(0f, 0f, 0.04f, 0.97f), false);
            Stretch(dim.rectTransform, -4f, -4f, -4f, -4f);
            _jumpCongrats = dim.gameObject;
            var tap = _jumpCongrats.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => _jumpCgTapped = true);
            if (Fest("prize_bg_festival") != null)
            {
                var bg = MakeCoverBg(dim.transform, "prize_bg_festival", 850f / 1850f);
                bg.raycastTarget = false;
                bg.color = new Color(0.42f, 0.42f, 0.5f, 1f);
            }
            var mid = new Vector2(0.5f, 0.5f);

            var title = MakeTxt(dim.transform, "Title", "Congratulations!", 104, new Color(1f, 0.80f, 0.16f));
            _jumpCgTitle = title.rectTransform;
            title.gameObject.AddComponent<BSArcText>().bend = 0.4f;
            Center(_jumpCgTitle, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(1000f, 130f));

            // Everything that goes when the coins are left alone.
            var details = new GameObject("Details", typeof(RectTransform), typeof(CanvasGroup));
            details.transform.SetParent(dim.transform, false);
            Stretch(details.GetComponent<RectTransform>());
            _jumpCgDetails = details.GetComponent<CanvasGroup>();
            _jumpCgDetails.blocksRaycasts = false;

            // The prize island with its chest and the grand prize sign, as on the race.
            _jumpCgIsland = new GameObject("Island", typeof(RectTransform)).GetComponent<RectTransform>();
            _jumpCgIsland.SetParent(details.transform, false);
            Center(_jumpCgIsland, mid, new Vector2(0f, 470f), new Vector2(640f, 425f));
            var isl = MakeArt(_jumpCgIsland, "Stage", "Festival/jump_float_stage", Color.white);
            isl.raycastTarget = false;
            Stretch(isl.rectTransform);
            _jumpCgChest = MakeArt(_jumpCgIsland, "Chest", "Festival/jump_chest_1_open", Color.white);
            _jumpCgChest.raycastTarget = false;
            Center(_jumpCgChest.rectTransform, mid, new Vector2(0f, 34f), new Vector2(306f, 238f));
            var sign = MakeGrandSign(_jumpCgIsland, out _jumpCgSignVal);
            Center(sign, mid, new Vector2(-268f, 63f), new Vector2(233f, 212f));

            _jumpCgWon = MakeTxt(details.transform, "Won", "You won!", 80, Color.white);
            Center(_jumpCgWon.rectTransform, mid, new Vector2(0f, 130f), new Vector2(900f, 110f));

            // The coins, on their glow, counting up; they stay when the rest goes.
            _jumpCgCoinsBox = new GameObject("Coins", typeof(RectTransform)).GetComponent<RectTransform>();
            _jumpCgCoinsBox.SetParent(dim.transform, false);
            Center(_jumpCgCoinsBox, mid, new Vector2(0f, -70f), new Vector2(300f, 200f));
            var glow = MakeArt(_jumpCgCoinsBox, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.40f, 0.9f));
            glow.raycastTarget = false;
            _jumpCgGlow = glow.rectTransform;
            Center(_jumpCgGlow, mid, Vector2.zero, new Vector2(620f, 620f));
            _jumpCgPile = MakeArt(_jumpCgCoinsBox, "Pile", "Festival/coins_small", Color.white);
            _jumpCgPile.raycastTarget = false;
            Stretch(_jumpCgPile.rectTransform);
            _jumpCgCount = MakeTxt(_jumpCgCoinsBox, "N", "0", 84, Color.white);
            Center(_jumpCgCount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(500f, 100f));

            // The player, the words, and the winners they share with.
            var me = MakeJumpAvatarTile(details.transform, "Me", true, out _jumpCgMe);
            Center(me, mid, new Vector2(0f, -330f), new Vector2(180f, 180f));
            _jumpCgShare = MakeTxt(details.transform, "Share", "", 44, Color.white);
            Center(_jumpCgShare.rectTransform, mid, new Vector2(0f, -480f), new Vector2(980f, 70f));
            JFit(_jumpCgShare, 28);
            var fan = new GameObject("Winners", typeof(RectTransform)).GetComponent<RectTransform>();
            fan.SetParent(details.transform, false);
            Center(fan, mid, new Vector2(0f, -650f), new Vector2(700f, 200f));
            int[] order = { 0, 4, 1, 3, 2 }; // the ends first, so the middle ones are drawn over them
            foreach (int i in order)
            {
                float off = i - 2f;
                var tile = MakeJumpAvatarTile(fan, "Winner" + i, false, out _jumpCgWinners[i]);
                Center(tile, mid, new Vector2(off * 112f, -Mathf.Abs(off) * 14f + 10f), new Vector2(140f, 140f));
                tile.localRotation = Quaternion.Euler(0f, 0f, -off * 7f);
            }

            _jumpCgTapTxt = MakeTxt(dim.transform, "Tap", "Tap to Continue", 62, Color.white);
            _jumpCgTap = _jumpCgTapTxt.rectTransform;
            Center(_jumpCgTap, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(900f, 90f));
            ApplyJumpFont(_jumpCongrats);
            _jumpCongrats.SetActive(false);
        }

        /// Every stage; after the last one no next stage's card follows.
        IEnumerator JumpCongratsShow(int round, int coins, int winners)
        {
            int others = Mathf.Max(0, winners - 1);
            _jumpCgSignVal.text = BSJumpRace.PrizeOf(round - 1).ToString();
            _jumpCgChest.sprite = Fest($"jump_chest_{round}_open") ?? Fest("jump_chest_1_open");
            _jumpCgPile.sprite = Fest(PileOf(coins));
            _jumpCgPile.preserveAspect = true;
            _jumpCgMe.sprite = Fest("avatar_" + MyAvatar);
            _jumpCgShare.text = others > 0 ? $"You share the prize with {others} more winner{(others == 1 ? "" : "s")}!" : "The whole prize is yours!";
            var rng = new System.Random(BSJumpRace.Seed + 5);
            for (int i = 0; i < _jumpCgWinners.Length; i++)
            {
                _jumpCgWinners[i].sprite = Fest("avatar_" + PickRandomAvatar(rng));
                // As many as there are, up to five, from the middle out.
                int rank = i == 2 ? 0 : i == 1 ? 1 : i == 3 ? 2 : i == 0 ? 3 : 4;
                _jumpCgWinners[i].transform.parent.gameObject.SetActive(rank < Mathf.Min(5, others));
            }
            _jumpCgTapTxt.text = "Tap to Continue";
            _jumpCgCount.text = "0";
            _jumpCgDetails.alpha = 1f;
            // Laid out for a tall phone (2119 high); a shorter screen draws the column closer together.
            float f = _canvasRt != null ? Mathf.Clamp(_canvasRt.rect.height / 2119f, 0.84f, 1f) : 1f;
            _jumpCgIsland.anchoredPosition = new Vector2(0f, 470f * f);
            _jumpCgWon.rectTransform.anchoredPosition = new Vector2(0f, 130f * f);
            _jumpCgCoinsBox.anchoredPosition = new Vector2(0f, -60f * f);
            ((RectTransform)_jumpCgMe.transform.parent).anchoredPosition = new Vector2(0f, -350f * f);
            _jumpCgShare.rectTransform.anchoredPosition = new Vector2(0f, -495f * f);
            ((RectTransform)_jumpCgWinners[0].transform.parent.parent).anchoredPosition = new Vector2(0f, -655f * f);
            _jumpCgIsland.localScale = Vector3.one;

            var fan = (RectTransform)_jumpCgWinners[0].transform.parent.parent;
            var parts = new[] { _jumpCgTitle, _jumpCgIsland, _jumpCgWon.rectTransform, _jumpCgCoinsBox,
                (RectTransform)_jumpCgMe.transform.parent, _jumpCgShare.rectTransform, fan, _jumpCgTap };
            foreach (var p in parts) p.localScale = Vector3.zero;
            var tapGroup = Group(_jumpCgTap.gameObject);
            _jumpCgTapped = false;
            FadeIn(_jumpCongrats, ShadeIn);
            _jumpCongrats.transform.SetAsLastSibling();
            BSAudioManager.Instance?.PlayUi("unlock");
            if (_canvasRt != null) BSConfettiRain.Make(_canvasRt);

            // 1: everything comes in, one part after another; the coins count up.
            const float countFrom = 0.75f, countFor = 1.1f;
            bool rang = false;
            int shown = 0;
            for (float t = 0f; ; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                if (t > 0.3f && _jumpTrack.activeSelf) HideNow(_jumpTrack);
                for (int i = 0; i < parts.Length; i++) parts[i].localScale = Vector3.one * Popped(t - 0.1f - i * 0.12f);
                float k = Mathf.Clamp01((t - countFrom) / countFor);
                int n = Mathf.RoundToInt(coins * (1f - (1f - k) * (1f - k)));
                if (n != shown)
                {
                    shown = n;
                    _jumpCgCount.text = n.ToString();
                    BSAudioManager.Instance?.Tick();
                }
                if (k >= 1f && !rang) { rang = true; BSAudioManager.Instance?.PlayUi("win"); StartCoroutine(BounceRect(_jumpCgCoinsBox, 0.14f, 0.3f)); }
                _jumpCgGlow.localRotation = Quaternion.Euler(0f, 0f, t * 24f);
                tapGroup.alpha = 0.65f + 0.35f * Mathf.Sin(t * 4f);
                if (_jumpCgTapped && t > 1.2f) break;
                if (t <= 1.2f) _jumpCgTapped = false;
                yield return null;
            }
            _jumpCgCount.text = coins.ToString();
            BSAudioManager.Instance?.PlayUi("tap");

            // 2: the rest goes; the coins rise a little and wait alone for the claim.
            _jumpCgTapped = false;
            _jumpCgTapTxt.text = "Tap to Claim";
            var from = _jumpCgCoinsBox.anchoredPosition;
            for (float t = 0f; ; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / 0.35f), e = k * k * (3f - 2f * k);
                _jumpCgDetails.alpha = 1f - e;
                _jumpCgCoinsBox.anchoredPosition = Vector2.Lerp(from, new Vector2(0f, 120f), e);
                _jumpCgGlow.localRotation = Quaternion.Euler(0f, 0f, (t + 3f) * 24f);
                tapGroup.alpha = t < 0.35f ? e : 0.65f + 0.35f * Mathf.Sin(t * 4f);
                if (_jumpCgTapped && t > 0.45f) break;
                if (t <= 0.45f) _jumpCgTapped = false;
                yield return null;
            }

            // 3: home, the coins flying into the counter; then the next stage's card.
            BSJumpRace.TakePrize();
            BSGameManager.Instance?.ClaimPrize(new BSBackend.Prize { coins = coins }, "jump_race");
            if (_jumpTrack.activeSelf) HideNow(_jumpTrack);
            FadeOut(_jumpCongrats, ShadeOut);
            if (BSGameManager.Instance != null) FlyCoins(coins, BSGameManager.Instance.Coins);
            _jumpPrizing = false;
            // As in the video: the coins land in the counter, a moment on the home page, then the next stage's card.
            yield return new WaitForSecondsRealtime(2.8f);
            if (round < BSJumpRace.StageCount && BSJumpRace.State != BSJumpRace.RunState.Active && HomeIsFree()) OpenJumpUnlock(round);
        }

        /// The next stage's card (design 13): the stages done ticked, the new one bright, the later one locked.
        void OpenJumpUnlock(int round)
        {
            int next = Mathf.Clamp(round, 0, BSJumpRace.StageCount - 1);
            _jumpUnlockStage.text = $"Stage {next + 1}";
            _jumpUnlockLevels.text = $"{BSJumpRace.StepsOf(next)} Levels";
            _jumpUnlockPrize.text = $"{BSJumpRace.PrizeOf(next)} Grand Prize";
            // As on the reference: done stages ticked, the new one larger and glowing, the later ones locked; none greyed.
            for (int i = 0; i < 3; i++)
            {
                bool done = i < next, open = i == next;
                _jumpUnlockNodes[i].color = Color.white;
                _jumpUnlockNodes[i].rectTransform.localScale = Vector3.one;
                _jumpUnlockMarks[i].gameObject.SetActive(!open);
                _jumpUnlockMarks[i].sprite = Fest(done ? JumpArt("jump_icon_check", "icon_check") : JumpArt("jump_icon_lock", "btn_booster_locked"));
                _jumpUnlockMarks[i].rectTransform.sizeDelta = done ? new Vector2(88f, 88f) : new Vector2(76f, 98f);
            }
            _jumpUnlockGlow.rectTransform.anchoredPosition = new Vector2(_jumpUnlockNodes[next].rectTransform.anchoredPosition.x, _jumpUnlockGlow.rectTransform.anchoredPosition.y);
            // The whole card fits a shorter screen: its crown to its bottom is about 1912 units on a 1080 wide one.
            float fit = _canvasRt != null ? Mathf.Min(1f, (_canvasRt.rect.height - 40f) / 1912f) : 1f;
            _jumpUnlockCard.localScale = new Vector3(fit, fit, 1f);
            _jumpUnlockCard.anchoredPosition = new Vector2(0f, -110f * fit);
            _pendingJumpCoins = 0;
            OpenCard(_jumpUnlock);
            _jumpUnlock.transform.SetAsLastSibling();
        }
    }
}
