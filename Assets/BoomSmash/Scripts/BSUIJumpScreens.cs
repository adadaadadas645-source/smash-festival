using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Jump Race's cards, after Design/ZiplamaYarisi: How to Play (01, 09), Race Over (06, 15), Stage Complete (03, 14),
    /// Stage Unlocked (13), You Won (07, 18), Leave Race? (16) and Event Ended (19). Each part uses its new picture
    /// (Design/ziplama_ekranlari_promptlari.md) when it was added, else art the app already has.
    public partial class BSUIController
    {
        GameObject _jumpOver, _jumpDone, _jumpUnlock, _jumpWon, _jumpLeave, _jumpEnded;
        GameObject _jumpOverRetry;
        Text _jumpOverLevels, _jumpOverRetryTxt;
        Image _jumpOverRetryImg;
        Text _jumpDoneTitle, _jumpDoneGrand, _jumpDoneWinners, _jumpDoneReward;
        Image _jumpDoneChest;
        Text _jumpUnlockStage, _jumpUnlockLevels, _jumpUnlockPrize;
        Image _jumpUnlockChest;
        readonly Image[] _jumpUnlockNodes = new Image[3];
        readonly Image[] _jumpUnlockMarks = new Image[3];
        Text _jumpWonGrand, _jumpWonWinners, _jumpWonReward;
        readonly Image[] _jumpWonAvatars = new Image[5];
        int _jumpClaimCoins;
        bool _jumpPrizeTaken;

        static readonly Color JumpRed = new Color(0.62f, 0.08f, 0.08f);

        // ------------------------------------------------------------------ Parts

        /// A card as in the designs: the shade, the gold-rimmed blue card, the striped crown and the title plate, the close button.
        GameObject JumpCard(Transform root, string name, string title, float w, float h, UnityEngine.Events.UnityAction onClose, out RectTransform card, out Text titleTxt)
        {
            var dim = MakePanel(root, name, null, new Color(0f, 0.02f, 0.08f, 0.74f), false);
            Stretch(dim.rectTransform);
            var frame = MakePanel(dim.transform, "Panel", Fest(JumpArt("jump_card_frame", "ui_popup_panel")), Color.white);
            Center(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(w, h));
            card = frame.rectTransform;

            if (Fest("jump_title_crown") != null)
            {
                var crown = MakeArt(card, "Crown", "Festival/jump_title_crown", Color.white);
                crown.raycastTarget = false;
                Center(crown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 150f), new Vector2(w * 0.62f, w * 0.31f));
            }
            var plate = JImg(card, "TitlePlate", "jump_title_plate", "ui_popup_title", new Vector2(0.5f, 1f), new Vector2(0f, 20f), new Vector2(Mathf.Min(760f, w * 0.88f), 190f));
            titleTxt = MakeTxt(plate.transform, "Title", title, 64, new Color(1f, 0.92f, 0.36f));
            Stretch(titleTxt.rectTransform, 70, 30, 70, 26);
            titleTxt.resizeTextForBestFit = true;
            titleTxt.resizeTextMinSize = 36;
            titleTxt.resizeTextMaxSize = 64;

            if (onClose != null)
            {
                var close = MakeArtBtn(card, "Close", "btn_close", onClose);
                Center(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-20f, -10f), new Vector2(104f, 104f));
            }
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        Image JImg(Transform parent, string name, string newer, string older, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = MakeArt(parent, name, "Festival/" + JumpArt(newer, older), Color.white);
            img.raycastTarget = false;
            Center(img.rectTransform, anchor, pos, size);
            return img;
        }

        /// The cream panel that holds a card's words.
        RectTransform JBox(Transform parent, string name, Vector2 pos, Vector2 size, Vector2? anchor = null)
        {
            var box = MakePanel(parent, name, Fest(JumpArt("jump_cream_box", "ui_reward_tile")), Color.white);
            box.raycastTarget = false;
            Center(box.rectTransform, anchor ?? new Vector2(0.5f, 1f), pos, size);
            return box.rectTransform;
        }

        /// Words placed from the top of their parent.
        Text JText(Transform parent, string name, string text, int size, Color col, Vector2 pos, Vector2 box)
        {
            var t = MakeTxt(parent, name, text, size, col, TextAnchor.MiddleCenter, col != Navy && col != JumpRed);
            Center(t.rectTransform, new Vector2(0.5f, 1f), pos, box);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(18, size - 12);
            t.resizeTextMaxSize = size;
            return t;
        }

        /// A cream pill with an icon and its words ("100 Players").
        Text JPill(Transform parent, string name, string icon, string iconOld, string text, Vector2 pos, Vector2 size)
        {
            var pill = MakePanel(parent, name, Fest("jump_stat_pill") ?? _pillSprite, Fest("jump_stat_pill") != null ? Color.white : new Color(1f, 0.97f, 0.88f));
            pill.raycastTarget = false;
            Center(pill.rectTransform, new Vector2(0.5f, 1f), pos, size);
            var ic = MakeArt(pill.transform, "Icon", "Festival/" + JumpArt(icon, iconOld), Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.y * 0.62f, 0f), Vector2.one * size.y * 0.78f);
            var t = MakeTxt(pill.transform, "Txt", text, 34, Navy, TextAnchor.MiddleCenter, false);
            Stretch(t.rectTransform, size.y * 1.1f, 4, 14, 4);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 22;
            t.resizeTextMaxSize = 34;
            return t;
        }

        /// The "Jump Race" or "You Won!" wordmark if it was added, else the words in gold.
        void JLogo(Transform parent, string art, Vector2 pos, Vector2 size, int fontSize)
        {
            if (Fest(art) != null)
            {
                JImg(parent, "Logo", art, art, new Vector2(0.5f, 1f), pos, size);
                return;
            }
            var t = MakeTxt(parent, "Logo", art == "jump_logo_won" ? "You Won!" : JumpTitle, fontSize, new Color(1f, 0.86f, 0.20f));
            Center(t.rectTransform, new Vector2(0.5f, 1f), pos, new Vector2(size.x, fontSize * 1.5f));
        }

        /// A picture to fill the top of a card: the drawn scene if added, else the live-sea picture, with what stands in front.
        RectTransform JScene(Transform card, string art, Vector2 pos, Vector2 size)
        {
            var view = new GameObject("Scene", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            view.SetParent(card, false);
            Center(view, new Vector2(0.5f, 1f), pos, size);
            bool drawn = Fest(art) != null;
            var img = MakeArt(view, "Art", "Festival/" + (drawn ? art : "jump_modal_sea"), Color.white, false);
            img.raycastTarget = false;
            var sp = img.sprite;
            float aspect = sp != null ? sp.rect.width / sp.rect.height : 0.75f;
            // Covers the window, cut where it is too tall or too wide.
            var cover = size.x / size.y > aspect ? new Vector2(size.x, size.x / aspect) : new Vector2(size.y * aspect, size.y);
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), drawn ? Vector2.zero : new Vector2(0f, -cover.y * 0.12f), cover);
            return view;
        }

        Button JBtn(Transform parent, string name, string sprite, string label, int font, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var b = MakeBarBtn(parent, name, sprite, label, font, onClick);
            Center(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), pos, size);
            return b;
        }

        // ------------------------------------------------------------------ Build

        void BuildJumpScreens(Transform root)
        {
            BuildJumpHowTo(root);
            BuildJumpOver(root);
            BuildJumpDone(root);
            BuildJumpUnlock(root);
            BuildJumpWon(root);
            BuildJumpLeave(root);
            BuildJumpEnded(root);
        }

        bool _jumpHowToJoins;

        /// Design 09: three cream rows, each a small scene and its rule, and Let's Go.
        void BuildJumpHowTo(Transform root)
        {
            _jumpInfo = JumpCard(root, "JumpHowTo", "How to Play", 900f, 1520f, () => CloseCard(_jumpInfo), out var card, out _);
            string[] rules = { "Win levels\nto jump\nforward!", "Lose a\nlevel and\nyou are out!", "Reach the\nfinish and\nshare the\nprize!" };
            string[] old = { "info_step_cans", "jump_float_pad", "jump_chest_1_open" };
            for (int i = 0; i < 3; i++)
            {
                var row = JBox(card, "Rule" + (i + 1), new Vector2(0f, -330f - i * 400f), new Vector2(820f, 370f));
                string art = "jump_howto_" + (i + 1);
                bool drawn = Fest(art) != null;
                var pic = MakeArt(row, "Pic", "Festival/" + (drawn ? art : old[i]), Color.white);
                pic.raycastTarget = false;
                if (drawn) Center(pic.rectTransform, new Vector2(0f, 0.5f), new Vector2(285f, 0f), new Vector2(560f, 350f));
                else Center(pic.rectTransform, new Vector2(0f, 0.5f), new Vector2(210f, 0f), new Vector2(340f, 280f));
                if (!drawn && i == 1)
                {
                    // The fallback for the middle rule: a float, and the player's tile jumping off it.
                    var tile = MakeJumpAvatarTile(pic.transform, "Me", true, out var av);
                    av.sprite = Fest("avatar_seagull");
                    Center(tile, new Vector2(0.5f, 0.5f), new Vector2(60f, 90f), new Vector2(120f, 120f));
                    tile.localRotation = Quaternion.Euler(0f, 0f, -12f);
                }
                var t = MakeTxt(row, "Rule", rules[i], 40, Navy, TextAnchor.MiddleCenter, false);
                Center(t.rectTransform, new Vector2(1f, 0.5f), new Vector2(-180f, 0f), new Vector2(320f, 330f));
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 26;
                t.resizeTextMaxSize = 40;
            }
            JBtn(card, "Go", "btn_green_large", "Let's Go!", 58, new Vector2(0f, -1430f), new Vector2(540f, 150f), () =>
            {
                PlayerPrefs.SetInt(HowToSeenKey, 1);
                PlayerPrefs.Save();
                CloseCard(_jumpInfo);
                if (_jumpHowToJoins) JoinJumpRace();
            });
        }

        void OpenJumpHowTo(bool joins)
        {
            _jumpHowToJoins = joins;
            OpenCard(_jumpInfo);
            _jumpInfo.transform.SetAsLastSibling();
        }

        /// Design 15: the seagull in its lifebuoy, "You fell out of the race!", the levels done, Try Again, Back to Home.
        void BuildJumpOver(Transform root)
        {
            _jumpOver = JumpCard(root, "JumpOver", "Race Over", 860f, 1260f, CloseJumpOver, out var card, out _);
            var scene = JScene(card, "jump_raceover_scene", new Vector2(0f, -400f), new Vector2(760f, 520f));
            if (Fest("jump_raceover_scene") == null)
            {
                // Without the drawing: the player's own tile, sunk to its eyes in the sea.
                var buoy = MakeArt(scene, "Buoy", "Festival/avatar_lifebuoy", Color.white);
                buoy.raycastTarget = false;
                Center(buoy.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(300f, 300f));
            }
            var box = JBox(card, "Words", new Vector2(0f, -840f), new Vector2(760f, 300f));
            JText(box, "Txt", "You fell out of the race!\nTry again to reach the grand prize.", 36, Navy, new Vector2(0f, -90f), new Vector2(700f, 130f));
            _jumpOverLevels = JPill(box, "Levels", "jump_icon_levels", "icon_check", "0/7 Levels Completed", new Vector2(0f, -220f), new Vector2(560f, 84f));

            var retry = JBtn(card, "Retry", "btn_green_large", "Try Again", 56, new Vector2(0f, -1075f), new Vector2(540f, 140f), OnJumpRetry);
            _jumpOverRetry = retry.gameObject;
            _jumpOverRetryImg = retry.GetComponent<Image>();
            _jumpOverRetryTxt = retry.GetComponentInChildren<Text>();
            JBtn(card, "Home", "btn_blue_large", "Back to Home", 40, new Vector2(0f, -1195f), new Vector2(420f, 96f), CloseJumpOver);
        }

        void OpenJumpOver(int levelsDone, int steps)
        {
            _jumpOverLevels.text = $"{levelsDone}/{steps} Levels Completed";
            RefreshJumpOverTimer();
            OpenCard(_jumpOver);
            _jumpOver.transform.SetAsLastSibling();
        }

        /// Try Again waits for the cooldown and counts it down on itself.
        void RefreshJumpOverTimer()
        {
            if (_jumpOver == null || !_jumpOver.activeSelf) return;
            bool cooling = BSJumpRace.State == BSJumpRace.RunState.Cooldown && BSJumpRace.CooldownLeft > System.TimeSpan.Zero;
            _jumpOverRetryTxt.text = cooling ? "Try again in " + BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft) : "Try Again";
            _jumpOverRetryImg.sprite = Fest(cooling ? "btn_gray_large" : "btn_green_large");
            _jumpOverRetry.GetComponent<Button>().interactable = !cooling;
        }

        void OnJumpRetry()
        {
            if (BSJumpRace.State == BSJumpRace.RunState.Cooldown) return;
            HideNow(_jumpOver);
            HideNow(_jumpTrack);
            JoinJumpRace();
        }

        void CloseJumpOver()
        {
            CloseCard(_jumpOver);
            if (_jumpTrack.activeSelf) FadeOut(_jumpTrack, PageFade);
        }

        /// Design 14: the cheering seagull and the stage's chest on the podium, the grand prize and winners, the player's share.
        void BuildJumpDone(Transform root)
        {
            _jumpDone = JumpCard(root, "JumpDone", "Stage Complete!", 880f, 1440f, null, out var card, out _jumpDoneTitle);
            var scene = new GameObject("Scene", typeof(RectTransform)).GetComponent<RectTransform>();
            scene.SetParent(card, false);
            Center(scene, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(780f, 540f));
            JImg(scene, "Glow", "jump_reward_glow", "balloon_glow", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(620f, 620f));
            JImg(scene, "Podium", "jump_reward_podium", "prize_pedestal", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(720f, 300f));
            _jumpDoneChest = JImg(scene, "Chest", "jump_chest_1_open", "jump_chest_1_open", new Vector2(0.5f, 0f), new Vector2(110f, 330f), new Vector2(380f, 300f));
            if (Fest("jump_seagull_cheer") != null)
                JImg(scene, "Seagull", "jump_seagull_cheer", "jump_seagull_cheer", new Vector2(0.5f, 0f), new Vector2(-170f, 330f), new Vector2(360f, 360f));

            var info = JBox(card, "Info", new Vector2(0f, -800f), new Vector2(760f, 190f));
            _jumpDoneGrand = JPill(info, "Grand", "icon_coin", "icon_coin", "Grand Prize: 2500", new Vector2(0f, -55f), new Vector2(640f, 80f));
            _jumpDoneWinners = JPill(info, "Winners", "jump_icon_players", "icon_crown", "Winners: 5", new Vector2(0f, -140f), new Vector2(640f, 80f));

            var reward = JBox(card, "Reward", new Vector2(0f, -1060f), new Vector2(760f, 260f));
            var coin = MakeArt(reward, "Coin", "Festival/icon_coin", Color.white);
            coin.raycastTarget = false;
            Center(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(170f, 170f));
            JText(reward, "Hdr", "Your Reward", 38, Navy, new Vector2(80f, -70f), new Vector2(420f, 60f));
            _jumpDoneReward = JText(reward, "Val", "250", 96, JumpRed, new Vector2(80f, -165f), new Vector2(420f, 120f));
            JBtn(card, "Claim", "btn_green_large", "Claim Reward", 52, new Vector2(0f, -1300f), new Vector2(560f, 140f), () => StartCoroutine(ClaimJumpPrize(_jumpDone)));
        }

        /// Design 13: the next stage's chest with its lock open, the three stages, its levels and grand prize.
        void BuildJumpUnlock(Transform root)
        {
            _jumpUnlock = JumpCard(root, "JumpUnlock", "Stage Unlocked!", 860f, 1460f, () => CloseJumpCards(), out var card, out _);
            var scene = JScene(card, "jump_unlock_scene", new Vector2(0f, -380f), new Vector2(760f, 460f));
            if (Fest("jump_unlock_scene") == null)
            {
                JImg(scene, "Glow", "jump_reward_glow", "balloon_glow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
                JImg(scene, "Podium", "jump_reward_podium", "prize_pedestal", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(560f, 230f));
            }
            _jumpUnlockChest = JImg(scene, "Chest", "jump_chest_2", "jump_chest_2", new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(330f, 260f));
            _jumpUnlockChest.gameObject.SetActive(Fest("jump_unlock_scene") == null);
            JImg(scene, "Lock", "jump_icon_lock_open", "icon_check", new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(120f, 120f))
                .gameObject.SetActive(Fest("jump_unlock_scene") == null);

            // The three stages in a row: done ones ticked, the new one bright, the later one locked.
            var row = new GameObject("Stages", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(card, false);
            Center(row, new Vector2(0.5f, 1f), new Vector2(0f, -720f), new Vector2(700f, 200f));
            for (int i = 0; i < 2; i++)
                JImg(row, "Link" + i, "jump_stage_link", "ui_ribbon_gold", new Vector2(0.5f, 0.5f), new Vector2((i - 0.5f) * 230f, 0f), new Vector2(150f, 34f));
            for (int i = 0; i < 3; i++)
            {
                var node = JImg(row, "Node" + i, "jump_stage_node", "jump_stage_active", new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 230f, 0f), new Vector2(180f, 180f));
                _jumpUnlockNodes[i] = node;
                var chest = MakeArt(node.transform, "Chest", "Festival/jump_chest_" + (i + 1), Color.white);
                chest.raycastTarget = false;
                Center(chest.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 110f));
                _jumpUnlockMarks[i] = JImg(node.transform, "Mark", "jump_icon_check", "icon_check", new Vector2(0.5f, 0f), new Vector2(40f, 18f), new Vector2(70f, 70f));
            }

            var box = JBox(card, "Next", new Vector2(0f, -1010f), new Vector2(740f, 330f));
            _jumpUnlockStage = JText(box, "Stage", "Stage 2", 60, Navy, new Vector2(0f, -60f), new Vector2(600f, 80f));
            _jumpUnlockLevels = JPill(box, "Levels", "jump_icon_levels", "icon_check", "10 Levels", new Vector2(0f, -165f), new Vector2(560f, 80f));
            _jumpUnlockPrize = JPill(box, "Prize", "icon_coin", "icon_coin", "5000 Grand Prize", new Vector2(0f, -260f), new Vector2(560f, 80f));

            JBtn(card, "Start", "btn_green_large", "Start Next Stage", 48, new Vector2(0f, -1270f), new Vector2(580f, 140f), () =>
            {
                HideNow(_jumpUnlock);
                if (_jumpTrack.activeSelf) HideNow(_jumpTrack);
                _pendingJumpCoins = 0; // already in the counter; the next stage's search covers the page
                JoinJumpRace();
            });
            var later = MakeTxt(card, "Later", "Later", 40, Color.white);
            Center(later.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1385f), new Vector2(260f, 70f));
            later.raycastTarget = true;
            var lb = later.gameObject.AddComponent<Button>();
            lb.transition = Selectable.Transition.None;
            lb.onClick.AddListener(() => { BSAudioManager.Instance?.PlayUi("tap"); CloseJumpCards(); });
        }

        /// Designs 18, 07: the festival at night, "You Won!", the champion's stage with the winners, the shared prize and Claim.
        void BuildJumpWon(Transform root)
        {
            var page = new GameObject("JumpWon", typeof(RectTransform), typeof(Image));
            page.transform.SetParent(root, false);
            Stretch(page.GetComponent<RectTransform>());
            page.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.16f, 1f);
            _jumpWon = page;
            string bgArt = JumpArt("jump_won_bg", "prize_bg_festival");
            var bsp = Fest(bgArt);
            MakeCoverBg(page.transform, bgArt, bsp != null ? bsp.rect.width / bsp.rect.height : 852f / 1846f).raycastTarget = false;

            JLogo(page.transform, "jump_logo_won", new Vector2(0f, -250f), new Vector2(820f, 410f), 120);
            var ribbon = JImg(page.transform, "Champion", "jump_title_plate", "ui_ribbon_blue", new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(660f, 130f));
            Stretch(MakeTxt(ribbon.transform, "Txt", "Jump Race Champion", 44, Color.white).rectTransform, 60, 14, 60, 10);

            var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(page.transform, false);
            Center(stage, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(960f, 760f));
            if (Fest("jump_won_stage") != null)
                JImg(stage, "Art", "jump_won_stage", "jump_won_stage", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 760f));
            else
            {
                JImg(stage, "Glow", "jump_reward_glow", "balloon_glow", new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(700f, 700f));
                JImg(stage, "Art", "jump_float_stage", "jump_prize_stage", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(940f, 620f));
                JImg(stage, "Chest", "jump_chest_3_open", "jump_chest_3_open", new Vector2(0.5f, 0.5f), new Vector2(60f, 60f), new Vector2(430f, 340f));
            }
            if (Fest("jump_seagull_champion") != null)
                JImg(stage, "Seagull", "jump_seagull_champion", "jump_seagull_champion", new Vector2(0.5f, 0.5f), new Vector2(-250f, 90f), new Vector2(380f, 380f));
            for (int i = 0; i < _jumpWonAvatars.Length; i++)
            {
                var tile = MakeJumpAvatarTile(stage, "Winner" + i, i == 2, out var av);
                Center(tile, new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 150f, -190f), Vector2.one * (i == 2 ? 150f : 128f));
                _jumpWonAvatars[i] = av;
            }

            var panel = MakePanel(page.transform, "Info", Fest(JumpArt("jump_card_frame", "ui_popup_panel")), Color.white);
            panel.raycastTarget = false;
            Center(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 520f), new Vector2(860f, 470f));
            _jumpWonGrand = JPill(panel.transform, "Grand", "icon_coin", "icon_coin", "Grand Prize: 10000", new Vector2(0f, -80f), new Vector2(660f, 80f));
            _jumpWonWinners = JPill(panel.transform, "Winners", "jump_icon_players", "icon_crown", "Winners: 5", new Vector2(0f, -170f), new Vector2(660f, 80f));
            var reward = JBox(panel.transform, "Reward", new Vector2(0f, -330f), new Vector2(700f, 200f));
            var coin = MakeArt(reward, "Coin", "Festival/icon_coin", Color.white);
            coin.raycastTarget = false;
            Center(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(150f, 150f));
            JText(reward, "Hdr", "Your Reward", 36, Navy, new Vector2(80f, -55f), new Vector2(420f, 56f));
            _jumpWonReward = JText(reward, "Val", "1000", 88, JumpRed, new Vector2(80f, -135f), new Vector2(420f, 110f));

            var claim = MakeBarBtn(page.transform, "Claim", "btn_green_large", "Claim Reward", 56, () => StartCoroutine(ClaimJumpPrize(_jumpWon)));
            Center(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(600f, 160f));
            _jumpWon.SetActive(false);
        }

        /// Design 16: Keep Playing keeps the race, Leave Race ends it.
        void BuildJumpLeave(Transform root)
        {
            _jumpLeave = JumpCard(root, "JumpLeave", "Leave Race?", 820f, 1080f, () => CloseCard(_jumpLeave), out var card, out _);
            var scene = JScene(card, "jump_leave_scene", new Vector2(0f, -360f), new Vector2(720f, 440f));
            if (Fest("jump_leave_scene") == null)
                JImg(scene, "Island", "jump_prize_island", "jump_prize_island", new Vector2(0.5f, 0.5f), new Vector2(120f, 10f), new Vector2(360f, 360f));
            var box = JBox(card, "Words", new Vector2(0f, -700f), new Vector2(700f, 190f));
            JText(box, "Txt", "Your race progress will be lost!\nAre you sure you want to leave?", 34, Navy, new Vector2(0f, -95f), new Vector2(650f, 150f));
            JBtn(card, "Keep", "btn_green_large", "Keep Playing", 50, new Vector2(0f, -875f), new Vector2(540f, 130f), () =>
            {
                // The race stays; back to the home page.
                CloseCard(_jumpLeave);
                FadeOut(_jumpTrack, PageFade);
            });
            JBtn(card, "Leave", "btn_red_large", "Leave Race", 44, new Vector2(0f, -1000f), new Vector2(480f, 110f), () =>
            {
                BSJumpRace.Abandon();
                RefreshJumpTimers();
                CloseCard(_jumpLeave);
                FadeOut(_jumpTrack, PageFade);
            });
        }

        void OpenJumpLeave()
        {
            OpenCard(_jumpLeave);
            _jumpLeave.transform.SetAsLastSibling();
        }

        /// Design 19: the race of the day ended while the player was in it.
        void BuildJumpEnded(Transform root)
        {
            _jumpEnded = JumpCard(root, "JumpEnded", "Event Ended", 820f, 1320f, () => CloseCard(_jumpEnded), out var card, out _);
            var scene = JScene(card, "jump_ended_scene", new Vector2(0f, -430f), new Vector2(720f, 620f));
            if (Fest("jump_ended_scene") == null)
                JImg(scene, "Island", "jump_prize_island", "jump_prize_island", new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(420f, 420f));
            if (Fest("jump_icon_alarm") != null)
                JImg(card, "Alarm", "jump_icon_alarm", "jump_icon_alarm", new Vector2(0.5f, 1f), new Vector2(0f, -760f), new Vector2(200f, 200f));
            var box = JBox(card, "Words", new Vector2(0f, -950f), new Vector2(700f, 190f));
            JText(box, "Txt", "Jump Race has ended!\nSee you at the next race!", 38, Navy, new Vector2(0f, -95f), new Vector2(650f, 150f));
            JBtn(card, "Ok", "btn_green_large", "OK", 60, new Vector2(0f, -1170f), new Vector2(460f, 140f), () => CloseCard(_jumpEnded));
        }

        void OpenJumpEnded()
        {
            BSJumpRace.SeenEnded();
            OpenCard(_jumpEnded);
            _jumpEnded.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ The stage's prize

        /// A stage won: its prize waits until it is claimed, also when the app was closed in between.
        void TickJumpPrize()
        {
            if (_jumpPrizing || _jumpBusy || _prizeDemo || _cupRising || _balComing || BSBackend.RaceEnded != null || !HomeIsFree()) return;
            if (BSJumpRace.PrizeWaits) { ShowJumpPrizeCards(); return; }
            if (BSJumpRace.EndedWaits) OpenJumpEnded();
        }

        /// Stage Complete after stages 1 and 2 (then Stage Unlocked), You Won after the last one.
        void ShowJumpPrizeCards()
        {
            if (!BSJumpRace.PrizeWaits) return;
            _jumpPrizing = true;
            _jumpPrizeTaken = false;
            int round = BSJumpRace.PrizeRound, coins = BSJumpRace.PrizeCoins, winners = BSJumpRace.PrizeWinners;
            int grand = BSJumpRace.PrizeOf(round - 1);
            _jumpClaimCoins = coins;
            BSAudioManager.Instance?.PlayUi("unlock");
            if (round >= BSJumpRace.StageCount)
            {
                _jumpWonGrand.text = $"Grand Prize: {grand}";
                _jumpWonWinners.text = $"Winners: {winners}";
                _jumpWonReward.text = coins.ToString();
                var rng = new System.Random(BSJumpRace.Seed + 5);
                for (int i = 0; i < _jumpWonAvatars.Length; i++)
                {
                    _jumpWonAvatars[i].sprite = Fest("avatar_" + (i == 2 ? MyAvatar : PickRandomAvatar(rng)));
                    _jumpWonAvatars[i].transform.parent.gameObject.SetActive(i == 2 || Mathf.Abs(i - 2) <= (winners - 1 + 1) / 2);
                }
                FadeIn(_jumpWon, PageFade);
                _jumpWon.transform.SetAsLastSibling();
                if (_canvasRt != null) BSConfettiRain.Make(_canvasRt);
                return;
            }
            _jumpDoneTitle.text = "Stage Complete!";
            _jumpDoneChest.sprite = Fest($"jump_chest_{round}_open");
            _jumpDoneGrand.text = $"Grand Prize: {grand}";
            _jumpDoneWinners.text = $"Winners: {winners}";
            _jumpDoneReward.text = coins.ToString();
            OpenCard(_jumpDone);
            _jumpDone.transform.SetAsLastSibling();
        }

        IEnumerator ClaimJumpPrize(GameObject from)
        {
            if (_jumpPrizeTaken) yield break;
            _jumpPrizeTaken = true;
            int round = BSJumpRace.PrizeRound, coins = _jumpClaimCoins;
            BSJumpRace.TakePrize();
            BSGameManager.Instance?.ClaimPrize(new BSBackend.Prize { coins = coins });
            if (from == _jumpWon) FadeOut(_jumpWon, PageFade); else CloseCard(from);
            yield return new WaitForSecondsRealtime(0.25f);
            if (round < BSJumpRace.StageCount)
            {
                // The next stage opens (design 13); the coins fly once the cards are gone.
                int next = Mathf.Clamp(round, 0, BSJumpRace.StageCount - 1);
                _jumpUnlockStage.text = $"Stage {next + 1}";
                _jumpUnlockLevels.text = $"{BSJumpRace.StepsOf(next)} Levels";
                _jumpUnlockPrize.text = $"{BSJumpRace.PrizeOf(next)} Grand Prize";
                _jumpUnlockChest.sprite = Fest($"jump_chest_{next + 1}");
                for (int i = 0; i < 3; i++)
                {
                    bool done = i < next, open = i == next;
                    _jumpUnlockNodes[i].color = open ? Color.white : new Color(0.85f, 0.85f, 0.9f, 1f);
                    _jumpUnlockNodes[i].rectTransform.localScale = Vector3.one * (open ? 1.12f : 0.92f);
                    _jumpUnlockMarks[i].gameObject.SetActive(!open);
                    _jumpUnlockMarks[i].sprite = Fest(done ? JumpArt("jump_icon_check", "icon_check") : JumpArt("jump_icon_lock", "btn_booster_locked"));
                }
                OpenCard(_jumpUnlock);
                _jumpUnlock.transform.SetAsLastSibling();
                _pendingJumpCoins = coins;
            }
            else
            {
                CloseJumpCards();
                FlyCoins(coins, BSGameManager.Instance != null ? BSGameManager.Instance.Coins : coins);
            }
            _jumpPrizing = false;
        }

        int _pendingJumpCoins;

        /// Back to the home page from the cards (and the track behind them), the coins flying into the counter.
        void CloseJumpCards()
        {
            if (_jumpUnlock.activeSelf) CloseCard(_jumpUnlock);
            if (_jumpTrack.activeSelf) FadeOut(_jumpTrack, PageFade);
            if (_pendingJumpCoins > 0 && BSGameManager.Instance != null)
            {
                FlyCoins(_pendingJumpCoins, BSGameManager.Instance.Coins);
                _pendingJumpCoins = 0;
            }
        }
    }
}
