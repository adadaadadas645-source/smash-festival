using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Jump Race UI, laid out after Design/ZiplamaYarisi: the home badge, the "Jump Race" card (join, or the cooldown),
    /// Finding Players, and the race track on the live sea (BSUIJumpSea.cs) with its header, the floats of the stage
    /// (7, 10 or 15), the pier line-up and Play. The cards that come after a fall or a win are in BSUIJumpScreens.cs.
    /// Every new picture is looked up by name and falls back to the art the app already has.
    public partial class BSUIController
    {
        // Flip to true to lock Jump Rush as "Coming Soon"
        const bool JumpComingSoon = false;
        const string JumpTitle = "Jump Race";

        GameObject _jumpIntro, _jumpMatch, _jumpTrack, _jumpInfo;
        Text _jumpBadgeTxt;
        Image _jumpBadgePill;

        // "Jump Race" card
        Text _jumpIntroTimerTxt, _jumpIntroDescTxt, _jumpIntroCoolTxt, _jumpIntroStageTxt, _jumpIntroPlayersTxt, _jumpIntroLevelsTxt, _jumpIntroPrizeTxt, _jumpIntroSubTxt;
        GameObject _jumpIntroStartBtn, _jumpIntroCoolPill, _jumpIntroTimerPill;

        // Finding Players
        Text _jumpMatchCountTxt, _jumpMatchTapTxt;
        RectTransform[] _jumpMatchTiles;
        Text _jumpMatchTitle;
        Image[] _jumpMatchAvatars;
        RectTransform _jumpMatchFill;
        bool _jumpMatchReady;

        // Track
        Text _jumpTrackStageTxt, _jumpTrackLvlTxt, _jumpTrackPlTxt, _jumpTrackTimerTxt, _jumpTrackSignVal;
        Image _jumpTrackOpenChest, _jumpPadGlow;
        RectTransform _jumpTrackBoard;
        RectTransform[] _jumpPads;
        Image[] _jumpPadImgs, _jumpPadGhosts, _jumpPadFoams;
        float[] _jumpPadSink;     // 0 afloat, 1 gone under; below 0 waits to start
        RectTransform _jumpStartPier, _jumpStageNode;
        RectTransform _jumpMyToken;
        Image _jumpMyAvatar;
        readonly List<RectTransform> _jumpBotTokens = new List<RectTransform>();
        readonly List<Image> _jumpBotAvatars = new List<Image>();
        readonly List<RectTransform> _jumpTemps = new List<RectTransform>(); // extra players who only show to fall in
        RectTransform _jumpTokens;
        GameObject _jumpTrackCloseBtn, _jumpTrackFooter, _jumpTrackPlayBtn;
        Text _jumpTrackFooterMsg, _jumpTrackTapTxt, _jumpTrackPlayTxt;
        bool _jumpTrackTapToClose, _jumpTrackTapToClaim;
        int _jumpSteps = 7;           // the levels of the stage on show
        // The floats: one fewer than the levels, since the last level's jump lands on the prize island itself.
        int JumpPadCount => Mathf.Max(0, _jumpSteps - 1);
        Vector2[] _padPos = new Vector2[0];

        bool _jumpBusy;
        float _jumpAutoWait;
        int _jumpLastSec = -1;
        Coroutine _jumpAnim;

        // The pier is the shore's, at the left edge and near the eye: it runs off the screen and does not float. The
        // players stand on its visible boards (JumpPierPos); the picture itself sits a little further out (JumpPierArtPos).
        // Both as set for a 1080 wide screen; FitJumpBoard moves them with the screen's left edge, so that on every phone
        // and tablet the pier comes in from the left edge the same way.
        // The player stands on the pier's planks near its flag post; the others line up along the planks to the left.
        static readonly Vector2 JumpPierBase = new Vector2(-282f, -825f);
        static readonly Vector2 JumpPierArtBase = new Vector2(-400f, -830f);
        Vector2 _jumpPierShift;
        Vector2 JumpPierPos => JumpPierBase + _jumpPierShift;
        Vector2 JumpPierArtPos => JumpPierArtBase + _jumpPierShift;
        const float JumpPierWidth = 620f;
        static readonly Vector2 JumpStagePos = new Vector2(0f, 315f);
        const string HowToSeenKey = "bs_jump_howto";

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

            _jumpFont = Resources.Load<Font>("Fonts/LilitaOne");
            BuildJumpIntro(root);
            BuildJumpMatch(root);
            BuildJumpTrack(root);
            BuildJumpScreens(root); // How to Play and the cards after a race (BSUIJumpScreens.cs)
            foreach (var page in new[] { _jumpIntro, _jumpMatch, _jumpTrack, _jumpInfo, _jumpOver, _jumpUnlock, _jumpEnded })
                ApplyJumpFont(page);
        }

        /// Design 08: the scene on top, the rules, players and levels, the grand prize ribbon, Join Race and the day's timer.
        void BuildJumpIntro(Transform root)
        {
            // Laid out as the reference the user drew for this card: a wide card, a smaller title plate set higher under a big
            // crown, the scene filling the card's top, the stage ribbon on its lower edge, and the cream half under it.
            const float w = 945f, h = 1595f;
            _jumpIntro = JumpCard(root, "JumpIntro", JumpTitle, w, h, () => CloseCard(_jumpIntro), out var card, out _, -100f, 640f, 202f, 645f, 52f);
            var top = new Vector2(0.5f, 1f);
            Center((RectTransform)card.Find("Close"), new Vector2(1f, 1f), new Vector2(-58f, 35f), new Vector2(108f, 108f));
            var info = MakeArtBtn(card, "Info", "btn_info", () => OpenJumpHowTo(false));
            Center(info.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(50f, 35f), new Vector2(104f, 104f));

            // The scene: the race from the pier to the prize island, cut from the bottom only so the island's gold shows whole.
            // It fills the card's top inside the gold rim and goes on under the cream box.
            var view = JScene(card, "jump_intro_scene", JTop(-47f, 713f), new Vector2(0f, 713f), new Vector2(0.5f, 0f));
            // The seagull stands on the pier at the scene's left, its feet on the boards, 22.5% across the picture and 69% down
            // (its feet are at the bottom of its own picture, 38% across); the picture is as wide as the scene here.
            float sw = view.sizeDelta.x, sh = view.sizeDelta.y, ph = sw / JAsp("jump_intro_scene", 0.977f);
            float gh = 374f * sw / 825f, gw = gh * JAsp("jump_seagull_point", 0.79f);
            JImg(view, "Seagull", "jump_seagull_point", Vector2.zero, new Vector2(sw * 0.225f - gw * 0.38f + gw * 0.5f, sh - ph * 0.69f + gh * 0.5f), new Vector2(gw, gh));
            _jumpIntroStageTxt = JRibbon(card, "Stage 1", new Vector2(0f, -697f), 518f, 52);

            // The cream half under the scene.
            var box = JBox(card, "Rules", JTop(-737f, 824f), new Vector2(866f, 824f), null, 824f - 170f, 426f);
            _jumpIntroDescTxt = JText(box, "Desc", "Win levels in a row!", 74, Navy, new Vector2(0f, -63f), new Vector2(810f, 86f));
            _jumpIntroSubTxt = JText(box, "Sub", "Keep jumping and reach the grand prize!", 44, Navy, new Vector2(0f, -121f), new Vector2(810f, 56f));

            _jumpIntroPlayersTxt = JPill(box, "Players", "jump_icon_players", "100 Players", new Vector2(-207f, -248f), new Vector2(386f, 92f), 46);
            _jumpIntroLevelsTxt = JPill(box, "Levels", "jump_icon_levels", "7 Levels", new Vector2(207f, -248f), new Vector2(386f, 92f), 46);

            // The grand prize: laurels, the coin at the ribbon's left, the words on its red part.
            float gw2 = 824f;
            var prize = JImg(box, "GrandRibbon", "jump_grand_ribbon", top, new Vector2(0f, -426f), new Vector2(gw2, gw2 / JAsp("jump_grand_ribbon", 3.18f)));
            _jumpIntroPrizeTxt = MakeTxt(prize.transform, "Val", "2500", 100, Color.white);
            Center(_jumpIntroPrizeTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(gw2 * 0.1f, 40f), new Vector2(gw2 * 0.42f, 108f));
            JFit(_jumpIntroPrizeTxt, 50);
            var prizeLbl = MakeTxt(prize.transform, "Lbl", "Grand Prize", 56, JumpCream);
            Center(prizeLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(gw2 * 0.11f, -29f), new Vector2(gw2 * 0.44f, 62f));
            JFit(prizeLbl, 30);

            _jumpIntroStartBtn = JBtn(box, "StartBtn", "btn_green_large", "Join Race", 88, new Vector2(0f, -628f), new Vector2(703f, 150f), OnJumpStartClicked).gameObject;

            // In the cooldown: the time to the next race, where Join Race was, in a cream pill like the day's timer.
            var coolPill = MakeBar(box, "CoolTimer", "jump_stat_pill");
            Center(coolPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -628f), new Vector2(560f, 116f));
            var cClk = MakeClock(coolPill.transform);
            Center(cClk.rectTransform, new Vector2(0f, 0.5f), new Vector2(66f, 0f), new Vector2(80f, 80f));
            _jumpIntroCoolTxt = MakeTxt(coolPill.transform, "Txt", "29m 59s", 56, Navy, TextAnchor.MiddleCenter, false);
            Stretch(_jumpIntroCoolTxt.rectTransform, 116, 0, 30, 0);
            JFit(_jumpIntroCoolTxt, 30);
            _jumpIntroCoolPill = coolPill.gameObject;

            // The day's race: how long it lasts.
            var timerPill = MakeBar(box, "EventTimer", "jump_stat_pill");
            _jumpIntroTimerPill = timerPill.gameObject;
            Center(timerPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -768f), new Vector2(357f, 75f));
            JImg(timerPill.transform, "Clock", "jump_icon_stopwatch", new Vector2(0f, 0.5f), new Vector2(64f, 2f), new Vector2(62f, 62f));
            _jumpIntroTimerTxt = MakeTxt(timerPill.transform, "Txt", "23h 59m", 46, Navy, TextAnchor.MiddleCenter, false);
            Stretch(_jumpIntroTimerTxt.rectTransform, 100, 0, 24, 0);
            JFit(_jumpIntroTimerTxt, 24);

            // Hibiscus at the card's lower corners, once its picture is added (prompt 305).
            if (Fest("jump_corner_flower") != null)
            {
                float fw = 190f, fh = fw / JAsp("jump_corner_flower", 1.2f);
                JImg(card, "FlowerL", "jump_corner_flower", new Vector2(0f, 0f), new Vector2(70f, 70f), new Vector2(fw, fh));
                JImg(card, "FlowerR", "jump_corner_flower", new Vector2(1f, 0f), new Vector2(-70f, 70f), new Vector2(fw, fh)).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        /// Design 10: the logo, "Finding Players...", the players lining up row behind row, the bar and "Get ready to jump!".
        void BuildJumpMatch(Transform root)
        {
            var page = new GameObject("JumpMatch", typeof(RectTransform), typeof(Image));
            page.transform.SetParent(root, false);
            Stretch(page.GetComponent<RectTransform>());
            page.GetComponent<Image>().color = new Color(0.01f, 0.05f, 0.16f, 1f);
            _jumpMatch = page;
            var tapBg = page.AddComponent<Button>();
            tapBg.transition = Selectable.Transition.None;
            tapBg.onClick.AddListener(OnJumpMatchTap);

            // The sea stays, darkened, as the race's other waiting screens dim what is behind them.
            MakeCoverBg(page.transform, "jump_sea_bg", JAsp("jump_sea_bg", 1086f / 1448f)).raycastTarget = false;
            var dim = MakePanel(page.transform, "Dim", null, new Color(0f, 0.02f, 0.08f, 0.72f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = false;

            JLogo(page.transform, "jump_logo", new Vector2(0f, -250f), 660f);
            float pw = 640f;
            var plate = JImg(page.transform, "Finding", "jump_title_plate", new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(pw, pw / JAsp("jump_title_plate", 4.14f)));
            // The plate's words as the cards' titles: big, gold, a gentle arch (a short "Stage 3" bends less than a long line).
            var finding = MakeTxt(plate.transform, "Txt", "Finding Players...", 84, JumpGold);
            _jumpMatchTitle = finding;
            finding.gameObject.AddComponent<BSArcText>().bend = 0.18f;
            Stretch(finding.rectTransform, pw * 0.13f, 40f, pw * 0.13f, 20f);
            JFit(finding, 40);

            // The players line up over the dark sea one row behind another, the player alone in front: the nearest row is the
            // narrowest and biggest, each row further back a little higher, wider and smaller, half hidden behind the one before it.
            var grid = new GameObject("Players", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(page.transform, false);
            Center(grid, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(800f, 700f));
            int[] rowCount = { 3, 4, 5, 6, 7 };                    // front to back
            float[] rowY = { -130f, -38f, 54f, 146f, 238f };
            float[] rowSize = { 136f, 130f, 124f, 118f, 112f };
            int others = 0;
            foreach (int c in rowCount) others += c;
            _jumpMatchTiles = new RectTransform[others + 1];
            _jumpMatchAvatars = new Image[others + 1];
            int[] rowStart = new int[rowCount.Length];
            for (int r = 1; r < rowCount.Length; r++) rowStart[r] = rowStart[r - 1] + rowCount[r - 1];
            // The back rows are made first, so that each nearer row is drawn over them. They are placed in the other order:
            // the front row first, each row from its middle outwards.
            for (int r = rowCount.Length - 1; r >= 0; r--)
            {
                int n = rowCount[r];
                float size = rowSize[r], step = size * 0.92f, mid = (n - 1) * 0.5f;
                for (int j = 0; j < n; j++)
                {
                    int rank = 0;
                    for (int q = 0; q < n; q++)
                    {
                        float dq = Mathf.Abs(q - mid), dj = Mathf.Abs(j - mid);
                        if (dq < dj || (dq == dj && q < j)) rank++;
                    }
                    int k = rowStart[r] + rank;
                    var tile = MakeJumpAvatarTile(grid, "Tile" + k, false, out var avImg);
                    Center(tile, new Vector2(0.5f, 0.5f), new Vector2((j - mid) * step, rowY[r]), Vector2.one * size);
                    _jumpMatchTiles[k] = tile;
                    _jumpMatchAvatars[k] = avImg;
                }
            }
            var mine = MakeJumpAvatarTile(grid, "TileMe", true, out var myImg);
            Center(mine, new Vector2(0.5f, 0.5f), new Vector2(0f, -252f), Vector2.one * 184f);
            _jumpMatchTiles[others] = mine;
            _jumpMatchAvatars[others] = myImg;

            // The bar fills as they come.
            var track = MakeBar(page.transform, "Bar", "jump_progress_track");
            track.raycastTarget = false;
            Center(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(760f, 72f));
            var fill = MakeBar(track.transform, "Fill", "jump_progress_fill");
            fill.raycastTarget = false;
            _jumpMatchFill = fill.rectTransform;
            _jumpMatchFill.anchorMin = new Vector2(0f, 0f);
            _jumpMatchFill.anchorMax = new Vector2(0f, 1f);
            _jumpMatchFill.pivot = new Vector2(0f, 0.5f);
            _jumpMatchFill.offsetMin = new Vector2(8f, 8f);
            _jumpMatchFill.offsetMax = new Vector2(60f, -8f);

            _jumpMatchCountTxt = MakeTxt(page.transform, "CountLbl", "0/100 Players", 54, Color.white);
            Center(_jumpMatchCountTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 392f), new Vector2(700f, 72f));

            var ready = JBox(page.transform, "Ready", new Vector2(0f, 236f), new Vector2(640f, 140f), new Vector2(0.5f, 0f), 14f);
            JText(ready, "Txt", "Get ready to jump!", 46, Navy, new Vector2(0f, -60f), new Vector2(580f, 64f));

            _jumpMatchTapTxt = MakeTxt(page.transform, "TapContinue", "Tap to Continue", 50, Color.white);
            Center(_jumpMatchTapTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(700f, 80f));
            _jumpMatchTapTxt.gameObject.SetActive(false);

            _jumpMatch.SetActive(false);
        }

        /// Designs 04, 11, 12, 17: the sea of the stage, the header bar, the floats from the pier to the prize stage.
        void BuildJumpTrack(Transform root)
        {
            var page = new GameObject("JumpTrack", typeof(RectTransform));
            page.transform.SetParent(root, false);
            Stretch(page.GetComponent<RectTransform>());
            _jumpTrack = page;

            // The live sea (new picture if added), its swell and foam move in MoveJumpTrackSea.
            BuildJumpSea(page.transform);

            // Board container (centered 1080x1920 play space)
            _jumpTrackBoard = new GameObject("Board", typeof(RectTransform)).GetComponent<RectTransform>();
            _jumpTrackBoard.SetParent(page.transform, false);
            Center(_jumpTrackBoard, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 1920f));

            // Finish line: Golden Festival Prize Stage
            var stageImg = MakeArt(_jumpTrackBoard, "PrizeStage", "Festival/jump_float_stage", Color.white);
            Center(stageImg.rectTransform, new Vector2(0.5f, 0.5f), JumpStagePos, new Vector2(560f, 372f));
            _jumpStageNode = stageImg.rectTransform;

            _jumpTrackOpenChest = MakeArt(stageImg.transform, "OpenChest", "Festival/jump_chest_1_open", Color.white);
            Center(_jumpTrackOpenChest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(268f, 208f));

            var sign = MakeGrandSign(stageImg.transform, out _jumpTrackSignVal);
            Center(sign, new Vector2(0.5f, 0.5f), new Vector2(-235f, 55f), new Vector2(204f, 186f));


            // The glow under the next float (design 05).
            _jumpPadGlow = MakeArt(_jumpTrackBoard, "NextGlow", "Festival/jump_float_pad_glow", new Color(1f, 0.86f, 0.36f, 0.8f));
            _jumpPadGlow.raycastTarget = false;
            Center(_jumpPadGlow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 220f));

            // Up to 15 floats; a stage shows as many as it has levels (LayoutJumpPads). Far ones first, so near ones overlap them.
            // A float left behind goes down under the sea (SinkJumpPads): the part above the water is cut at the waterline
            // as it goes down, and a faint, sea-blue copy behind it shows it a while under the water.
            _jumpPads = new RectTransform[BSJumpRace.MaxSteps];
            _jumpPadImgs = new Image[BSJumpRace.MaxSteps];
            _jumpPadGhosts = new Image[BSJumpRace.MaxSteps];
            _jumpPadSink = new float[BSJumpRace.MaxSteps];
            _jumpPadFoams = new Image[BSJumpRace.MaxSteps];
            for (int i = BSJumpRace.MaxSteps - 1; i >= 0; i--)
            {
                var ghost = MakeArt(_jumpTrackBoard, "PadUnder" + (i + 1), "Festival/jump_float_pad", new Color(0.32f, 0.72f, 0.92f, 0f));
                ghost.raycastTarget = false;
                ghost.gameObject.SetActive(false);
                _jumpPadGhosts[i] = ghost;
                var pad = MakeArt(_jumpTrackBoard, "Pad" + (i + 1), "Festival/jump_float_pad", Color.white);
                pad.raycastTarget = false;
                pad.type = Image.Type.Filled;
                pad.fillMethod = Image.FillMethod.Vertical;
                pad.fillOrigin = (int)Image.OriginVertical.Top;
                pad.fillAmount = 1f;
                Center(pad.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(276f, 184f));
                _jumpPads[i] = pad.rectTransform;
                _jumpPadImgs[i] = pad;
                var foam = MakeArt(_jumpTrackBoard, "PadFoam" + (i + 1), "Festival/jump_sink_foam", new Color(1f, 1f, 1f, 0f));
                foam.raycastTarget = false;
                foam.preserveAspect = false;
                foam.gameObject.SetActive(false);
                _jumpPadFoams[i] = foam;
            }

            // Bottom start pier
            // The shore pier drawn for the left edge.
            const string pierArt = "jump_shore_pier";
            var pier = MakeArt(_jumpTrackBoard, "StartPier", "Festival/" + pierArt, Color.white);
            Center(pier.rectTransform, new Vector2(0.5f, 0.5f), JumpPierArtPos, new Vector2(JumpPierWidth, JumpPierWidth / JAsp(pierArt, 1.77f)));
            _jumpStartPier = pier.rectTransform;

            // Avatar tokens layer (above pads & pier)
            var tokens = new GameObject("Tokens", typeof(RectTransform)).GetComponent<RectTransform>();
            tokens.SetParent(_jumpTrackBoard, false);
            Stretch(tokens);
            _jumpTokens = tokens;

            for (int i = 0; i < 8; i++)
            {
                var t = MakeJumpAvatarTile(tokens, "Bot" + i, false, out var av);
                Center(t, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(96f, 96f));
                _jumpBotTokens.Add(t);
                _jumpBotAvatars.Add(av);
            }

            _jumpMyToken = MakeJumpAvatarTile(tokens, "MyToken", true, out _jumpMyAvatar);
            Center(_jumpMyToken, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(124f, 124f));
            // The green arrow over the player (design 11).
            var arrow = MakeArt(_jumpMyToken, "Me", "Festival/icon_drop_arrow", new Color(0.45f, 0.95f, 0.3f));
            arrow.raycastTarget = false;
            Center(arrow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 34f), new Vector2(58f, 58f));

            // Splashes, drops (above the players)
            BuildJumpFx(_jumpTrackBoard);

            // Header (designs 04, 11): info, the title, close; the blue bar with the stage, levels, players, and the timer.
            // Compact, so that on a short phone the prize stage still shows whole under it.
            var infoBtn = MakeArtBtn(page.transform, "InfoBtn", "btn_info", () => OpenJumpHowTo(false));
            Place(infoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(30f, -118f), new Vector2(104f, 104f));

            JLogo(page.transform, "jump_logo", new Vector2(0f, -158f), 430f);

            var closeBtn = MakeArtBtn(page.transform, "CloseBtn", "btn_close", OnJumpTrackClose);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-30f, -118f), new Vector2(104f, 104f));
            _jumpTrackCloseBtn = closeBtn.gameObject;

            var bar = MakeBar(page.transform, "StatsBox", "jump_hud_bar");
            bar.raycastTarget = false;
            Center(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -356f), new Vector2(820f, 160f));

            _jumpTrackStageTxt = JRibbon(bar.transform, "Stage 1", new Vector2(0f, 20f), 330f, 38);
            _jumpTrackLvlTxt = JStat(bar.transform, "Levels", new Vector2(-190f, -2f), "Levels 0/7");
            _jumpTrackPlTxt = JStat(bar.transform, "Players", new Vector2(190f, -2f), "Players 100/100");

            var trackTimer = MakeBar(bar.transform, "Timer", "ui_timer");
            Center(trackTimer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(260f, 58f));
            JImg(trackTimer.transform, "Clock", "jump_icon_stopwatch", new Vector2(0f, 0.5f), new Vector2(34f, 2f), new Vector2(50f, 50f));
            _jumpTrackTimerTxt = MakeTxt(trackTimer.transform, "Txt", "23h 59m", 32, Color.white);
            Stretch(_jumpTrackTimerTxt.rectTransform, 62, 0, 14, 0);
            JFit(_jumpTrackTimerTxt, 22);

            // No Play button: a tap anywhere on the race goes back to the home page (the user's wish), where the level button
            // plays the next level; the words at the bottom say so.
            var tapLayer = MakePanel(page.transform, "TapToPlay", null, new Color(0f, 0f, 0f, 0f), false);
            Stretch(tapLayer.rectTransform);
            var tapBtn = tapLayer.gameObject.AddComponent<Button>();
            tapBtn.transition = Selectable.Transition.None;
            tapBtn.onClick.AddListener(OnJumpTapToHome);
            _jumpTrackPlayTxt = MakeTxt(tapLayer.transform, "Txt", "Tap to Continue", 54, Color.white);
            Center(_jumpTrackPlayTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(760f, 80f));
            JFit(_jumpTrackPlayTxt, 36);
            _jumpTrackPlayBtn = tapLayer.gameObject;
            // Under the header's buttons, so info and close still take their own taps.
            tapLayer.transform.SetSiblingIndex(infoBtn.transform.GetSiblingIndex());

            // Footer after a jump ("Tap to Continue", design 04)
            // A clear picture under it, so that a tap anywhere on the screen lands, not only on the words.
            var footer = new GameObject("Footer", typeof(RectTransform), typeof(Image));
            footer.transform.SetParent(page.transform, false);
            footer.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Stretch(footer.GetComponent<RectTransform>());
            var footTap = footer.AddComponent<Button>();
            footTap.transition = Selectable.Transition.None;
            footTap.onClick.AddListener(OnJumpFooterTap);

            _jumpTrackFooterMsg = MakeTxt(footer.transform, "Msg", "", 48, new Color(1f, 0.90f, 0.28f));
            _jumpTrackFooterMsg.gameObject.SetActive(false); // the header's Levels already says how far they are
            Center(_jumpTrackFooterMsg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(920f, 76f));

            // After a jump only the words, as before a level: no band, no arrows.
            _jumpTrackTapTxt = MakeTxt(footer.transform, "TapTxt", "Tap to Continue", 54, Color.white);
            Center(_jumpTrackTapTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(760f, 80f));
            JFit(_jumpTrackTapTxt, 36);

            _jumpTrackFooter = footer;
            _jumpTrackFooter.SetActive(false);

            _jumpTrack.SetActive(false);
        }

        RectTransform MakeGrandSign(Transform parent, out Text valTxt)
        {
            var sign = MakeArt(parent, "GrandSign", "Festival/jump_sign_grand", Color.white);
            var hdr = MakeTxt(sign.transform, "Hdr", "GRAND PRIZE", 20, new Color(1f, 0.94f, 0.62f));
            Center(hdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-6f, 28f), new Vector2(168f, 30f));
            hdr.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);

            var coin = MakeArt(sign.transform, "Coin", "Festival/icon_coin", Color.white);
            Center(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-46f, -6f), new Vector2(40f, 40f));

            valTxt = MakeTxt(sign.transform, "Val", "2500", 33, Color.white, TextAnchor.MiddleLeft);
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

        /// A cream pill with "Levels 4/7" in it.
        Text JStat(Transform parent, string name, Vector2 at, string text)
        {
            var pill = MakeBar(parent, name, "jump_stat_pill");
            pill.raycastTarget = false;
            Center(pill.rectTransform, new Vector2(0.5f, 0.5f), at, new Vector2(350f, 74f));
            var t = MakeTxt(pill.transform, "Val", text, 36, Navy, TextAnchor.MiddleCenter, false);
            Stretch(t.rectTransform, 18, 4, 18, 2);
            JFit(t, 22);
            return t;
        }

        // ------------------------------------------------------------------ Update / Tick

        void TickJump()
        {
            if (_jumpIntro == null) return;
            TickJumpHowTo();
            if (_jumpTrack.activeSelf) MoveJumpTrackSea();
            if (_jumpMatch.activeSelf) BobMatch();

            int sec = Mathf.FloorToInt(Time.unscaledTime);
            if (sec != _jumpLastSec)
            {
                _jumpLastSec = sec;
                RefreshJumpTimers();
            }

            // Auto-open track on returning to Home if a win-jump or fall-into-sea animation is waiting
            if (JumpComingSoon) return;
            if (!BSJumpRace.Open) return;
            // A level won in the race: first its float goes into the badge on the home page (as the Duck Race's ducks).
            if (_jumpBadgeRun) return;
            if (JumpBadgeDue())
            {
                bool calm = !_jumpBusy && !_cupRising && !_balComing && BSBackend.RaceEnded == null && HomeIsFree();
                _jumpBadgeWait = calm ? _jumpBadgeWait + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
                if (_jumpBadgeWait >= 0.3f) { _jumpBadgeWait = 0f; StartCoroutine(JumpBadgeWon()); }
                return;
            }
            bool wants = (BSJumpRace.JumpWaits || BSJumpRace.PendingFall)
                         && !_jumpBusy && !_cupRising && !_balComing
                         && BSBackend.RaceEnded == null && HomeIsFree();
            _jumpAutoWait = wants ? _jumpAutoWait + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
            if (_jumpAutoWait >= 0.45f)
            {
                _jumpAutoWait = 0f;
                OpenJumpTrack(autoPlay: true);
                return;
            }
            // A stage won (its prize screen), or the day's race over: once the home page is free.
            if (!wants) TickJumpPrize();
            // The race just opened at its level, or the app just started: its card, once all else is done.
            if (!wants) TickJumpPush();
        }

        /// The player on the Finding Players platform breathes a little.
        void BobMatch()
        {
            if (_jumpMatchTiles == null) return;
            var me = _jumpMatchTiles[_jumpMatchTiles.Length - 1];
            if (me.localScale.x > 0.99f) me.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3f));
        }

        void RefreshJumpTimers()
        {
            var state = BSJumpRace.State;
            string evTxt = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);
            string coolTxt = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);

            RefreshJumpLock();
            if (_jumpBadgeTxt != null)
            {
                if (!BSJumpRace.Open)
                {
                    _jumpBadgeTxt.text = "Level " + BSJumpRace.OpensAt;
                    _jumpBadgePill.sprite = Fest("ui_badge_label");
                    _jumpBadgeTxt.color = Brown;
                }
                else if (JumpComingSoon)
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
                if (state == BSJumpRace.RunState.Cooldown) _jumpIntroCoolTxt.text = coolTxt;
                else if (_jumpIntroCoolPill.activeSelf) RefreshJumpIntro(); // the cooldown just ended: Join Race again
            }

            if (_jumpTrack.activeSelf) _jumpTrackTimerTxt.text = evTxt;
            RefreshJumpOverTimer();
        }

        // ------------------------------------------------------------------ Opening / Navigation

        /// Our server's home page event for the Jump Race (BSHomeEvents).
        partial void FeatureOpenPage(string page, ref bool done)
        {
            if (page != "jump" || JumpComingSoon || !BSJumpRace.Open) return;
            OpenJump();
            done = true;
        }

        void OpenJump()
        {
            if (JumpComingSoon)
            {
                ShowToast("Jump Race is coming soon!");
                return;
            }
            if (!BSJumpRace.Open) { ShowToast($"Jump Race unlocks at Level {BSJumpRace.OpensAt}"); return; }
            if (BSJumpRace.EndedWaits) { OpenJumpEnded(); return; }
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
            int stage = BSJumpRace.Stage;
            bool cooldown = BSJumpRace.State == BSJumpRace.RunState.Cooldown;

            _jumpIntroStageTxt.text = $"Stage {stage + 1}";
            _jumpIntroPlayersTxt.text = $"{BSJumpRace.TotalPlayers} Players";
            _jumpIntroLevelsTxt.text = $"{BSJumpRace.TotalSteps} Levels";
            _jumpIntroPrizeTxt.text = BSJumpRace.GrandPrize.ToString();
            _jumpIntroTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);

            if (cooldown)
            {
                _jumpIntroDescTxt.text = "You fell out of the race!";
                _jumpIntroSubTxt.text = "The next Jump Race starts in:";
                _jumpIntroCoolTxt.text = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);
                _jumpIntroCoolPill.SetActive(true);
                _jumpIntroTimerPill.SetActive(false); // one clock at a time: the wait for the next race
                _jumpIntroStartBtn.SetActive(false);
            }
            else
            {
                _jumpIntroDescTxt.text = $"Win {BSJumpRace.TotalSteps} levels in a row!";
                _jumpIntroSubTxt.text = "Keep jumping and reach the grand prize!";
                _jumpIntroCoolPill.SetActive(false);
                _jumpIntroTimerPill.SetActive(true);
                _jumpIntroStartBtn.SetActive(true);
            }
        }

        void OnJumpStartClicked()
        {
            CloseCard(_jumpIntro);
            // The first time: How to Play first (design 01), its Let's Go joins.
            if (PlayerPrefs.GetInt(HowToSeenKey, 0) == 0) { OpenJumpHowTo(true); return; }
            JoinJumpRace();
        }

        void JoinJumpRace()
        {
            BSJumpRace.StartRun(isRetry: false);
            StartMatchmaking();
        }

        // ------------------------------------------------------------------ Matchmaking

        void StartMatchmaking()
        {
            _jumpBusy = true;
            _jumpMatchReady = false;
            _jumpMatchCountTxt.text = $"0/{BSJumpRace.TotalPlayers} Players";
            // From the second stage on, the plate names the stage, as in the user's video.
            _jumpMatchTitle.text = BSJumpRace.Stage > 0 ? $"Stage {BSJumpRace.Stage + 1}" : "Finding Players...";
            _jumpMatchTapTxt.gameObject.SetActive(false);
            SetMatchFill(0f);

            var rng = new System.Random(BSJumpRace.Seed);
            int me = _jumpMatchTiles.Length - 1;
            for (int i = 0; i < _jumpMatchTiles.Length; i++)
            {
                _jumpMatchTiles[i].localScale = Vector3.zero;
                string avId = (i == me) ? MyAvatar : PickRandomAvatar(rng);
                _jumpMatchAvatars[i].sprite = Fest("avatar_" + avId);
            }

            FadeIn(_jumpMatch, ShadeIn);
            if (_jumpAnim != null) StopCoroutine(_jumpAnim);
            _jumpAnim = StartCoroutine(MatchmakingRoutine());
        }

        void SetMatchFill(float k)
        {
            float w = ((RectTransform)_jumpMatchFill.parent).rect.width;
            if (w < 1f) w = 760f;
            _jumpMatchFill.offsetMax = new Vector2(Mathf.Lerp(60f, w - 8f, Mathf.Clamp01(k)), -8f);
        }

        IEnumerator MatchmakingRoutine()
        {
            int me = _jumpMatchTiles.Length - 1;
            int total = BSJumpRace.TotalPlayers;
            StartCoroutine(PopInTile(_jumpMatchTiles[me]));
            BSAudioManager.Instance?.Knock(0.6f);
            BSAudioManager.Instance?.PlayUi("tap");
            yield return new WaitForSecondsRealtime(0.35f);

            // One by one, each with a knock in the hand as it lands, the count and the bar climbing between them.
            int others = me;
            const float gap = 0.1f;
            for (int i = 0; i < others; i++)
            {
                StartCoroutine(PopInTile(_jumpMatchTiles[i]));
                BSAudioManager.Instance?.Knock(0.32f);
                if (i % 2 == 0) BSAudioManager.Instance?.PlayUi("tap");
                float from = (float)i / others, to = (float)(i + 1) / others;
                for (float t = 0f; t < gap; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    float k = Mathf.Lerp(from, to, t / gap);
                    int count = Mathf.Clamp(Mathf.RoundToInt(k * total), 1, total);
                    _jumpMatchCountTxt.text = $"{count}/{total} Players";
                    SetMatchFill(k);
                    yield return null;
                }
            }
            _jumpMatchCountTxt.text = $"{total}/{total} Players";
            SetMatchFill(1f);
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
            // On the pier the players arrive one by one, a light tap in the hand for each.
            if (BSJumpRace.Step == 0) StartCoroutine(PierArrive());
        }

        bool _jumpPierArriving;

        IEnumerator PierArrive()
        {
            _jumpPierArriving = true;
            var come = new List<RectTransform>();
            for (int i = 0; i < _jumpBotTokens.Count; i++)
                if (_jumpBotTokens[i].gameObject.activeSelf) come.Add(_jumpBotTokens[i]);
            come.Reverse();                       // the far end of the pier first, the player last
            come.Add(_jumpMyToken);
            foreach (var t in come) t.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < come.Count && _jumpTrack.activeSelf; i++)
            {
                StartCoroutine(PopInTile(come[i]));
                bool me = come[i] == _jumpMyToken;
                if (me) BSAudioManager.Instance?.Knock(0.45f);
                else BSAudioManager.Instance?.Knock(0.22f);
                BSAudioManager.Instance?.PlayUi("tap");
                yield return new WaitForSecondsRealtime(me ? 0.25f : 0.12f);
            }
            foreach (var t in come) if (t != null) t.localScale = Vector3.one;
            _jumpPierArriving = false;
        }

        // ------------------------------------------------------------------ The race track

        /// The floats of a stage from the pier up to the prize stage: a zigzag that gets narrower and smaller far away.
        // Laid out for the stage and the screen each time the race opens: the first float a short hop from the pier's boards,
        // then rows right and left across the sea (the wider the screen, the wider they run) up to the prize island. The floats are spread evenly along it, each smaller with the distance, never so big
        // that two touch, and on a tablet's wider sea they are spread further apart and drawn bigger.
        Vector3[] _jumpPath = { new Vector3(0f, -600f, 330f), new Vector3(0f, 60f, 215f) };
        float _jumpHalfW = 540f, _jumpBottomY = -960f;

        Vector3 JumpPathAt(float u)
        {
            var path = _jumpPath;
            int last = path.Length - 1;
            float f = Mathf.Clamp01(u) * last;
            int i = Mathf.Min(Mathf.FloorToInt(f), last - 1);
            float t = f - i;
            Vector3 p0 = path[Mathf.Max(i - 1, 0)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(i + 2, last)];
            // Catmull-Rom: a smooth curve through every point.
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
        }

        /// The path is laid in rows across the sea, a snake: from the pier's boards to the right, up and back to the left, up
        /// and right again... to the island. Rows are far enough apart that no float covers the one behind it, and the number
        /// of rows is the one that lets the floats be biggest on this screen with this many floats.
        void BuildJumpPath(int pads)
        {
            var start = JumpPierPos + new Vector2(250f, 150f);         // a short hop up and right of the pier's boards
            var end = new Vector2(0f, 60f);                              // just under the prize island's steps
            float swing = Mathf.Clamp((_jumpHalfW - 200f) / 1.15f, 220f, 520f);   // the rows' half width
            Vector3[] best = null;
            float bestSize = -1f;
            for (int rows = 2; rows <= 6; rows++)
            {
                var path = SnakePath(start, end, swing, rows);
                float row = (end.y - start.y) / (rows - 1);
                float size = Mathf.Min(PathLength(path) / Mathf.Max(1, pads - 1) * 0.88f, row * 0.95f / 0.667f);
                if (size > bestSize) { bestSize = size; best = path; }
            }
            _jumpPath = best;
            _jumpPadMax = bestSize;
        }

        float _jumpPadMax = 330f;

        static Vector3[] SnakePath(Vector2 start, Vector2 end, float swing, int rows)
        {
            const float nearW = 330f, farW = 215f;
            float Width(float y) => Mathf.Lerp(nearW, farW, Mathf.InverseLerp(start.y, end.y, y));
            var pts = new List<Vector3> { new Vector3(start.x, start.y, Width(start.y)) };
            for (int r = 0; r < rows; r++)
            {
                float k = r / (float)(rows - 1), y = Mathf.Lerp(start.y, end.y, k), a = swing * Mathf.Lerp(1f, 0.78f, k);
                float d = r % 2 == 0 ? 1f : -1f;                 // the first row runs right, away from the pier
                if (r > 0) pts.Add(new Vector3(-d * a, y, Width(y)));
                if (r < rows - 1) pts.Add(new Vector3(d * a, y, Width(y)));
            }
            pts.Add(new Vector3(end.x, end.y, Width(end.y)));
            return pts.ToArray();
        }

        float PathLength(Vector3[] path)
        {
            var keep = _jumpPath;
            _jumpPath = path;
            float len = 0f;
            const int N = 200;
            for (int k = 1; k <= N; k++) len += Vector2.Distance(JumpPathAt((k - 1) / (float)N), JumpPathAt(k / (float)N));
            _jumpPath = keep;
            return len;
        }

        void LayoutJumpPads(int steps)
        {
            _jumpSteps = Mathf.Clamp(steps, 1, BSJumpRace.MaxSteps);
            int pads = JumpPadCount;
            _padPos = new Vector2[Mathf.Max(1, pads)];
            BuildJumpPath(pads);
            // Even spacing along the curve: its length measured in small pieces.
            const int N = 400;
            var len = new float[N + 1];
            for (int k = 1; k <= N; k++)
            {
                Vector3 a = JumpPathAt((k - 1) / (float)N), b = JumpPathAt(k / (float)N);
                len[k] = len[k - 1] + Vector2.Distance(a, b);
            }
            for (int i = 0; i < _jumpPads.Length; i++)
            {
                bool on = i < pads;
                _jumpPads[i].gameObject.SetActive(on);
                if (!on) continue;
                float want = pads == 1 ? 0f : len[N] * i / (pads - 1);
                int k = 0;
                while (k < N && len[k + 1] < want) k++;
                float seg = len[Mathf.Min(k + 1, N)] - len[k];
                float u = (k + (seg > 0.001f ? (want - len[k]) / seg : 0f)) / N;
                var p = JumpPathAt(u);
                _padPos[i] = new Vector2(p.x, p.y);
                float w = Mathf.Min(p.z, _jumpPadMax);             // never touching the next one or the row behind
                _jumpPads[i].sizeDelta = new Vector2(w, w * 184f / 276f);
                _jumpPads[i].anchoredPosition = _padPos[i];
            }
        }

        void OpenJumpTrack(bool autoPlay)
        {
            int stage = BSJumpRace.Stage;
            FitJumpBoard();                       // the screen's size first: the path is laid out for it
            LayoutJumpPads(BSJumpRace.TotalSteps);
            SetJumpSea(stage);
            _jumpTrackStageTxt.text = $"Stage {stage + 1}";
            _jumpTrackOpenChest.sprite = Fest($"jump_chest_{stage + 1}_open");
            _jumpTrackSignVal.text = BSJumpRace.GrandPrize.ToString();
            _jumpTrackTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);

            // A win not seen yet starts from the float before it; a fall starts from where they really stood.
            bool fromShown = autoPlay && !BSJumpRace.PendingFall;
            int showStep = fromShown ? BSJumpRace.ShownStep : BSJumpRace.Step;
            int showPl = fromShown ? BSJumpRace.ShownPlayers : BSJumpRace.Players;
            SetJumpStats(showStep, showPl);
            FitJumpBoard();
            // The floats already passed are under the sea when the race opens; the others float.
            for (int i = 0; i < _jumpPadSink.Length; i++) _jumpPadSink[i] = i + 1 < showStep ? 1f : 0f;

            _jumpTrackFooter.SetActive(false);
            _jumpTrackTapToClose = false;
            _jumpTrackTapToClaim = false;
            _jumpTrackCloseBtn.SetActive(!autoPlay);
            _jumpTrackPlayBtn.SetActive(!autoPlay);

            ClearJumpFx();
            foreach (var t in _jumpTemps) if (t != null) Destroy(t.gameObject);
            _jumpTemps.Clear();

            // Populate avatar sprites deterministically for this run
            var rng = new System.Random(BSJumpRace.Seed);
            _jumpMyAvatar.sprite = Fest("avatar_" + MyAvatar);
            for (int i = 0; i < _jumpBotAvatars.Count; i++)
                _jumpBotAvatars[i].sprite = Fest("avatar_" + PickRandomAvatar(rng));

            PlaceTokensAtStep(showStep, showPl);
            ShowNextGlow(showStep);
            MoveJumpTrackSea();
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

        void SetJumpStats(int step, int players)
        {
            _jumpTrackLvlTxt.text = $"Levels {step}/{_jumpSteps}";
            _jumpTrackPlTxt.text = $"Players {players}/{BSJumpRace.TotalPlayers}";
        }

        /// The glow under the float the player jumps to next.
        void ShowNextGlow(int step)
        {
            bool on = step < JumpPadCount;
            _jumpPadGlow.gameObject.SetActive(on);
            if (on) _jumpPadGlow.rectTransform.sizeDelta = _jumpPads[step].sizeDelta * 1.22f;
        }

        Vector2 StepAnchor(int step)
        {
            if (step <= 0) return JumpPierPos + new Vector2(0f, 40f);
            if (step <= JumpPadCount) return _padPos[step - 1] + new Vector2(0f, 26f * PadScale(step));
            return JumpStagePos + new Vector2(0f, 40f);
        }

        float PadScale(int step) => step >= 1 && step <= JumpPadCount ? _jumpPads[step - 1].sizeDelta.x / 276f : 1f;

        void PlaceTokensAtStep(int step, int survivors)
        {
            _tokRest.Clear();
            _tokOn.Clear();
            _tokAir.Clear();
            var center = StepAnchor(step);
            int visibleBots = Mathf.Clamp(survivors - 1, 0, _jumpBotTokens.Count);
            float s = PadScale(step);

            for (int i = 0; i < _jumpBotTokens.Count; i++)
            {
                var rt = _jumpBotTokens[i];
                bool on = i < visibleBots;
                rt.gameObject.SetActive(on);
                if (!on) continue;
                Group(rt.gameObject).alpha = 1f;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
                Vector2 at;
                if (step == 0)
                {
                    // On the pier's planks, in two rows to the player's left: the front row level with the player, the back row
                    // a little higher and half a tile across, so all stand on the boards. Back ones drawn first.
                    bool back = i >= 4;
                    int slot = back ? i - 4 : i;
                    at = center + (back ? new Vector2(-38f - 72f * slot, 34f) : new Vector2(-74f - 72f * slot, -8f));
                    rt.SetAsFirstSibling();
                }
                else
                {
                    float angle = (i / (float)Mathf.Max(1, visibleBots)) * Mathf.PI * 2f + 0.4f;
                    at = center + new Vector2(Mathf.Cos(angle) * 62f * s, Mathf.Sin(angle) * 22f * s + 12f);
                }
                rt.anchoredPosition = at;
                SetTok(rt, at, step);
            }

            _jumpMyToken.gameObject.SetActive(true);
            Group(_jumpMyToken.gameObject).alpha = 1f;
            _jumpMyToken.localRotation = Quaternion.identity;
            _jumpMyToken.localScale = Vector3.one;
            var mine = center + new Vector2(0f, step == 0 ? -2f : -12f);
            _jumpMyToken.anchoredPosition = mine;
            _jumpMyToken.SetAsLastSibling();
            SetTok(_jumpMyToken, mine, step);
        }

        /// Another player at the back of the crowd, there only to fall in with the rest.
        RectTransform TempBot(Vector2 at, int on, System.Random rng)
        {
            var t = MakeJumpAvatarTile(_jumpTokens, "Extra", false, out var av);
            av.sprite = Fest("avatar_" + PickRandomAvatar(rng));
            Center(t, new Vector2(0.5f, 0.5f), at, new Vector2(96f, 96f));
            t.SetAsFirstSibling();
            SetTok(t, at, on);
            _jumpTemps.Add(t);
            return t;
        }

        List<RectTransform> ActiveBots()
        {
            var list = new List<RectTransform>();
            foreach (var rt in _jumpBotTokens) if (rt.gameObject.activeSelf) list.Add(rt);
            return list;
        }

        /// Open water at the side of the race, between where a player stands and where they jump to.
        readonly List<Vector2> _jumpSplashTaken = new List<Vector2>();

        /// Open water for one who falls: on the screen, clear of every float (sunk ones too), the prize island and the pier,
        /// and of the others falling at the same moment; on the wished side when it can be, as near as it can be.
        Vector2 OpenWater(Vector2 near, float side)
        {
            float hw = _jumpHalfW - 90f, low = _jumpBottomY + 150f, high = JumpStagePos.y - 186f - 40f;
            bool Clear(Vector2 p)
            {
                if (p.x < -hw || p.x > hw || p.y < low || p.y > high) return false;
                for (int i = 0; i < JumpPadCount; i++)
                {
                    var size = _jumpPads[i].sizeDelta;
                    if (Mathf.Abs(p.x - _padPos[i].x) < size.x * 0.5f + 45f && Mathf.Abs(p.y - _padPos[i].y) < size.y * 0.5f + 45f) return false;
                }
                var pier = JumpPierArtPos;
                if (Mathf.Abs(p.x - pier.x) < JumpPierWidth * 0.5f + 60f && Mathf.Abs(p.y - pier.y) < JumpPierWidth / 1.77f * 0.5f + 70f) return false;
                if (Mathf.Abs(p.x - JumpStagePos.x) < 340f && p.y > JumpStagePos.y - 260f) return false;
                foreach (var t in _jumpSplashTaken) if ((t - p).sqrMagnitude < 120f * 120f) return false;
                return true;
            }
            Vector2 best = near;
            float bestScore = float.MaxValue;
            for (float r = 140f; r <= 900f; r += 40f)
                for (int a = 0; a < 24; a++)
                {
                    float ang = a / 24f * Mathf.PI * 2f;
                    var p = near + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.6f);
                    if (!Clear(p)) continue;
                    float score = r + (Mathf.Sign(p.x - near.x) == side ? 0f : 160f) + (p.y > near.y + 40f ? 60f : 0f);
                    if (score < bestScore) { bestScore = score; best = p; }
                }
            if (bestScore == float.MaxValue) best = new Vector2(Mathf.Clamp(near.x + side * 260f, -hw, hw), Mathf.Clamp(near.y, low, high));
            _jumpSplashTaken.Add(best);
            return best;
        }

        Vector2 SideWater(Vector2 from, Vector2 to, int i)
        {
            float side = from.x > 1f ? 1f : from.x < -1f ? -1f : (i % 2 == 0 ? 1f : -1f);
            if (i % 3 == 2) side = -side;
            return OpenWater(Vector2.Lerp(from, to, 0.5f), side);
        }

        /// Where the player lands when they miss: open water beside the way to the next float.
        Vector2 MissWater(int fromStep)
        {
            var from = StepAnchor(fromStep);
            var to = StepAnchor(fromStep + 1);
            float side = from.x > 1f ? 1f : from.x < -1f ? -1f : (to.x >= 0f ? -1f : 1f);
            return OpenWater(Vector2.Lerp(from, to, 0.5f), side);
        }

        IEnumerator CountPlayers(int from, int to, float dur, int step)
        {
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                SetJumpStats(step, Mathf.RoundToInt(Mathf.Lerp(from, to, t / dur)));
                yield return null;
            }
            SetJumpStats(step, to);
        }

        IEnumerator PlayJumpAdvance()
        {
            int fromStep = BSJumpRace.ShownStep;
            int toStep = BSJumpRace.Step;
            _jumpSplashTaken.Clear();
            int fromPl = BSJumpRace.ShownPlayers;
            int toPl = BSJumpRace.Players;
            bool finish = toStep >= _jumpSteps;
            int toOn = finish ? JumpPadCount + 1 : toStep;
            var center = finish ? JumpStagePos + new Vector2(0f, 45f) : StepAnchor(toStep);
            var start = StepAnchor(fromStep);
            float s = finish ? 1f : PadScale(toStep);

            // Those who make it jump with the player; the rest (and, while the crowd is big, a couple more from its back) fall in.
            var bots = ActiveBots();
            int keep = Mathf.Min(Mathf.Clamp(toPl - 1, 0, _jumpBotTokens.Count), bots.Count);
            var fallers = bots.GetRange(keep, bots.Count - keep);
            int want = fromPl > toPl ? (toStep >= _jumpSteps - 1 ? 1 : 2) : 0;
            var rng = new System.Random(BSJumpRace.Seed + toStep * 31);
            for (int e = fallers.Count; e < want; e++)
                fallers.Add(TempBot(start + new Vector2((e % 2 == 0 ? -1f : 1f) * (fromStep == 0 ? 280f : 96f), 30f + e * 6f), fromStep, rng));

            yield return new WaitForSecondsRealtime(0.55f);

            BSAudioManager.Instance?.PlayUi("tap");
            BSAudioManager.Instance?.Tick();
            _jumpPadGlow.gameObject.SetActive(false);

            StartCoroutine(FlyToken(_jumpMyToken, center + new Vector2(0f, -10f), toOn, 0f, 0.62f, 175f));
            StartCoroutine(JumpTrail(_jumpMyToken, 0.72f));
            for (int i = 0; i < keep; i++)
            {
                float ang = (i / (float)Mathf.Max(1, keep)) * Mathf.PI * 2f + 0.3f;
                var dest = center + new Vector2(Mathf.Cos(ang) * 58f * s, Mathf.Sin(ang) * 20f * s + 12f);
                StartCoroutine(FlyToken(bots[i], dest, toOn, 0.04f + 0.04f * i, 0.58f, 155f));
            }
            for (int i = 0; i < fallers.Count; i++)
                StartCoroutine(HardFall(fallers[i], SideWater(fallers[i].anchoredPosition, center, i), 0.1f + 0.09f * i, false));

            yield return CountPlayers(fromPl, toPl, 0.65f, fromStep);
            SetJumpStats(toStep, toPl);
            StartCoroutine(PlusOne(center + new Vector2(70f, 90f)));

            // Bounce landed pad or prize stage
            if (!finish && toStep >= 1) StartCoroutine(BounceRect(_jumpPads[toStep - 1], 0.12f, 0.28f));
            if (finish) StartCoroutine(BounceRect(_jumpStageNode, 0.1f, 0.32f));

            BSAudioManager.Instance?.Tick();
            BSJumpRace.MarkJumpShown();
            ShowNextGlow(toStep);

            yield return new WaitForSecondsRealtime(0.5f);

            if (finish)
            {
                // On the prize island: the stage is won, and "Tap to Claim" waits under it, as in the user's video. The tap
                // opens the Congratulations flow; closed instead, the prize waits for the home page.
                BSJumpRace.CompleteStageWin();
                BSAudioManager.Instance?.PlayUi("win");
                if (_canvasRt != null) BSConfettiRain.Make(_canvasRt);
                StartCoroutine(BounceRect(_jumpTrackOpenChest.rectTransform, 0.22f, 0.4f));
                yield return new WaitForSecondsRealtime(0.6f);
                _jumpTrackTapTxt.text = "Tap to Claim";
                _jumpTrackCloseBtn.SetActive(true);
                _jumpTrackTapTxt.gameObject.SetActive(true);
                _jumpTrackFooter.SetActive(true);
                _jumpTrackTapToClaim = true;
                _jumpBusy = false;
                _jumpAnim = null;
                yield break;
            }
            _jumpTrackFooterMsg.text = $"Level {toStep}/{_jumpSteps} done!";
            _jumpTrackTapTxt.text = "Tap to Continue";
            _jumpTrackCloseBtn.SetActive(true);
            _jumpTrackTapTxt.gameObject.SetActive(true);
            _jumpTrackFooter.SetActive(true);
            _jumpTrackTapToClose = true;
            _jumpBusy = false;
            _jumpAnim = null;
        }

        IEnumerator PlayJumpFall()
        {
            int fromStep = Mathf.Min(BSJumpRace.Step, _jumpSteps - 1);
            int nextStep = fromStep + 1;
            _jumpSplashTaken.Clear();
            var nextCenter = StepAnchor(nextStep);
            var start = StepAnchor(fromStep);
            int fromPl = BSJumpRace.Players;
            float s = PadScale(nextStep);

            // A few go into the sea together with the player; the others jump across.
            var bots = ActiveBots();
            int fall = Mathf.Clamp(bots.Count - 1, 0, 2);
            var fallers = bots.GetRange(bots.Count - fall, fall);
            var rng = new System.Random(BSJumpRace.Seed + 977);
            for (int e = fallers.Count; e < 2; e++)
                fallers.Add(TempBot(start + new Vector2((e % 2 == 0 ? -1f : 1f) * (fromStep == 0 ? 280f : 96f), 30f + e * 6f), fromStep, rng));
            int jumpers = bots.Count - fall;

            yield return new WaitForSecondsRealtime(0.55f);
            _jumpPadGlow.gameObject.SetActive(false);

            for (int i = 0; i < jumpers; i++)
            {
                float ang = (i / (float)Mathf.Max(1, jumpers)) * Mathf.PI * 2f + 0.3f;
                var dest = nextCenter + new Vector2(Mathf.Cos(ang) * 58f * s, Mathf.Sin(ang) * 20f * s + 10f);
                StartCoroutine(FlyToken(bots[i], dest, nextStep, 0.04f * i, 0.56f, 150f));
            }
            for (int i = 0; i < fallers.Count; i++)
                StartCoroutine(HardFall(fallers[i], SideWater(fallers[i].anchoredPosition, nextCenter, i), 0.08f + 0.1f * i, false));

            int left = Mathf.Max(jumpers + 1, Mathf.RoundToInt(fromPl * 0.72f));
            StartCoroutine(CountPlayers(fromPl, left, 0.9f, fromStep));

            // The player misses and goes down hard into the sea.
            yield return HardFall(_jumpMyToken, MissWater(fromStep), 0.2f, true);

            yield return new WaitForSecondsRealtime(0.35f);

            // The challenge is over: Race Over (design 15), Try Again once the cooldown has run.
            BSJumpRace.EnterCooldown();
            RefreshJumpTimers();
            _jumpBusy = false;
            _jumpAnim = null;
            OpenJumpOver(fromStep, _jumpSteps);
        }

        /// A "+1" that rises over the float just reached (design 05).
        IEnumerator PlusOne(Vector2 at)
        {
            var t = MakeTxt(_jumpFx, "PlusOne", "+1", 64, new Color(1f, 0.86f, 0.22f));
            JumpFont(t);
            var rt = t.rectTransform;
            Center(rt, new Vector2(0.5f, 0.5f), at, new Vector2(160f, 90f));
            for (float k = 0f; k < 1f && t != null; k += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.9f)
            {
                rt.anchoredPosition = at + new Vector2(0f, 60f * k);
                rt.localScale = Vector3.one * (k < 0.2f ? Mathf.Lerp(0.4f, 1.15f, k / 0.2f) : 1f);
                t.color = new Color(1f, 0.86f, 0.22f, k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        /// Golden sparkles left behind the player's jump (designs 05, 12).
        IEnumerator JumpTrail(RectTransform rt, float dur)
        {
            string art = JumpArt("jump_sparkle", "icon_score_star");
            for (float t = 0f; t < dur; t += 0.05f)
            {
                StartCoroutine(Sparkle(rt.anchoredPosition, art));
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        IEnumerator Sparkle(Vector2 at, string art)
        {
            var img = MakeArt(_jumpFx, "Spark", "Festival/" + art, Color.white);
            img.raycastTarget = false;
            float size = UnityEngine.Random.Range(26f, 44f);
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), at + new Vector2(UnityEngine.Random.Range(-16f, 16f), UnityEngine.Random.Range(-16f, 16f)), new Vector2(size, size));
            for (float k = 0f; k < 1f && img != null; k += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.6f)
            {
                img.rectTransform.localScale = Vector3.one * Mathf.Sin(Mathf.Min(1f, k * 1.3f) * Mathf.PI);
                img.color = new Color(1f, 1f, 1f, 1f - k);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        void OnJumpTapToHome()
        {
            if (_jumpBusy || _jumpPierArriving || !_jumpTrack.activeSelf) return;
            BSAudioManager.Instance?.PlayUi("tap");
            _jumpTrackPlayBtn.SetActive(false);
            FadeOut(_jumpTrack, PageFade);
        }

        void OnJumpPlayClicked()
        {
            HideNow(_jumpTrack);
            PlayLevel();
        }

        void OnJumpFooterTap()
        {
            if (_jumpTrackTapToClaim)
            {
                _jumpTrackTapToClaim = false;
                _jumpTrackFooter.SetActive(false);
                BSAudioManager.Instance?.PlayUi("tap");
                ShowJumpPrizeCards();
                return;
            }
            // Any tap once the jump is shown goes home, even if the flag was missed.
            if (!_jumpTrackTapToClose && _jumpBusy) return;
            _jumpTrackTapToClose = false;
            BSAudioManager.Instance?.PlayUi("tap");
            FadeOut(_jumpTrack, PageFade);
        }

        void OnJumpTrackClose()
        {
            // Closed before the fall was shown: the run still ends, so the state is clean.
            if (BSJumpRace.PendingFall)
            {
                BSJumpRace.EnterCooldown();
                RefreshJumpTimers();
                FadeOut(_jumpTrack, PageFade);
                return;
            }
            // In a race or not, the close goes straight back to the home page, and the race stays as it is (the user wants no
            // Leave Race? card here; the card is still built, unused, should it be wanted again).
            FadeOut(_jumpTrack, PageFade);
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

        static string PickRandomAvatar(System.Random rng)
        {
            string id = AvatarIds[rng.Next(AvatarIds.Length)];
            return Fest("avatar_" + id) != null ? id : DefaultAvatar;
        }
    }
}
