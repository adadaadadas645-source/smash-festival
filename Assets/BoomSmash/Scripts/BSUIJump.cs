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
        Text _jumpIntroTimerTxt, _jumpIntroDescTxt, _jumpIntroCoolTxt, _jumpIntroStageTxt, _jumpIntroPlayersTxt, _jumpIntroLevelsTxt, _jumpIntroPrizeTxt;
        GameObject _jumpIntroStartBtn, _jumpIntroCoolPill;
        Material _jumpSeaWater;
        RectTransform _jumpIsland;
        Vector2 _jumpIslandRest;

        // Finding Players
        Text _jumpMatchCountTxt, _jumpMatchTapTxt;
        RectTransform[] _jumpMatchTiles;
        Image[] _jumpMatchAvatars;
        RectTransform _jumpMatchFill;
        bool _jumpMatchReady;

        // Track
        Text _jumpTrackStageTxt, _jumpTrackLvlTxt, _jumpTrackPlTxt, _jumpTrackTimerTxt, _jumpTrackSignVal;
        Image _jumpTrackOpenChest, _jumpPadGlow;
        RectTransform _jumpTrackBoard;
        RectTransform[] _jumpPads;
        RectTransform _jumpStartPier, _jumpStageNode;
        RectTransform _jumpMyToken;
        Image _jumpMyAvatar;
        readonly List<RectTransform> _jumpBotTokens = new List<RectTransform>();
        readonly List<Image> _jumpBotAvatars = new List<Image>();
        readonly List<RectTransform> _jumpTemps = new List<RectTransform>(); // extra players who only show to fall in
        RectTransform _jumpTokens;
        GameObject _jumpTrackCloseBtn, _jumpTrackFooter, _jumpTrackPlayBtn;
        Text _jumpTrackFooterMsg, _jumpTrackTapTxt;
        bool _jumpTrackTapToClose;
        int _jumpSteps = 7;           // the floats of the stage on show
        Vector2[] _padPos = new Vector2[0];

        bool _jumpBusy;
        float _jumpAutoWait;
        int _jumpLastSec = -1;
        Coroutine _jumpAnim;

        static readonly Vector2 JumpPierPos = new Vector2(0f, -665f);
        static readonly Vector2 JumpStagePos = new Vector2(0f, 385f);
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

            BuildJumpIntro(root);
            BuildJumpMatch(root);
            BuildJumpTrack(root);
            BuildJumpScreens(root); // How to Play and the cards after a race (BSUIJumpScreens.cs)
        }

        /// Design 08: the scene on top, the rules, players and levels, the grand prize ribbon, Join Race and the day's timer.
        void BuildJumpIntro(Transform root)
        {
            _jumpIntro = JumpCard(root, "JumpIntro", JumpTitle, 900f, 1500f, () => CloseCard(_jumpIntro), out var card, out _);

            var info = MakeArtBtn(card, "Info", "btn_info", () => OpenJumpHowTo(false));
            Center(info.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(54f, -34f), new Vector2(96f, 96f));

            // The scene: the drawn one if added, else the live sea with the floating prize island.
            var view = new GameObject("Scene", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            view.SetParent(card, false);
            Center(view, new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(800f, 640f));
            if (Fest("jump_intro_scene") != null)
            {
                var scene = MakeArt(view, "Art", "Festival/jump_intro_scene", Color.white, false);
                scene.raycastTarget = false;
                Center(scene.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 800f * 900f / 1024f));
            }
            else
            {
                var bg = MakeArt(view, "Sea", "Festival/jump_modal_sea", Color.white, false);
                bg.raycastTarget = false;
                Center(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(800f, 1066f));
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
                var island = MakeArt(view, "PrizeIsland", "Festival/jump_prize_island", Color.white);
                island.raycastTarget = false;
                _jumpIsland = island.rectTransform;
                _jumpIslandRest = new Vector2(70f, 30f);
                Center(_jumpIsland, new Vector2(0.5f, 0.5f), _jumpIslandRest, new Vector2(470f, 470f));
            }
            if (Fest("jump_seagull_point") != null)
            {
                var gull = MakeArt(view, "Seagull", "Festival/jump_seagull_point", Color.white);
                gull.raycastTarget = false;
                Center(gull.rectTransform, new Vector2(0f, 0f), new Vector2(190f, 210f), new Vector2(380f, 380f));
            }
            var ribbon = JImg(card, "StageRibbon", "jump_stage_ribbon", "ui_ribbon_gold", new Vector2(0.5f, 1f), new Vector2(0f, -760f), new Vector2(330f, 86f));
            _jumpIntroStageTxt = MakeTxt(ribbon.transform, "Txt", "Stage 1", 36, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_jumpIntroStageTxt.rectTransform, 30, 6, 30, 6);

            // The cream half under the scene.
            var box = JBox(card, "Rules", new Vector2(0f, -1110f), new Vector2(820f, 640f));
            _jumpIntroDescTxt = JText(box, "Desc", "Win levels in a row!\nKeep jumping and reach the grand prize!", 34, Navy, new Vector2(0f, -80f), new Vector2(760f, 110f));

            _jumpIntroPlayersTxt = JPill(box, "Players", "jump_icon_players", "icon_crown", "100 Players", new Vector2(-190f, -200f), new Vector2(340f, 90f));
            _jumpIntroLevelsTxt = JPill(box, "Levels", "jump_icon_levels", "icon_check", "7 Levels", new Vector2(190f, -200f), new Vector2(340f, 90f));

            var prize = JImg(box, "GrandRibbon", "jump_grand_ribbon", "ui_ribbon_blue", new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(640f, 170f));
            if (Fest("jump_grand_ribbon") == null)
            {
                var coin = MakeArt(prize.transform, "Coin", "Festival/icon_coin", Color.white);
                coin.raycastTarget = false;
                Center(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(80f, 4f), new Vector2(120f, 120f));
            }
            _jumpIntroPrizeTxt = MakeTxt(prize.transform, "Val", "2500\nGrand Prize", 40, Color.white);
            Center(_jumpIntroPrizeTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(60f, 2f), new Vector2(420f, 130f));
            _jumpIntroPrizeTxt.lineSpacing = 0.85f;

            var startBtn = MakeBarBtn(box, "StartBtn", "btn_green_large", "Join Race", 56, OnJumpStartClicked);
            Center(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -490f), new Vector2(540f, 140f));
            _jumpIntroStartBtn = startBtn.gameObject;

            // In the cooldown: the time to the next race, where Join Race was.
            var coolPill = MakeBar(box, "CoolTimer", "ui_timer");
            Center(coolPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -490f), new Vector2(420f, 96f));
            var cClk = MakeClock(coolPill.transform);
            Center(cClk.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(64f, 64f));
            _jumpIntroCoolTxt = MakeTxt(coolPill.transform, "Txt", "29m 59s", 44, Color.white);
            Stretch(_jumpIntroCoolTxt.rectTransform, 90, 0, 16, 0);
            _jumpIntroCoolPill = coolPill.gameObject;

            // The day's race: how long it lasts.
            var timerPill = MakeBar(box, "EventTimer", "ui_timer");
            Center(timerPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -606f), new Vector2(260f, 60f));
            var clk = MakeClock(timerPill.transform);
            Center(clk.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(44f, 44f));
            _jumpIntroTimerTxt = MakeTxt(timerPill.transform, "Txt", "23h 59m", 30, Color.white);
            Stretch(_jumpIntroTimerTxt.rectTransform, 58, 0, 10, 0);
        }

        /// Design 10: the logo, "Finding Players...", the platform filling with players, the bar and "Get ready to jump!".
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

            string sea = JumpArt("jump_sea_bg", "jump_track_bg");
            var sp = Fest(sea);
            var bg = MakeCoverBg(page.transform, sea, sp != null ? sp.rect.width / sp.rect.height : 850f / 1850f);
            bg.raycastTarget = false;

            JLogo(page.transform, "jump_logo", new Vector2(0f, -250f), new Vector2(760f, 380f), 96);

            var plate = JImg(page.transform, "Finding", "jump_title_plate", "ui_popup_title", new Vector2(0.5f, 1f), new Vector2(0f, -520f), new Vector2(620f, 150f));
            Stretch(MakeTxt(plate.transform, "Txt", "Finding Players...", 46, Color.white).rectTransform, 40, 14, 40, 10);

            // The platform, the player in the middle, the others round them.
            JImg(page.transform, "Platform", "jump_match_stage", "prize_pedestal", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(900f, 790f));
            var grid = new GameObject("Players", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(page.transform, false);
            Center(grid, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(800f, 600f));
            Vector2[] at =
            {
                new Vector2(-190f, 190f), new Vector2(0f, 220f), new Vector2(190f, 190f),
                new Vector2(-280f, 40f), new Vector2(280f, 40f),
                new Vector2(-250f, -120f), new Vector2(250f, -120f),
                new Vector2(-110f, -230f), new Vector2(110f, -230f),
                new Vector2(0f, 0f), // the player
            };
            _jumpMatchTiles = new RectTransform[at.Length];
            _jumpMatchAvatars = new Image[at.Length];
            for (int k = 0; k < at.Length; k++)
            {
                bool isMe = k == at.Length - 1;
                var tile = MakeJumpAvatarTile(grid, "Tile" + k, isMe, out var avImg);
                Center(tile, new Vector2(0.5f, 0.5f), at[k], Vector2.one * (isMe ? 230f : 140f));
                _jumpMatchTiles[k] = tile;
                _jumpMatchAvatars[k] = avImg;
            }

            // The bar fills as they come.
            var track = Fest("jump_progress_track") != null
                ? MakePanel(page.transform, "Bar", Fest("jump_progress_track"), Color.white)
                : MakePanel(page.transform, "Bar", _pillSprite, new Color(0.04f, 0.12f, 0.36f, 0.95f));
            track.raycastTarget = false;
            Center(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(760f, 64f));
            var fill = Fest("jump_progress_fill") != null
                ? MakePanel(track.transform, "Fill", Fest("jump_progress_fill"), Color.white)
                : MakePanel(track.transform, "Fill", _pillSprite, new Color(0.36f, 0.86f, 0.18f));
            fill.raycastTarget = false;
            _jumpMatchFill = fill.rectTransform;
            _jumpMatchFill.anchorMin = new Vector2(0f, 0f);
            _jumpMatchFill.anchorMax = new Vector2(0f, 1f);
            _jumpMatchFill.pivot = new Vector2(0f, 0.5f);
            _jumpMatchFill.offsetMin = new Vector2(6f, 6f);
            _jumpMatchFill.offsetMax = new Vector2(60f, -6f);

            _jumpMatchCountTxt = MakeTxt(page.transform, "CountLbl", "0/100 Players", 50, Color.white);
            Center(_jumpMatchCountTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 390f), new Vector2(700f, 70f));

            var ready = JBox(page.transform, "Ready", new Vector2(0f, 240f), new Vector2(620f, 130f), new Vector2(0.5f, 0f));
            JText(ready, "Txt", "Get ready to jump!", 42, Navy, new Vector2(0f, -65f), new Vector2(560f, 90f));

            _jumpMatchTapTxt = MakeTxt(page.transform, "TapContinue", "Tap to Continue", 46, Color.white);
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
            var stageImg = MakeArt(_jumpTrackBoard, "PrizeStage", "Festival/" + JumpArt("jump_float_stage", "jump_prize_stage"), Color.white);
            Center(stageImg.rectTransform, new Vector2(0.5f, 0.5f), JumpStagePos, new Vector2(560f, 372f));
            _jumpStageNode = stageImg.rectTransform;

            _jumpTrackOpenChest = MakeArt(stageImg.transform, "OpenChest", "Festival/jump_chest_1_open", Color.white);
            Center(_jumpTrackOpenChest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(268f, 208f));

            var sign = MakeGrandSign(stageImg.transform, out _jumpTrackSignVal);
            Center(sign, new Vector2(0.5f, 0.5f), new Vector2(-235f, 55f), new Vector2(204f, 186f));

            BuildJumpDecos(_jumpTrackBoard);

            // The glow under the next float (design 05).
            _jumpPadGlow = MakeArt(_jumpTrackBoard, "NextGlow", "Festival/" + JumpArt("jump_float_pad_glow", "balloon_glow"), new Color(1f, 0.86f, 0.36f, 0.8f));
            _jumpPadGlow.raycastTarget = false;
            Center(_jumpPadGlow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 220f));

            // Up to 15 floats; a stage shows as many as it has levels (LayoutJumpPads). Far ones first, so near ones overlap them.
            _jumpPads = new RectTransform[BSJumpRace.MaxSteps];
            for (int i = BSJumpRace.MaxSteps - 1; i >= 0; i--)
            {
                var pad = MakeArt(_jumpTrackBoard, "Pad" + (i + 1), "Festival/" + JumpArt("jump_float_pad", "jump_pad"), Color.white);
                pad.raycastTarget = false;
                Center(pad.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(276f, 184f));
                _jumpPads[i] = pad.rectTransform;
            }

            // Bottom start pier
            var pier = MakeArt(_jumpTrackBoard, "StartPier", "Festival/" + JumpArt("jump_float_pier", "jump_start_pier"), Color.white);
            Center(pier.rectTransform, new Vector2(0.5f, 0.5f), JumpPierPos, new Vector2(520f, 304f));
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
            var infoBtn = MakeArtBtn(page.transform, "InfoBtn", "btn_info", () => OpenJumpHowTo(false));
            Place(infoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(30f, -118f), new Vector2(104f, 104f));

            JLogo(page.transform, "jump_logo", new Vector2(0f, -170f), new Vector2(560f, 200f), 76);

            var closeBtn = MakeArtBtn(page.transform, "CloseBtn", "btn_close", OnJumpTrackClose);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-30f, -118f), new Vector2(104f, 104f));
            _jumpTrackCloseBtn = closeBtn.gameObject;

            var bar = MakePanel(page.transform, "StatsBox", Fest(JumpArt("jump_hud_bar", "ui_popup_panel")), Color.white);
            bar.raycastTarget = false;
            Center(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(780f, 180f));

            var ribbon = JImg(bar.transform, "StagePill", "jump_stage_ribbon", "ui_ribbon_gold", new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(310f, 82f));
            _jumpTrackStageTxt = MakeTxt(ribbon.transform, "Txt", "Stage 1", 36, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_jumpTrackStageTxt.rectTransform, 30, 6, 30, 6);

            _jumpTrackLvlTxt = JStat(bar.transform, "Levels", new Vector2(-185f, -10f), "Levels 0/7");
            _jumpTrackPlTxt = JStat(bar.transform, "Players", new Vector2(185f, -10f), "Players 100/100");

            var trackTimer = MakeBar(bar.transform, "Timer", "ui_timer");
            Center(trackTimer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -22f), new Vector2(250f, 58f));
            var tClk = Fest("jump_icon_stopwatch") != null ? MakeArt(trackTimer.transform, "Clock", "Festival/jump_icon_stopwatch", Color.white) : MakeClock(trackTimer.transform);
            Center(tClk.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(44f, 44f));
            _jumpTrackTimerTxt = MakeTxt(trackTimer.transform, "Txt", "23h 59m", 28, Color.white);
            Stretch(_jumpTrackTimerTxt.rectTransform, 56, 0, 12, 0);

            // Play (design 11): straight into the next level.
            var play = MakeBarBtn(page.transform, "PlayBtn", "btn_green_large", "Play", 64, OnJumpPlayClicked);
            Center(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(560f, 160f));
            _jumpTrackPlayBtn = play.gameObject;

            // Footer after a jump ("Tap to Continue", design 04)
            var footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(page.transform, false);
            Stretch(footer.GetComponent<RectTransform>());
            var footTap = footer.AddComponent<Button>();
            footTap.transition = Selectable.Transition.None;
            footTap.onClick.AddListener(OnJumpFooterTap);

            var footShade = MakePanel(footer.transform, "Shade", null, new Color(0f, 0.04f, 0.14f, 0.55f), false);
            Place(footShade.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1400f, 320f));

            _jumpTrackFooterMsg = MakeTxt(footer.transform, "Msg", "", 48, new Color(1f, 0.90f, 0.28f));
            Center(_jumpTrackFooterMsg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(920f, 76f));

            _jumpTrackTapTxt = MakeTxt(footer.transform, "TapTxt", "Tap to Continue", 50, Color.white);
            Center(_jumpTrackTapTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(600f, 76f));
            if (Fest("jump_tap_arrows") != null)
            {
                var arrows = MakeArt(_jumpTrackTapTxt.transform, "Arrows", "Festival/jump_tap_arrows", Color.white, false);
                arrows.raycastTarget = false;
                Center(arrows.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 70f));
                arrows.transform.SetAsFirstSibling();
            }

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
            var pill = Fest("jump_stat_pill") != null
                ? MakePanel(parent, name, Fest("jump_stat_pill"), Color.white)
                : MakePanel(parent, name, _pillSprite, new Color(1f, 0.96f, 0.86f));
            pill.raycastTarget = false;
            Center(pill.rectTransform, new Vector2(0.5f, 0.5f), at, new Vector2(330f, 76f));
            var t = MakeTxt(pill.transform, "Val", text, 34, Navy, TextAnchor.MiddleCenter, false);
            Stretch(t.rectTransform, 16, 4, 16, 4);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 22;
            t.resizeTextMaxSize = 34;
            return t;
        }

        // ------------------------------------------------------------------ Update / Tick

        void TickJump()
        {
            if (_jumpIntro == null) return;
            if (_jumpIntro.activeSelf) MoveJumpSea();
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
        }

        void MoveJumpSea()
        {
            float t = Time.unscaledTime;
            float up = Swell(0f, 2.8f, t);
            float tilt = Swell(0.08f, 2.8f, t) - Swell(-0.08f, 2.8f, t);
            float drift = Mathf.Sin(t * 0.72f) * 5f;

            if (_jumpIsland != null)
            {
                _jumpIsland.anchoredPosition = _jumpIslandRest + new Vector2(drift, up * 9f);
                _jumpIsland.localRotation = Quaternion.Euler(0f, 0f, tilt * 5f);
            }
            if (_jumpSeaWater != null)
            {
                _jumpSeaWater.SetFloat("_T", t);
                // Island waterline in jump_modal_sea pixels (1086 x 1448) for concentric spreading wave rings
                _jumpSeaWater.SetVector("_Island", new Vector4(643f + drift * 1.1f, 820f - up * 6f, 420f, 0f));
            }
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
                if (state == BSJumpRace.RunState.Cooldown) _jumpIntroCoolTxt.text = coolTxt;
                else if (_jumpIntroCoolPill.activeSelf) RefreshJumpIntro(); // the cooldown just ended: Join Race again
            }

            if (_jumpTrack.activeSelf) _jumpTrackTimerTxt.text = evTxt;
            RefreshJumpOverTimer();
        }

        // ------------------------------------------------------------------ Opening / Navigation

        void OpenJump()
        {
            if (JumpComingSoon)
            {
                ShowToast("Jump Race is coming soon!");
                return;
            }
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
            _jumpIntroPrizeTxt.text = $"{BSJumpRace.GrandPrize}\nGrand Prize";
            _jumpIntroTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.EventLeft);

            if (cooldown)
            {
                _jumpIntroDescTxt.text = "You fell out of the race!\nThe next Jump Race starts in:";
                _jumpIntroCoolTxt.text = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);
                _jumpIntroCoolPill.SetActive(true);
                _jumpIntroStartBtn.SetActive(false);
            }
            else
            {
                _jumpIntroDescTxt.text = $"Win {BSJumpRace.TotalSteps} levels in a row!\nKeep jumping and reach the grand prize!";
                _jumpIntroCoolPill.SetActive(false);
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
            _jumpMatchFill.offsetMax = new Vector2(Mathf.Lerp(60f, w - 6f, Mathf.Clamp01(k)), -6f);
        }

        IEnumerator MatchmakingRoutine()
        {
            int me = _jumpMatchTiles.Length - 1;
            StartCoroutine(PopInTile(_jumpMatchTiles[me]));
            yield return new WaitForSecondsRealtime(0.3f);
            int others = me;
            float dur = 2.2f;
            int nextTile = 0;
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                int count = Mathf.Clamp(Mathf.RoundToInt(k * BSJumpRace.TotalPlayers), 1, BSJumpRace.TotalPlayers);
                _jumpMatchCountTxt.text = $"{count}/{BSJumpRace.TotalPlayers} Players";
                SetMatchFill(k);
                int targetTile = Mathf.Min(others, Mathf.FloorToInt(k * others) + 1);
                while (nextTile < targetTile)
                {
                    StartCoroutine(PopInTile(_jumpMatchTiles[nextTile]));
                    BSAudioManager.Instance?.Tick();
                    if (nextTile % 2 == 0) BSAudioManager.Instance?.PlayUi("tap");
                    nextTile++;
                }
                yield return null;
            }
            while (nextTile < others)
            {
                StartCoroutine(PopInTile(_jumpMatchTiles[nextTile]));
                nextTile++;
            }
            _jumpMatchCountTxt.text = $"{BSJumpRace.TotalPlayers}/{BSJumpRace.TotalPlayers} Players";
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
        }

        // ------------------------------------------------------------------ The race track

        /// The floats of a stage from the pier up to the prize stage: a zigzag that gets narrower and smaller far away.
        void LayoutJumpPads(int steps)
        {
            _jumpSteps = Mathf.Clamp(steps, 1, BSJumpRace.MaxSteps);
            _padPos = new Vector2[_jumpSteps];
            const float low = -470f, high = 168f;
            float[] lanes = { 150f, 0f, -150f, 0f };
            for (int i = 0; i < _jumpSteps; i++)
            {
                float k = _jumpSteps == 1 ? 0f : i / (float)(_jumpSteps - 1);
                float y = Mathf.Lerp(low, high, k);
                // Seven alternate left and right; longer stages weave in three lanes so the floats keep room.
                float x = _jumpSteps <= 7
                    ? (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(140f, 110f, k)
                    : lanes[i % 4] * Mathf.Lerp(1.05f, 0.75f, k);
                _padPos[i] = new Vector2(x, y);
            }
            for (int i = 0; i < _jumpPads.Length; i++)
            {
                bool on = i < _jumpSteps;
                _jumpPads[i].gameObject.SetActive(on);
                if (!on) continue;
                float k = _jumpSteps == 1 ? 0f : i / (float)(_jumpSteps - 1);
                float scale = Mathf.Lerp(1.06f, 0.78f, k) * (_jumpSteps <= 7 ? 1f : _jumpSteps <= 10 ? 0.86f : 0.72f);
                _jumpPads[i].sizeDelta = new Vector2(276f, 184f) * scale;
                _jumpPads[i].anchoredPosition = _padPos[i];
            }
        }

        void OpenJumpTrack(bool autoPlay)
        {
            int stage = BSJumpRace.Stage;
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

            _jumpTrackFooter.SetActive(false);
            _jumpTrackTapToClose = false;
            _jumpTrackCloseBtn.SetActive(!autoPlay);
            _jumpTrackPlayBtn.SetActive(!autoPlay && BSJumpRace.State == BSJumpRace.RunState.Active);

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
            bool on = step < _jumpSteps;
            _jumpPadGlow.gameObject.SetActive(on);
            if (on) _jumpPadGlow.rectTransform.sizeDelta = _jumpPads[step].sizeDelta * 1.22f;
        }

        Vector2 StepAnchor(int step)
        {
            if (step <= 0) return JumpPierPos + new Vector2(0f, 40f);
            if (step <= _jumpSteps) return _padPos[step - 1] + new Vector2(0f, 26f * PadScale(step));
            return JumpStagePos + new Vector2(0f, 40f);
        }

        float PadScale(int step) => step >= 1 && step <= _jumpSteps ? _jumpPads[step - 1].sizeDelta.x / 276f : 1f;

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
                    // On the pier in a row beside the player (design 11), the rest a row behind.
                    int slot = i / 2 + 1;
                    float side = i % 2 == 0 ? -1f : 1f;
                    at = slot <= 2
                        ? center + new Vector2(side * slot * 112f, -6f)
                        : center + new Vector2(side * ((slot - 2) * 112f - 56f), 58f);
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
        static Vector2 SideWater(Vector2 from, Vector2 to, int i)
        {
            float sign = (from.x > 1f ? 1f : from.x < -1f ? -1f : (i % 2 == 0 ? 1f : -1f)) * (i % 3 == 2 ? -1f : 1f);
            float y = Mathf.Lerp(from.y, to.y, 0.5f) + UnityEngine.Random.Range(-30f, 25f);
            return new Vector2(sign * UnityEngine.Random.Range(318f, 382f), y);
        }

        /// Where the player lands when they miss: open water beside the way to the next float.
        Vector2 MissWater(int fromStep)
        {
            var from = StepAnchor(fromStep);
            var to = StepAnchor(fromStep + 1);
            float side = from.x > 1f ? 1f : from.x < -1f ? -1f : (to.x >= 0f ? -1f : 1f);
            return new Vector2(Mathf.Clamp(from.x + side * 230f, -390f, 390f), Mathf.Lerp(from.y, to.y, 0.55f));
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
            int fromPl = BSJumpRace.ShownPlayers;
            int toPl = BSJumpRace.Players;
            bool finish = toStep >= _jumpSteps;
            int toOn = finish ? _jumpSteps + 1 : toStep;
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
                // On the prize stage: the stage is won. Its card comes now; the prize also waits for the home page.
                BSJumpRace.CompleteStageWin();
                BSAudioManager.Instance?.PlayUi("win");
                if (_canvasRt != null) BSConfettiRain.Make(_canvasRt);
                StartCoroutine(BounceRect(_jumpTrackOpenChest.rectTransform, 0.22f, 0.4f));
                yield return new WaitForSecondsRealtime(0.9f);
                _jumpBusy = false;
                _jumpAnim = null;
                ShowJumpPrizeCards();
                yield break;
            }
            _jumpTrackFooterMsg.text = $"Level {toStep}/{_jumpSteps} done!";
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

        void OnJumpPlayClicked()
        {
            HideNow(_jumpTrack);
            PlayLevel();
        }

        void OnJumpFooterTap()
        {
            if (!_jumpTrackTapToClose) return;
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
            // In a race: Leave Race? (design 16). Keep Playing keeps the race, Leave Race ends it.
            if (BSJumpRace.State == BSJumpRace.RunState.Active && BSJumpRace.Step < BSJumpRace.TotalSteps) { OpenJumpLeave(); return; }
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
