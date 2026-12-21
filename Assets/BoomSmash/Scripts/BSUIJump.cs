using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Jump Rush UI: home screen left badge, Intro/Cooldown modal with clickable stage chests,
    /// 100-player matchmaking pyramid with light haptic ticks, 7-trampoline race track with
    /// win-jump & fall-into-sea animations, and visual info overlay.
    public partial class BSUIController
    {
        // Flip to false when Jump Rush is ready to open publicly
        const bool JumpComingSoon = true;

        GameObject _jumpIntro, _jumpMatch, _jumpTrack, _jumpInfo;
        Text _jumpBadgeTxt;
        Image _jumpBadgePill;

        // Intro / Cooldown modal refs
        Text _jumpIntroTimerTxt, _jumpIntroSignVal, _jumpIntroDescTxt, _jumpIntroCoolTxt;
        GameObject _jumpIntroStartBtn, _jumpIntroCoolPill;
        Material _jumpSeaWater;
        RectTransform _jumpIsland;
        Vector2 _jumpIslandRest;
        Image[] _jumpStageFrames;
        RectTransform[] _jumpStageChests;
        RectTransform _jumpPeek;
        Image _jumpPeekCoins;
        Text _jumpPeekVal;
        int _jumpPeekIdx = -1;

        // Matchmaking refs
        Text _jumpMatchStageTxt, _jumpMatchSignVal, _jumpMatchCountTxt, _jumpMatchTapTxt;
        Image _jumpMatchOpenChest;
        RectTransform[] _jumpMatchTiles;
        Image[] _jumpMatchAvatars;
        bool _jumpMatchReady;

        // Track refs
        Text _jumpTrackStageTxt, _jumpTrackLvlTxt, _jumpTrackPlTxt, _jumpTrackTimerTxt, _jumpTrackSignVal;
        Image _jumpTrackOpenChest;
        RectTransform _jumpTrackBoard;
        RectTransform[] _jumpPads;
        RectTransform _jumpStartPier, _jumpStageNode;
        RectTransform _jumpMyToken;
        Image _jumpMyAvatar;
        readonly List<RectTransform> _jumpBotTokens = new List<RectTransform>();
        readonly List<Image> _jumpBotAvatars = new List<Image>();
        GameObject _jumpTrackCloseBtn, _jumpTrackFooter, _jumpTrackRetryBtn;
        Text _jumpTrackFooterMsg, _jumpTrackTapTxt;
        bool _jumpTrackTapToClose, _jumpTrackTapOpensCooldown;

        // Info refs
        Text _jumpInfoPrizeTxt;
        Image _jumpInfoOpenChest;

        bool _jumpBusy;
        float _jumpAutoWait;
        int _jumpLastSec = -1;
        Coroutine _jumpAnim;

        static readonly Vector2[] JumpPadPos =
        {
            new Vector2( 130f, -470f), // Step 1
            new Vector2(-135f, -355f), // Step 2
            new Vector2( 145f, -240f), // Step 3
            new Vector2(-145f, -125f), // Step 4
            new Vector2( 135f,  -10f), // Step 5
            new Vector2(-125f,  100f), // Step 6
            new Vector2( 110f,  205f), // Step 7
        };

        static readonly Vector2 JumpPierPos = new Vector2(0f, -665f);
        static readonly Vector2 JumpStagePos = new Vector2(0f, 385f);

        // ------------------------------------------------------------------ Build

        void BuildJumpUi(Transform root)
        {
            var badge = _menuRoot.transform.Find("EventJump");
            if (badge != null)
            {
                _jumpBadgePill = badge.Find("Pill").GetComponent<Image>();
                _jumpBadgeTxt = badge.Find("Pill/Txt").GetComponent<Text>();
                if (JumpComingSoon)
                {
                    var cg = badge.gameObject.GetComponent<CanvasGroup>() ?? badge.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0.72f;
                    var lockArt = MakeArt(badge, "Lock", "Festival/btn_booster_locked", Color.white);
                    lockArt.raycastTarget = false;
                    Place(lockArt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(92f, 92f));
                    lockArt.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
                    lockArt.transform.SetAsLastSibling();
                    _jumpBadgeTxt.resizeTextForBestFit = true;
                    _jumpBadgeTxt.resizeTextMinSize = 18;
                    _jumpBadgeTxt.resizeTextMaxSize = 24;
                    _jumpBadgeTxt.text = "Coming Soon";
                }
            }

            BuildJumpIntro(root);
            BuildJumpMatch(root);
            BuildJumpTrack(root);
            BuildJumpInfo(root);
        }

        void BuildJumpIntro(Transform root)
        {
            var dim = MakePanel(root, "JumpIntro", null, new Color(0f, 0f, 0f, 0.74f), false);
            Stretch(dim.rectTransform);
            _jumpIntro = dim.gameObject;

            // Tap backdrop to hide tooltip
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(HideJumpPeek);

            // Outer modal root (named "Panel" so OpenCard's Rise animation finds it)
            var outer = MakePanel(dim.transform, "Panel", null, Color.clear, false);
            outer.raycastTarget = false;
            Center(outer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(936f, 1460f));

            // Inner clipped card using exact frame-hole mask (zero corner bleed behind the 4 gold corner stars!)
            var clip = MakeArt(outer.transform, "Clip", "Festival/jump_modal_mask", Color.white, false);
            Stretch(clip.rectTransform);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            // Live sunny sky + animated turquoise sea (same wave shader architecture as Duck Race!)
            var bg = MakeArt(clip.transform, "Bg", "Festival/jump_modal_sea", Color.white, false);
            Center(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(975f, 1300f));
            var seaShader = Resources.Load<Shader>("Shaders/JumpSeaWater");
            if (seaShader != null)
            {
                _jumpSeaWater = new Material(seaShader);
                var seaMask = Fest("jump_modal_sea_mask");
                if (seaMask != null) _jumpSeaWater.SetTexture("_MaskTex", seaMask.texture);
                var waterTex = Resources.Load<Texture2D>("Gameplay/tex_water");
                if (waterTex != null) _jumpSeaWater.SetTexture("_WaterTex", waterTex);
                bg.material = _jumpSeaWater;
            }

            // Tap inside card to hide peek bubble
            var bgBtn = bg.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(HideJumpPeek);

            // Floating golden festival prize island (bobs & tilts on live sea waves, with ripple rings around its base)
            var island = MakeArt(clip.transform, "PrizeIsland", "Festival/jump_prize_island", Color.white);
            _jumpIsland = island.rectTransform;
            _jumpIslandRest = new Vector2(0f, 180f);
            Center(_jumpIsland, new Vector2(0.5f, 0.5f), _jumpIslandRest, new Vector2(540f, 540f));

            // Grand prize sign anchored to the floating island so it rides the waves together with the island
            var sign = MakeGrandSign(_jumpIsland, out _jumpIntroSignVal);
            Center(sign, new Vector2(0.5f, 0.5f), new Vector2(-218f, 34f), new Vector2(198f, 180f));

            // 4K HD Royal-blue stages + description panel (clean margins inside frame, cleanly below stage steps)
            var infoBox = MakeArt(clip.transform, "InfoBox", "Festival/jump_info_panel", Color.white, false);
            Center(infoBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 398f), new Vector2(766f, 316f));

            // 3 Stage slots aligned over the 3 arched recesses of jump_info_panel (chests perched cleanly on top)
            _jumpStageFrames = new Image[3];
            _jumpStageChests = new RectTransform[3];
            float[] xs = { -232f, 0f, 232f };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var slot = MakeArt(infoBox.transform, "Stage" + (i + 1), "Festival/jump_stage_active", Color.white, false);
                Center(slot.rectTransform, new Vector2(0.5f, 1f), new Vector2(xs[i], -68f), new Vector2(232f, 138f));
                slot.raycastTarget = true;
                _jumpStageFrames[i] = slot;

                var chest = MakeArt(slot.transform, "Chest", "Festival/jump_chest_" + (i + 1), Color.white);
                Center(chest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(136f, 110f));
                _jumpStageChests[i] = chest.rectTransform;

                var lbl = MakeTxt(slot.transform, "Label", "Stage " + (i + 1), 27, Color.white);
                Center(lbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(204f, 36f));

                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    BSAudioManager.Instance?.PlayUi("tap");
                    ToggleJumpPeek(idx);
                });
            }

            // Description text in the lower royal-blue zone of jump_info_panel
            _jumpIntroDescTxt = MakeTxt(infoBox.transform, "Desc",
                "Beat 7 levels in a row on your first try to unlock the next stages and win bigger rewards!",
                28, Color.white);
            Center(_jumpIntroDescTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(690f, 122f));
            _jumpIntroDescTxt.resizeTextForBestFit = true;
            _jumpIntroDescTxt.resizeTextMinSize = 22;
            _jumpIntroDescTxt.resizeTextMaxSize = 28;

            // Cooldown pill straddling the bottom border of infoBox (matching reference)
            var coolPill = MakeBar(infoBox.transform, "CoolTimer", "ui_timer");
            Center(coolPill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(264f, 64f));
            var cClk = MakeClock(coolPill.transform);
            Center(cClk.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(46f, 46f));
            _jumpIntroCoolTxt = MakeTxt(coolPill.transform, "Txt", "29m 59s", 32, Color.white);
            Stretch(_jumpIntroCoolTxt.rectTransform, 62, 0, 12, 0);
            _jumpIntroCoolPill = coolPill.gameObject;

            // Green Start button cleanly above the bottom gold border (bottom=106px > 90px frame thickness)
            var startBtn = MakeBarBtn(clip.transform, "StartBtn", "btn_green_large", "Start", 52, OnJumpStartClicked);
            Center(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 164f), new Vector2(440f, 116f));
            _jumpIntroStartBtn = startBtn.gameObject;

            // 4K HD Reward peek tooltip bubble (pointer tail aims right at the clicked chest, never covering it)
            var peek = MakeArt(clip.transform, "Peek", "Festival/jump_peek_bubble", Color.white, true);
            Center(peek.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 700f), new Vector2(196f, 196f));
            _jumpPeekCoins = MakeArt(peek.transform, "Coins", "Festival/coins_medium", Color.white);
            Center(_jumpPeekCoins.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(118f, 90f));
            _jumpPeekVal = MakeTxt(peek.transform, "Val", "1500", 34, new Color(1f, 0.86f, 0.22f));
            Center(_jumpPeekVal.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(156f, 42f));
            _jumpPeek = peek.rectTransform;
            _jumpPeek.gameObject.SetActive(false);

            // 4K HD Gold modal frame overlay (sits over Clip edges, under TitleBanner & Close button)
            var frame = MakeArt(outer.transform, "Frame", "Festival/jump_modal_frame", Color.white, false);
            Stretch(frame.rectTransform);
            frame.raycastTarget = false;

            // Title banner
            var titleBg = MakeArt(outer.transform, "TitleBanner", "Festival/ui_popup_title", Color.white);
            Center(titleBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(650f, 158f));
            var titleTxt = MakeTxt(titleBg.transform, "Title", "Jump Rush", 60, new Color(1f, 0.92f, 0.36f));
            Stretch(titleTxt.rectTransform, 20, 14, 20, 10);

            // Event countdown pill tucked cleanly onto top border under title (never touching tent star)
            var timerPill = MakeBar(outer.transform, "EventTimer", "ui_timer");
            Center(timerPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(236f, 52f));
            var clk = MakeClock(timerPill.transform);
            Center(clk.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(40f, 40f));
            _jumpIntroTimerTxt = MakeTxt(timerPill.transform, "Txt", "23h 59m", 28, Color.white);
            Stretch(_jumpIntroTimerTxt.rectTransform, 54, 0, 10, 0);

            // Close button
            var close = MakeArtBtn(outer.transform, "Close", "btn_close", () => CloseCard(_jumpIntro));
            Center(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-18f, -20f), new Vector2(102f, 102f));

            _jumpIntro.SetActive(false);
        }

        void BuildJumpMatch(Transform root)
        {
            var dim = MakePanel(root, "JumpMatch", null, new Color(0.01f, 0.03f, 0.10f, 0.92f), false);
            Stretch(dim.rectTransform);
            _jumpMatch = dim.gameObject;

            var tapBg = dim.gameObject.AddComponent<Button>();
            tapBg.transition = Selectable.Transition.None;
            tapBg.onClick.AddListener(OnJumpMatchTap);

            _jumpMatchStageTxt = MakeTxt(dim.transform, "StageTitle", "Stage 1", 86, new Color(1f, 0.82f, 0.18f));
            Center(_jumpMatchStageTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(700f, 120f));

            // Floating Festival Prize Stage + open chest + grand sign
            var stage = MakeArt(dim.transform, "Stage", "Festival/jump_prize_stage", Color.white);
            Center(stage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(640f, 426f));

            _jumpMatchOpenChest = MakeArt(stage.transform, "OpenChest", "Festival/jump_chest_1_open", Color.white);
            Center(_jumpMatchOpenChest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(310f, 240f));

            var sign = MakeGrandSign(stage.transform, out _jumpMatchSignVal);
            Center(sign, new Vector2(0.5f, 0.5f), new Vector2(-255f, 70f), new Vector2(230f, 210f));

            // "Finding players at your level 0/100"
            var findTxt = MakeTxt(dim.transform, "FindLbl", "Finding players at your level", 46, Color.white);
            Center(findTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(960f, 74f));

            _jumpMatchCountTxt = MakeTxt(dim.transform, "CountLbl", "0/100", 54, new Color(1f, 0.90f, 0.30f));
            Center(_jumpMatchCountTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(400f, 74f));

            // 19-avatar pyramid (rows: 6, 5, 4, 3, 1 -> player at bottom center)
            var grid = new GameObject("Pyramid", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(dim.transform, false);
            Center(grid, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(900f, 480f));

            int[] rowCounts = { 6, 5, 4, 3, 1 };
            _jumpMatchTiles = new RectTransform[19];
            _jumpMatchAvatars = new Image[19];
            int k = 0;
            for (int r = 0; r < rowCounts.Length; r++)
            {
                int cnt = rowCounts[r];
                float spacing = 132f;
                float startX = -(cnt - 1) * spacing * 0.5f;
                float y = 175f - r * 92f;
                for (int c = 0; c < cnt; c++)
                {
                    bool isMe = (k == 18);
                    var tile = MakeJumpAvatarTile(grid, "Tile" + k, isMe, out var avImg);
                    float sz = isMe ? 132f : 122f;
                    Center(tile, new Vector2(0.5f, 0.5f), new Vector2(startX + c * spacing, y), new Vector2(sz, sz));
                    _jumpMatchTiles[k] = tile;
                    _jumpMatchAvatars[k] = avImg;
                    k++;
                }
            }

            _jumpMatchTapTxt = MakeTxt(dim.transform, "TapContinue", "Tap to Continue", 48, Color.white);
            Center(_jumpMatchTapTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(700f, 80f));
            _jumpMatchTapTxt.gameObject.SetActive(false);

            _jumpMatch.SetActive(false);
        }

        void BuildJumpTrack(Transform root)
        {
            var page = new GameObject("JumpTrack", typeof(RectTransform));
            page.transform.SetParent(root, false);
            Stretch(page.GetComponent<RectTransform>());
            _jumpTrack = page;

            MakeCoverBg(page.transform, "jump_track_bg", 850f / 1850f);

            // Board container (centered 1080x1920 play space)
            _jumpTrackBoard = new GameObject("Board", typeof(RectTransform)).GetComponent<RectTransform>();
            _jumpTrackBoard.SetParent(page.transform, false);
            Center(_jumpTrackBoard, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 1920f));

            // Finish line: Golden Festival Prize Stage
            var stageImg = MakeArt(_jumpTrackBoard, "PrizeStage", "Festival/jump_prize_stage", Color.white);
            Center(stageImg.rectTransform, new Vector2(0.5f, 0.5f), JumpStagePos, new Vector2(560f, 372f));
            _jumpStageNode = stageImg.rectTransform;

            _jumpTrackOpenChest = MakeArt(stageImg.transform, "OpenChest", "Festival/jump_chest_1_open", Color.white);
            Center(_jumpTrackOpenChest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(268f, 208f));

            var sign = MakeGrandSign(stageImg.transform, out _jumpTrackSignVal);
            Center(sign, new Vector2(0.5f, 0.5f), new Vector2(-235f, 55f), new Vector2(204f, 186f));

            // 7 floating festival trampolines (draw top-to-bottom so nearer pads overlap farther ones naturally)
            _jumpPads = new RectTransform[BSJumpRace.TotalSteps];
            for (int i = BSJumpRace.TotalSteps - 1; i >= 0; i--)
            {
                float scale = Mathf.Lerp(1.06f, 0.78f, i / 6f);
                var pad = MakeArt(_jumpTrackBoard, "Pad" + (i + 1), "Festival/jump_pad", Color.white);
                Center(pad.rectTransform, new Vector2(0.5f, 0.5f), JumpPadPos[i], new Vector2(276f * scale, 184f * scale));
                _jumpPads[i] = pad.rectTransform;
            }

            // Bottom start pier
            var pier = MakeArt(_jumpTrackBoard, "StartPier", "Festival/jump_start_pier", Color.white);
            Center(pier.rectTransform, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(460f, 268f));
            _jumpStartPier = pier.rectTransform;

            // Avatar tokens layer (above pads & pier)
            var tokens = new GameObject("Tokens", typeof(RectTransform)).GetComponent<RectTransform>();
            tokens.SetParent(_jumpTrackBoard, false);
            Stretch(tokens);

            for (int i = 0; i < 8; i++)
            {
                var t = MakeJumpAvatarTile(tokens, "Bot" + i, false, out var av);
                Center(t, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(92f, 92f));
                _jumpBotTokens.Add(t);
                _jumpBotAvatars.Add(av);
            }

            _jumpMyToken = MakeJumpAvatarTile(tokens, "MyToken", true, out _jumpMyAvatar);
            Center(_jumpMyToken, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(114f, 114f));

            // Header UI (top safe area)
            var infoBtn = MakeArtBtn(page.transform, "InfoBtn", "btn_info", OpenJumpInfo);
            Place(infoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(30f, -118f), new Vector2(104f, 104f));

            var titleTxt = MakeTxt(page.transform, "Title", "Jump Rush", 72, new Color(1f, 0.86f, 0.20f));
            Center(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(680f, 100f));

            var closeBtn = MakeArtBtn(page.transform, "CloseBtn", "btn_close", OnJumpTrackClose);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-30f, -118f), new Vector2(104f, 104f));
            _jumpTrackCloseBtn = closeBtn.gameObject;

            // Stage pill + Levels / Players cards
            var statsBox = MakePanel(page.transform, "StatsBox", _roundedSprite, new Color(0.08f, 0.24f, 0.72f, 0.92f), true);
            Center(statsBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(720f, 152f));
            var statsRim = statsBox.gameObject.AddComponent<Outline>();
            statsRim.effectColor = new Color(0.98f, 0.78f, 0.16f);
            statsRim.effectDistance = new Vector2(4f, -4f);

            var stagePill = MakePanel(statsBox.transform, "StagePill", _pillSprite, new Color(0.98f, 0.76f, 0.12f), true);
            Center(stagePill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(260f, 54f));
            _jumpTrackStageTxt = MakeTxt(stagePill.transform, "Txt", "Stage 1", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_jumpTrackStageTxt.rectTransform);

            _jumpTrackLvlTxt = MakeStatCard(statsBox.transform, "Levels", -166f, "Levels", "0/7");
            _jumpTrackPlTxt = MakeStatCard(statsBox.transform, "Players", 166f, "Players", "100/100");

            var trackTimer = MakeBar(statsBox.transform, "Timer", "ui_timer");
            Center(trackTimer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -16f), new Vector2(246f, 56f));
            var tClk = MakeClock(trackTimer.transform);
            Center(tClk.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(42f, 42f));
            _jumpTrackTimerTxt = MakeTxt(trackTimer.transform, "Txt", "23h 59m", 28, Color.white);
            Stretch(_jumpTrackTimerTxt.rectTransform, 54, 0, 12, 0);

            // Footer for win / fail ("Try Again" or "Tap to Continue")
            var footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(page.transform, false);
            Stretch(footer.GetComponent<RectTransform>());
            var footTap = footer.AddComponent<Button>();
            footTap.transition = Selectable.Transition.None;
            footTap.onClick.AddListener(OnJumpFooterTap);

            var footShade = MakePanel(footer.transform, "Shade", null, new Color(0f, 0.04f, 0.14f, 0.65f), false);
            Place(footShade.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1200f, 340f));

            _jumpTrackFooterMsg = MakeTxt(footer.transform, "Msg", "", 48, new Color(1f, 0.90f, 0.28f));
            Center(_jumpTrackFooterMsg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(920f, 76f));

            var retryBtn = MakeBarBtn(footer.transform, "RetryBtn", "btn_green_large", "Try Again", 58, OnJumpRetryClicked);
            Center(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(520f, 152f));
            _jumpTrackRetryBtn = retryBtn.gameObject;

            _jumpTrackTapTxt = MakeTxt(footer.transform, "TapTxt", "Tap to Continue", 46, Color.white);
            Center(_jumpTrackTapTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 126f), new Vector2(700f, 74f));

            _jumpTrackFooter = footer;
            _jumpTrackFooter.SetActive(false);

            _jumpTrack.SetActive(false);
        }

        void BuildJumpInfo(Transform root)
        {
            var dim = MakePanel(root, "JumpInfo", null, new Color(0.01f, 0.03f, 0.10f, 0.92f), false);
            Stretch(dim.rectTransform);
            _jumpInfo = dim.gameObject;

            var btn = dim.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => FadeOut(_jumpInfo, ShadeOut));

            var title = MakeTxt(dim.transform, "Title", "Jump Rush", 82, new Color(1f, 0.84f, 0.18f));
            Center(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(760f, 110f));

            // Step 1: 100 players
            var avGroup = new GameObject("AvGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            avGroup.SetParent(dim.transform, false);
            Center(avGroup, new Vector2(0.5f, 1f), new Vector2(-210f, -430f), new Vector2(360f, 170f));
            string[] sampleAvs = { "flamingo", "crab", "dolphin", "seagull", "parrot" };
            for (int i = 0; i < 5; i++)
            {
                var t = MakeJumpAvatarTile(avGroup, "S" + i, i == 3, out var img);
                img.sprite = Fest("avatar_" + sampleAvs[i]);
                Center(t, new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 62f, i % 2 == 0 ? 22f : -18f), new Vector2(92f, 92f));
            }
            var s1 = MakeTxt(dim.transform, "S1", "Start with 100 players", 38, Color.white);
            Center(s1.rectTransform, new Vector2(0.5f, 1f), new Vector2(-210f, -560f), new Vector2(440f, 64f));

            // Arrow 1 -> 2
            var ar1 = MakeArt(dim.transform, "Ar1", "Festival/info_arrow", Color.white);
            Center(ar1.rectTransform, new Vector2(0.5f, 1f), new Vector2(180f, -460f), new Vector2(120f, 120f));
            ar1.rectTransform.localEulerAngles = new Vector3(0f, 0f, -20f);

            // Step 2: Beat 7 levels
            var pad = MakeArt(dim.transform, "Pad", "Festival/jump_pad", Color.white);
            Center(pad.rectTransform, new Vector2(0.5f, 1f), new Vector2(210f, -660f), new Vector2(250f, 168f));
            var s2 = MakeTxt(dim.transform, "S2", "Beat 7 levels in a row!", 38, Color.white);
            Center(s2.rectTransform, new Vector2(0.5f, 1f), new Vector2(210f, -790f), new Vector2(440f, 64f));

            // Arrow 2 -> 3
            var ar2 = MakeArt(dim.transform, "Ar2", "Festival/info_arrow", Color.white);
            Center(ar2.rectTransform, new Vector2(0.5f, 1f), new Vector2(200f, -920f), new Vector2(110f, 110f));
            ar2.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            // Step 3: Win share of grand prize
            var stage = MakeArt(dim.transform, "Stage", "Festival/jump_prize_stage", Color.white);
            Center(stage.rectTransform, new Vector2(0.5f, 1f), new Vector2(-210f, -980f), new Vector2(360f, 240f));
            _jumpInfoOpenChest = MakeArt(stage.transform, "Chest", "Festival/jump_chest_1_open", Color.white);
            Center(_jumpInfoOpenChest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(170f, 132f));
            _jumpInfoPrizeTxt = MakeTxt(dim.transform, "S3", "Win your share of\n1500 coins!", 38, Color.white);
            Center(_jumpInfoPrizeTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(-210f, -1160f), new Vector2(440f, 100f));

            // Step 4: 3 stages row
            float[] cx = { -260f, 0f, 260f };
            for (int i = 0; i < 3; i++)
            {
                var ch = MakeArt(dim.transform, "IChest" + i, "Festival/jump_chest_" + (i + 1), Color.white);
                Center(ch.rectTransform, new Vector2(0.5f, 1f), new Vector2(cx[i], -1340f), new Vector2(156f, 126f));
            }
            var s4 = MakeTxt(dim.transform, "S4", "Advance to next stages for bigger rewards!", 36, Color.white);
            Center(s4.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1450f), new Vector2(920f, 64f));

            // Step 5: Lose a level warning
            var bh = MakeArt(dim.transform, "BrokenHeart", "Festival/icon_heart_broken", Color.white);
            Center(bh.rectTransform, new Vector2(0.5f, 1f), new Vector2(-280f, -1580f), new Vector2(118f, 118f));
            var s5 = MakeTxt(dim.transform, "S5", "Lose a level and you lose\nthe challenge!", 36, Color.white, TextAnchor.MiddleLeft);
            Center(s5.rectTransform, new Vector2(0.5f, 1f), new Vector2(110f, -1580f), new Vector2(600f, 104f));

            var tap = MakeTxt(dim.transform, "Tap", "Tap to Continue", 48, Color.white);
            Center(tap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 80f));

            _jumpInfo.SetActive(false);
        }

        RectTransform MakeGrandSign(Transform parent, out Text valTxt)
        {
            var sign = MakeArt(parent, "GrandSign", "Festival/jump_sign_grand", Color.white);
            var hdr = MakeTxt(sign.transform, "Hdr", "GRAND PRIZE", 20, new Color(1f, 0.94f, 0.62f));
            Center(hdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-6f, 28f), new Vector2(168f, 30f));
            hdr.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);

            var coin = MakeArt(sign.transform, "Coin", "Festival/icon_coin", Color.white);
            Center(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-46f, -6f), new Vector2(40f, 40f));

            valTxt = MakeTxt(sign.transform, "Val", "1500", 33, Color.white, TextAnchor.MiddleLeft);
            Center(valTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(26f, -3f), new Vector2(108f, 44f));
            valTxt.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
            return sign.rectTransform;
        }

        RectTransform MakeJumpAvatarTile(Transform parent, string name, bool isMe, out Image avatarImg)
        {
            var frame = MakeArt(parent, name, isMe ? "Festival/ui_avatar_selected" : "Festival/ui_avatar_frame", Color.white);
            var av = MakeArt(frame.transform, "Av", "Festival/avatar_seagull", Color.white);
            Stretch(av.rectTransform, 12, 12, 12, 12);
            av.raycastTarget = false;
            frame.raycastTarget = false;
            avatarImg = av;
            return frame.rectTransform;
        }

        Text MakeStatCard(Transform parent, string name, float x, string label, string val)
        {
            var card = MakePanel(parent, name, _roundedSprite, new Color(0.95f, 0.97f, 1f), true);
            Center(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -6f), new Vector2(304f, 94f));
            var l = MakeTxt(card.transform, "Lbl", label, 26, Navy, TextAnchor.MiddleCenter, false);
            Center(l.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(260f, 34f));
            var v = MakeTxt(card.transform, "Val", val, 40, Navy, TextAnchor.MiddleCenter, false);
            Center(v.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(260f, 48f));
            return v;
        }

        // ------------------------------------------------------------------ Update / Tick

        void TickJump()
        {
            if (_jumpIntro == null) return;
            if (_jumpIntro.activeSelf) MoveJumpSea();

            int sec = Mathf.FloorToInt(Time.unscaledTime);
            if (sec != _jumpLastSec)
            {
                _jumpLastSec = sec;
                RefreshJumpTimers();
            }

            // Auto-open track on returning to Home if a win-jump or fall-into-sea animation is waiting
            if (JumpComingSoon) return;
            bool wants = (BSJumpRace.JumpWaits || BSJumpRace.PendingFall)
                         && !_jumpBusy && !_cupRising && !_balComing
                         && BSBackend.RaceEnded == null && HomeIsFree();
            _jumpAutoWait = wants ? _jumpAutoWait + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
            if (_jumpAutoWait >= 0.45f)
            {
                _jumpAutoWait = 0f;
                OpenJumpTrack(autoPlay: true);
            }
        }

        void MoveJumpSea()
        {
            float t = Time.unscaledTime;
            float up = Swell(0f, 2.8f, t);
            float tilt = Swell(0.08f, 2.8f, t) - Swell(-0.08f, 2.8f, t);
            float drift = Mathf.Sin(t * 0.72f) * 5f;

            if (_jumpIsland != null)
            {
                _jumpIsland.anchoredPosition = _jumpIslandRest + new Vector2(drift, up * 11f);
                _jumpIsland.localRotation = Quaternion.Euler(0f, 0f, tilt * 5.5f);
            }

            if (_jumpSeaWater != null)
            {
                _jumpSeaWater.SetFloat("_T", t);
                // Island waterline in jump_modal_sea pixels (1086 x 1448) for concentric spreading wave rings
                _jumpSeaWater.SetVector("_Island", new Vector4(543f + drift * 1.1f, 825f - up * 6f, 490f, 0f));
            }

            if (_jumpStageChests != null)
            {
                int stage = BSJumpRace.Stage;
                for (int i = 0; i < _jumpStageChests.Length; i++)
                {
                    if (_jumpStageChests[i] == null) continue;
                    float baseY = (i == stage) ? 18f : 8f;
                    float bob = Mathf.Sin(t * 2.1f + i * 1.35f) * 3.5f;
                    _jumpStageChests[i].anchoredPosition = new Vector2(0f, baseY + bob);
                }
            }
        }

        void RefreshJumpTimers()
        {
            var state = BSJumpRace.State;
            string evTxt = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);
            string coolTxt = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);

            if (_jumpBadgeTxt != null)
            {
                if (JumpComingSoon)
                {
                    _jumpBadgeTxt.text = "Coming Soon";
                    _jumpBadgePill.sprite = Fest("ui_badge_label");
                    _jumpBadgeTxt.color = Brown;
                }
                else if (state == BSJumpRace.RunState.Active)
                {
                    _jumpBadgeTxt.text = $"{BSJumpRace.Step}/{BSJumpRace.TotalSteps}";
                    _jumpBadgePill.sprite = Fest("ui_badge_label_green");
                    _jumpBadgeTxt.color = Color.white;
                }
                else if (state == BSJumpRace.RunState.Cooldown)
                {
                    _jumpBadgeTxt.text = coolTxt;
                    _jumpBadgePill.sprite = Fest("ui_badge_label");
                    _jumpBadgeTxt.color = Brown;
                }
                else
                {
                    _jumpBadgeTxt.text = evTxt;
                    _jumpBadgePill.sprite = Fest("ui_badge_label");
                    _jumpBadgeTxt.color = Brown;
                }
            }

            if (_jumpIntro.activeSelf)
            {
                _jumpIntroTimerTxt.text = evTxt;
                if (state == BSJumpRace.RunState.Cooldown)
                {
                    _jumpIntroCoolTxt.text = coolTxt;
                }
                else if (_jumpIntroCoolPill.activeSelf)
                {
                    // Cooldown just finished while modal was open -> flip back to Start!
                    RefreshJumpIntro();
                }
            }

            if (_jumpTrack.activeSelf)
                _jumpTrackTimerTxt.text = evTxt;
        }

        // ------------------------------------------------------------------ Opening / Navigation

        void OpenJump()
        {
            if (JumpComingSoon)
            {
                ShowToast("Jump Rush is coming soon!");
                return;
            }
            var state = BSJumpRace.State;
            if (state == BSJumpRace.RunState.Active || BSJumpRace.PendingFall)
            {
                OpenJumpTrack(autoPlay: BSJumpRace.JumpWaits || BSJumpRace.PendingFall);
            }
            else
            {
                RefreshJumpIntro();
                OpenCard(_jumpIntro);
            }
        }

        void RefreshJumpIntro()
        {
            HideJumpPeek();
            int stage = BSJumpRace.Stage;
            bool cooldown = BSJumpRace.State == BSJumpRace.RunState.Cooldown;

            _jumpIntroSignVal.text = BSJumpRace.GrandPrize.ToString();
            _jumpIntroTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);

            for (int i = 0; i < 3; i++)
            {
                bool cur = (i == stage);
                _jumpStageFrames[i].color = cur ? Color.white : new Color(1f, 1f, 1f, 0f);
                _jumpStageFrames[i].rectTransform.localScale = Vector3.one * (cur ? 1.08f : 1f);
                _jumpStageChests[i].localScale = Vector3.one * (cur ? 1.14f : 0.92f);
                _jumpStageChests[i].anchoredPosition = new Vector2(0f, cur ? 18f : 8f);
            }

            if (cooldown)
            {
                _jumpIntroDescTxt.text = "Challenge failed. Next Jump Rush starts in:";
                _jumpIntroCoolTxt.text = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);
                _jumpIntroCoolPill.SetActive(true);
                _jumpIntroStartBtn.SetActive(false);
            }
            else
            {
                _jumpIntroDescTxt.text = "Beat 7 levels in a row on your first try to unlock the next stages and win bigger rewards!";
                _jumpIntroCoolPill.SetActive(false);
                _jumpIntroStartBtn.SetActive(true);
            }
        }

        void ToggleJumpPeek(int idx)
        {
            if (_jumpPeek.gameObject.activeSelf && _jumpPeekIdx == idx)
            {
                HideJumpPeek();
                return;
            }
            _jumpPeekIdx = idx;
            float[] xs = { -232f, 0f, 232f };
            string[] piles = { "coins_small", "coins_medium", "coins_large" };
            _jumpPeekCoins.sprite = Fest(piles[idx]);
            _jumpPeekVal.text = BSJumpRace.PrizeOf(idx).ToString();
            _jumpPeek.anchoredPosition = new Vector2(xs[idx], 700f);
            _jumpPeek.gameObject.SetActive(true);
            StartCoroutine(BounceRect(_jumpPeek, 0.16f, 0.24f));
            StartCoroutine(BounceRect(_jumpStageChests[idx], 0.14f, 0.22f));
        }

        void HideJumpPeek()
        {
            _jumpPeekIdx = -1;
            if (_jumpPeek != null) _jumpPeek.gameObject.SetActive(false);
        }

        void OnJumpStartClicked()
        {
            HideJumpPeek();
            CloseCard(_jumpIntro);
            BSJumpRace.StartRun(isRetry: false);
            StartMatchmaking();
        }

        // ------------------------------------------------------------------ Matchmaking

        void StartMatchmaking()
        {
            _jumpBusy = true;
            _jumpMatchReady = false;
            int stage = BSJumpRace.Stage;
            _jumpMatchStageTxt.text = $"Stage {stage + 1}";
            _jumpMatchOpenChest.sprite = Fest($"jump_chest_{stage + 1}_open");
            _jumpMatchSignVal.text = BSJumpRace.GrandPrize.ToString();
            _jumpMatchCountTxt.text = "0/100";
            _jumpMatchTapTxt.gameObject.SetActive(false);

            var rng = new System.Random(BSJumpRace.Seed);
            for (int i = 0; i < 19; i++)
            {
                _jumpMatchTiles[i].localScale = Vector3.zero;
                string avId = (i == 18) ? MyAvatar : PickRandomAvatar(rng);
                _jumpMatchAvatars[i].sprite = Fest("avatar_" + avId);
            }

            FadeIn(_jumpMatch, ShadeIn);
            if (_jumpAnim != null) StopCoroutine(_jumpAnim);
            _jumpAnim = StartCoroutine(MatchmakingRoutine());
        }

        IEnumerator MatchmakingRoutine()
        {
            yield return new WaitForSecondsRealtime(0.22f);
            int totalTiles = _jumpMatchTiles.Length;
            float dur = 2.0f;
            int nextTile = 0;
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                int count = Mathf.Clamp(Mathf.RoundToInt(k * BSJumpRace.TotalPlayers), 1, BSJumpRace.TotalPlayers);
                _jumpMatchCountTxt.text = $"{count}/{BSJumpRace.TotalPlayers}";

                int targetTile = Mathf.Min(totalTiles, Mathf.FloorToInt(k * totalTiles) + 1);
                while (nextTile < targetTile)
                {
                    StartCoroutine(PopInTile(_jumpMatchTiles[nextTile]));
                    BSAudioManager.Instance?.Tick();
                    if (nextTile % 2 == 0) BSAudioManager.Instance?.PlayUi("tap");
                    nextTile++;
                }
                yield return null;
            }
            while (nextTile < totalTiles)
            {
                StartCoroutine(PopInTile(_jumpMatchTiles[nextTile]));
                BSAudioManager.Instance?.Tick();
                nextTile++;
            }
            _jumpMatchCountTxt.text = $"{BSJumpRace.TotalPlayers}/{BSJumpRace.TotalPlayers}";
            BSAudioManager.Instance?.PlayUi("win");
            _jumpMatchTapTxt.gameObject.SetActive(true);
            _jumpMatchReady = true;
            _jumpAnim = null;
        }

        void OnJumpMatchTap()
        {
            if (!_jumpMatchReady) return;
            _jumpMatchReady = false;
            BSAudioManager.Instance?.PlayUi("tap");
            FadeOut(_jumpMatch, ShadeOut);
            OpenJumpTrack(autoPlay: false);
        }

        // ------------------------------------------------------------------ 7-Step Race Track

        void OpenJumpTrack(bool autoPlay)
        {
            int stage = BSJumpRace.Stage;
            _jumpTrackStageTxt.text = $"Stage {stage + 1}";
            _jumpTrackOpenChest.sprite = Fest($"jump_chest_{stage + 1}_open");
            _jumpTrackSignVal.text = BSJumpRace.GrandPrize.ToString();
            _jumpTrackTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);

            int showStep = autoPlay ? BSJumpRace.ShownStep : BSJumpRace.Step;
            int showPl = autoPlay ? BSJumpRace.ShownPlayers : BSJumpRace.Players;
            _jumpTrackLvlTxt.text = $"{showStep}/{BSJumpRace.TotalSteps}";
            _jumpTrackPlTxt.text = $"{showPl}/{BSJumpRace.TotalPlayers}";

            _jumpTrackFooter.SetActive(false);
            _jumpTrackTapToClose = false;
            _jumpTrackTapOpensCooldown = false;
            _jumpTrackCloseBtn.SetActive(!autoPlay);

            // Populate avatar sprites deterministically for this run
            var rng = new System.Random(BSJumpRace.Seed);
            _jumpMyAvatar.sprite = Fest("avatar_" + MyAvatar);
            for (int i = 0; i < _jumpBotAvatars.Count; i++)
                _jumpBotAvatars[i].sprite = Fest("avatar_" + PickRandomAvatar(rng));

            PlaceTokensAtStep(showStep, showPl);
            FadeIn(_jumpTrack, PageFade);

            if (autoPlay)
            {
                _jumpBusy = true;
                if (_jumpAnim != null) StopCoroutine(_jumpAnim);
                if (BSJumpRace.PendingFall) _jumpAnim = StartCoroutine(PlayJumpFall());
                else if (BSJumpRace.JumpWaits) _jumpAnim = StartCoroutine(PlayJumpAdvance());
                else _jumpBusy = false;
            }
            else
            {
                _jumpBusy = false;
            }
        }

        Vector2 StepAnchor(int step)
        {
            if (step <= 0) return JumpPierPos + new Vector2(0f, 34f);
            if (step <= BSJumpRace.TotalSteps) return JumpPadPos[step - 1] + new Vector2(0f, 26f);
            return JumpStagePos + new Vector2(0f, 40f);
        }

        void PlaceTokensAtStep(int step, int survivors)
        {
            var center = StepAnchor(step);
            float spreadX = step == 0 ? 115f : 62f;
            float spreadY = step == 0 ? 34f : 22f;
            int visibleBots = Mathf.Clamp(survivors - 1, 0, _jumpBotTokens.Count);

            for (int i = 0; i < _jumpBotTokens.Count; i++)
            {
                var rt = _jumpBotTokens[i];
                bool on = i < visibleBots;
                rt.gameObject.SetActive(on);
                if (!on) continue;
                Group(rt.gameObject).alpha = 1f;
                rt.localEulerAngles = Vector3.zero;
                rt.localScale = Vector3.one;
                float angle = (i / (float)Mathf.Max(1, visibleBots)) * Mathf.PI * 2f + 0.4f;
                rt.anchoredPosition = center + new Vector2(Mathf.Cos(angle) * spreadX, Mathf.Sin(angle) * spreadY + 12f);
            }

            _jumpMyToken.gameObject.SetActive(true);
            Group(_jumpMyToken.gameObject).alpha = 1f;
            _jumpMyToken.localEulerAngles = Vector3.zero;
            _jumpMyToken.localScale = Vector3.one;
            _jumpMyToken.anchoredPosition = center + new Vector2(0f, -12f);
        }

        IEnumerator PlayJumpAdvance()
        {
            int fromStep = BSJumpRace.ShownStep;
            int toStep = BSJumpRace.Step;
            int fromPl = BSJumpRace.ShownPlayers;
            int toPl = BSJumpRace.Players;
            int stage = BSJumpRace.Stage;

            yield return new WaitForSecondsRealtime(0.55f);

            int nextVisibleBots = Mathf.Clamp(toPl - 1, 0, _jumpBotTokens.Count);
            var targetCenter = StepAnchor(toStep);
            bool reachedFinish = toStep >= BSJumpRace.TotalSteps;
            if (reachedFinish) targetCenter = JumpStagePos + new Vector2(0f, 45f);

            // Split current visible bots into survivors (jump forward) and eliminated (splash into the sea!)
            int activeCount = 0;
            for (int i = 0; i < _jumpBotTokens.Count; i++)
                if (_jumpBotTokens[i].gameObject.activeSelf) activeCount++;

            // Always show at least 2–3 bots falling into the sea when players drop
            int dropVisual = Mathf.Clamp(Mathf.Max(activeCount - nextVisibleBots, fromPl > toPl ? 2 : 0), 0, activeCount);
            int keepVisual = activeCount - dropVisual;

            BSAudioManager.Instance?.PlayUi("tap");
            BSAudioManager.Instance?.Tick();

            // Launch player jump
            StartCoroutine(ArcJump(_jumpMyToken, _jumpMyToken.anchoredPosition, targetCenter + new Vector2(0f, -10f), 0.62f, 175f));

            // Launch surviving bots & falling bots
            int seen = 0;
            for (int i = 0; i < _jumpBotTokens.Count; i++)
            {
                var rt = _jumpBotTokens[i];
                if (!rt.gameObject.activeSelf) continue;
                float delay = 0.04f * seen;
                if (seen < keepVisual)
                {
                    float ang = (seen / (float)Mathf.Max(1, keepVisual)) * Mathf.PI * 2f + 0.3f;
                    var dest = targetCenter + new Vector2(Mathf.Cos(ang) * 58f, Mathf.Sin(ang) * 20f + 12f);
                    StartCoroutine(DelayedArcJump(rt, rt.anchoredPosition, dest, delay, 0.58f, 155f));
                }
                else
                {
                    float side = (seen % 2 == 0 ? 1f : -1f) * UnityEngine.Random.Range(150f, 260f);
                    var splashAt = rt.anchoredPosition + new Vector2(side, UnityEngine.Random.Range(-60f, 70f));
                    StartCoroutine(FallIntoSea(rt, rt.anchoredPosition, splashAt, delay + 0.05f));
                }
                seen++;
            }

            // Animate Players counter ticking down
            float tickDur = 0.65f;
            for (float t = 0f; t < tickDur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                int cur = Mathf.RoundToInt(Mathf.Lerp(fromPl, toPl, t / tickDur));
                _jumpTrackPlTxt.text = $"{cur}/{BSJumpRace.TotalPlayers}";
                yield return null;
            }
            _jumpTrackPlTxt.text = $"{toPl}/{BSJumpRace.TotalPlayers}";
            _jumpTrackLvlTxt.text = $"{toStep}/{BSJumpRace.TotalSteps}";

            // Bounce landed pad or prize stage
            if (toStep >= 1 && toStep <= BSJumpRace.TotalSteps)
                StartCoroutine(BounceRect(_jumpPads[toStep - 1], 0.16f, 0.28f));
            if (reachedFinish)
                StartCoroutine(BounceRect(_jumpStageNode, 0.14f, 0.32f));

            BSAudioManager.Instance?.Tick();
            BSJumpRace.MarkJumpShown();

            yield return new WaitForSecondsRealtime(0.45f);

            if (reachedFinish)
            {
                int share = BSJumpRace.CompleteStageWin();
                BSGameManager.Instance?.ClaimChest(share, 0, 0);
                RefreshMenuStats(BSGameManager.Instance.CurrentLevel, BSGameManager.Instance.Difficulty,
                    BSGameManager.Instance.Coins, BSGameManager.Instance.Lives, BSGameManager.Instance.WinStreak,
                    BSGameManager.Instance.RocketCount);
                BSAudioManager.Instance?.PlayUi("win");
                FadeOut(_jumpTrack, PageFade);
                _jumpBusy = false;
                ShowGift("coins_large", $"Stage {stage + 1} Complete! +{share} Coins!");
            }
            else
            {
                _jumpTrackCloseBtn.SetActive(true);
                _jumpTrackFooterMsg.text = $"Step {toStep}/7 Reached!";
                _jumpTrackRetryBtn.SetActive(false);
                _jumpTrackTapTxt.gameObject.SetActive(true);
                _jumpTrackFooter.SetActive(true);
                _jumpTrackTapToClose = true;
                _jumpBusy = false;
            }
            _jumpAnim = null;
        }

        IEnumerator PlayJumpFall()
        {
            int fromStep = BSJumpRace.ShownStep;
            int nextStep = Mathf.Min(fromStep + 1, BSJumpRace.TotalSteps);
            var nextCenter = nextStep >= BSJumpRace.TotalSteps ? JumpStagePos + new Vector2(0f, 45f) : StepAnchor(nextStep);

            yield return new WaitForSecondsRealtime(0.55f);

            // Everyone else jumps across cleanly!
            int idx = 0;
            for (int i = 0; i < _jumpBotTokens.Count; i++)
            {
                var rt = _jumpBotTokens[i];
                if (!rt.gameObject.activeSelf) continue;
                float ang = (idx / 8f) * Mathf.PI * 2f;
                var dest = nextCenter + new Vector2(Mathf.Cos(ang) * 58f, Mathf.Sin(ang) * 20f + 10f);
                StartCoroutine(DelayedArcJump(rt, rt.anchoredPosition, dest, idx * 0.04f, 0.56f, 150f));
                idx++;
            }

            // Player misses and splashes into the sea!
            var myStart = _jumpMyToken.anchoredPosition;
            var mySplash = Vector2.Lerp(myStart, nextCenter, 0.45f) + new Vector2(myStart.x >= 0 ? -155f : 155f, -30f);
            yield return FallIntoSea(_jumpMyToken, myStart, mySplash, 0.14f, isPlayer: true);

            yield return new WaitForSecondsRealtime(0.35f);

            bool canRetry = BSJumpRace.CanRetry;
            if (canRetry)
            {
                _jumpTrackFooterMsg.text = "You fell into the sea!";
                _jumpTrackRetryBtn.SetActive(true);
                _jumpTrackTapTxt.gameObject.SetActive(false);
                _jumpTrackCloseBtn.SetActive(true);
                _jumpTrackTapToClose = false;
            }
            else
            {
                // Second failure: enter 30-minute cooldown
                BSJumpRace.EnterCooldown();
                RefreshJumpTimers();
                _jumpTrackFooterMsg.text = "Challenge Failed!";
                _jumpTrackRetryBtn.SetActive(false);
                _jumpTrackTapTxt.gameObject.SetActive(true);
                _jumpTrackCloseBtn.SetActive(true);
                _jumpTrackTapToClose = true;
                _jumpTrackTapOpensCooldown = true;
            }
            _jumpTrackFooter.SetActive(true);
            _jumpBusy = false;
            _jumpAnim = null;
        }

        void OnJumpRetryClicked()
        {
            BSJumpRace.StartRun(isRetry: true);
            FadeOut(_jumpTrack, ShadeOut);
            StartMatchmaking();
        }

        void OnJumpFooterTap()
        {
            if (!_jumpTrackTapToClose) return;
            _jumpTrackTapToClose = false;
            BSAudioManager.Instance?.PlayUi("tap");
            FadeOut(_jumpTrack, PageFade);
            if (_jumpTrackTapOpensCooldown)
            {
                _jumpTrackTapOpensCooldown = false;
                RefreshJumpIntro();
                OpenCard(_jumpIntro);
            }
        }

        void OnJumpTrackClose()
        {
            // If closing while on the 1st-failure Try Again prompt, enter cooldown so the state is clean.
            if (BSJumpRace.PendingFall)
            {
                BSJumpRace.EnterCooldown();
                RefreshJumpTimers();
            }
            FadeOut(_jumpTrack, PageFade);
        }

        void OpenJumpInfo()
        {
            int stage = BSJumpRace.Stage;
            _jumpInfoOpenChest.sprite = Fest($"jump_chest_{stage + 1}_open");
            _jumpInfoPrizeTxt.text = $"Win your share of\n{BSJumpRace.GrandPrize} coins!";
            FadeIn(_jumpInfo, ShadeIn);
        }

        // ------------------------------------------------------------------ Animation Helpers

        IEnumerator PopInTile(RectTransform rt)
        {
            for (float t = 0f; t < 0.22f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.22f;
                float s = Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.22f * Mathf.Sin(k * Mathf.PI));
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        IEnumerator BounceRect(RectTransform rt, float amount, float dur)
        {
            var baseScale = rt.localScale;
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float s = 1f + amount * Mathf.Sin(t / dur * Mathf.PI);
                rt.localScale = baseScale * s;
                yield return null;
            }
            rt.localScale = baseScale;
        }

        IEnumerator DelayedArcJump(RectTransform rt, Vector2 from, Vector2 to, float delay, float dur, float height)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            yield return ArcJump(rt, from, to, dur, height);
        }

        IEnumerator ArcJump(RectTransform rt, Vector2 from, Vector2 to, float dur, float height)
        {
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                float arc = 4f * k * (1f - k) * height;
                rt.anchoredPosition = Vector2.Lerp(from, to, k) + new Vector2(0f, arc);
                float stretch = 1f + 0.16f * Mathf.Sin(k * Mathf.PI);
                rt.localScale = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f);
                yield return null;
            }
            rt.anchoredPosition = to;
            rt.localScale = Vector3.one;
        }

        IEnumerator FallIntoSea(RectTransform rt, Vector2 from, Vector2 splashAt, float delay, bool isPlayer = false)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float dur = 0.56f;
            float spin = (splashAt.x >= from.x ? -1f : 1f) * 240f;
            var g = Group(rt.gameObject);
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                float arc = 4f * k * (1f - k) * 110f;
                rt.anchoredPosition = Vector2.Lerp(from, splashAt, k) + new Vector2(0f, arc);
                rt.localEulerAngles = new Vector3(0f, 0f, spin * k);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k * k);
                g.alpha = Mathf.Lerp(1f, 0.15f, k * k);
                yield return null;
            }
            rt.gameObject.SetActive(false);
            if (isPlayer)
            {
                BSAudioManager.Instance?.PlayUi("fail");
                BSAudioManager.Instance?.Knock(0.75f);
            }
            StartCoroutine(WaterSplashRing(splashAt, isPlayer ? 175f : 120f));
        }

        IEnumerator WaterSplashRing(Vector2 pos, float maxSize)
        {
            var ring = MakePanel(_jumpTrackBoard, "Splash", _circleSprite, new Color(0.85f, 0.97f, 1f, 0.9f), false);
            ring.raycastTarget = false;
            Center(ring.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(36f, 36f));
            for (float t = 0f; t < 0.42f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.42f;
                float sz = Mathf.Lerp(36f, maxSize, 1f - (1f - k) * (1f - k));
                ring.rectTransform.sizeDelta = new Vector2(sz, sz * 0.65f);
                ring.color = new Color(0.88f, 0.98f, 1f, (1f - k) * 0.85f);
                yield return null;
            }
            Destroy(ring.gameObject);
        }

        static string PickRandomAvatar(System.Random rng)
        {
            string id = AvatarIds[rng.Next(AvatarIds.Length)];
            return Fest("avatar_" + id) != null ? id : DefaultAvatar;
        }
    }
}
