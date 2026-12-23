using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Jump Race's cards, after Design/ZiplamaYarisi: How to Play (01, 09), Race Over (06, 15), Stage Complete (03, 14),
    /// Stage Unlocked (13), You Won (07, 18), Leave Race? (16) and Event Ended (19). Every size below was checked on a
    /// 1080 x 1920 and a 979 x 2119 canvas (a short and a tall phone): a card's parts are placed from its top edge
    /// (JTop), pictures keep their own shape, and a scene is cut round the part that matters (JScene's focus).
    public partial class BSUIController
    {
        GameObject _jumpOver, _jumpUnlock, _jumpEnded;
        GameObject _jumpOverRetry;
        Text _jumpOverLevels, _jumpOverRetryTxt;
        Image _jumpOverRetryImg;
        Text _jumpUnlockStage, _jumpUnlockLevels, _jumpUnlockPrize;
        readonly Image[] _jumpUnlockNodes = new Image[3];
        readonly Image[] _jumpUnlockMarks = new Image[3];
        Font _jumpFont;

        static readonly Color JumpRed = new Color(0.67f, 0.09f, 0.09f);
        static readonly Color JumpGold = new Color(1f, 0.886f, 0.314f);
        static readonly Color JumpCream = new Color(1f, 0.925f, 0.63f);

        // ------------------------------------------------------------------ Parts

        /// The width over the height of a picture, so that it is given a box of its own shape.
        static float JAsp(string art, float fallback)
        {
            var sp = Fest(art);
            return sp != null ? sp.rect.width / sp.rect.height : fallback;
        }

        /// The middle of a part whose top edge is <paramref name="top"/> below its parent's top.
        static Vector2 JTop(float top, float height, float x = 0f) => new Vector2(x, top - height * 0.5f);

        /// A card as in the designs: the shade, the gold-rimmed blue card, the striped crown and the title plate, the close button.
        GameObject JumpCard(Transform root, string name, string title, float w, float h, UnityEngine.Events.UnityAction onClose, out RectTransform card, out Text titleTxt, float y = -40f,
            float crownW = 0f, float crownY = 128f, float plateW = 0f, float plateY = 12f)
        {
            var dim = MakePanel(root, name, null, new Color(0f, 0.02f, 0.08f, 0.74f), false);
            Stretch(dim.rectTransform);
            var frame = MakePanel(dim.transform, "Panel", Fest("jump_card_frame"), Color.white);
            Center(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(w, h));
            card = frame.rectTransform;

            float cw = crownW > 0f ? crownW : w * 0.6f;
            JImg(card, "Crown", "jump_title_crown", new Vector2(0.5f, 1f), new Vector2(0f, crownY), new Vector2(cw, cw / JAsp("jump_title_crown", 2.62f)));
            float pw = plateW > 0f ? plateW : Mathf.Min(780f, w * 0.9f);
            var plate = JImg(card, "TitlePlate", "jump_title_plate", new Vector2(0.5f, 1f), new Vector2(0f, plateY), new Vector2(pw, pw / JAsp("jump_title_plate", 4.14f)));
            titleTxt = MakeTxt(plate.transform, "Title", title, 92, JumpGold);
            Stretch(titleTxt.rectTransform, pw * 0.13f, 46f, pw * 0.13f, 20f); // the plate's blue middle sits above its ribbon tails
            JFit(titleTxt, 40);
            titleTxt.gameObject.AddComponent<BSArcText>();

            if (onClose != null)
            {
                var close = MakeArtBtn(card, "Close", "btn_close", onClose);
                Center(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-14f, -6f), new Vector2(108f, 108f));
            }
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        Image JImg(Transform parent, string name, string art, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = MakeArt(parent, name, "Festival/" + art, Color.white);
            img.raycastTarget = false;
            Center(img.rectTransform, anchor, pos, size);
            return img;
        }

        /// Words shrink to fit their box, down to <paramref name="min"/>.
        static void JFit(Text t, int min)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
        }

        /// The cream panel that holds a card's words; the gold star ornament under them where <paramref name="ornament"/> says.
        RectTransform JBox(Transform parent, string name, Vector2 pos, Vector2 size, Vector2? anchor = null, float ornament = -1f, float ornamentWidth = 300f)
        {
            var box = MakePanel(parent, name, Fest("jump_cream_box"), Color.white);
            box.raycastTarget = false;
            Center(box.rectTransform, anchor ?? new Vector2(0.5f, 1f), pos, size);
            if (ornament >= 0f)
                JImg(box.transform, "Ornament", "jump_cream_ornament", new Vector2(0.5f, 0f), new Vector2(0f, ornament), new Vector2(ornamentWidth, ornamentWidth / JAsp("jump_cream_ornament", 6.7f)));
            return box.rectTransform;
        }

        /// Words placed by their middle from the top of their parent, navy on cream.
        Text JText(Transform parent, string name, string text, int size, Color col, Vector2 pos, Vector2 box)
        {
            var t = MakeTxt(parent, name, text, size, col, TextAnchor.MiddleCenter, col != Navy && col != JumpRed);
            Center(t.rectTransform, new Vector2(0.5f, 1f), pos, box);
            JFit(t, Mathf.Max(20, size - 14));
            return t;
        }

        /// A cream pill with an icon at its left and its words ("100 Players").
        Text JPill(Transform parent, string name, string icon, string text, Vector2 pos, Vector2 size, int fontSize = 36, Vector2? anchor = null)
        {
            var pill = MakeBar(parent, name, "jump_stat_pill");
            pill.raycastTarget = false;
            Center(pill.rectTransform, anchor ?? new Vector2(0.5f, 1f), pos, size);
            JImg(pill.transform, "Icon", icon, new Vector2(0f, 0.5f), new Vector2(size.y * 0.55f, 0f), Vector2.one * size.y * 0.95f);
            var t = MakeTxt(pill.transform, "Txt", text, fontSize, Navy, TextAnchor.MiddleCenter, false);
            Stretch(t.rectTransform, size.y * 1.05f, 4f, 18f, 2f);
            JFit(t, 22);
            return t;
        }

        /// The gold ribbon with the stage on it ("Stage 1").
        Text JRibbon(Transform parent, string text, Vector2 pos, float width, int fontSize)
        {
            var r = JImg(parent, "StageRibbon", "jump_stage_ribbon", new Vector2(0.5f, 1f), pos, new Vector2(width, width / JAsp("jump_stage_ribbon", 3.74f)));
            var t = MakeTxt(r.transform, "Txt", text, fontSize, Brown, TextAnchor.MiddleCenter, false);
            var h = r.rectTransform.sizeDelta.y;
            Stretch(t.rectTransform, width * 0.24f, h * 0.2f, width * 0.24f, h * 0.16f);
            JFit(t, 24);
            return t;
        }

        /// The "Jump Race" or "You Won!" wordmark, at its own shape.
        void JLogo(Transform parent, string art, Vector2 pos, float width)
        {
            var logo = JImg(parent, "Logo", art, new Vector2(0.5f, 1f), pos, new Vector2(width, width / JAsp(art, 2f)));
            if (!BSLoc.Active || art != "jump_logo") return;
            // The drawn logo says "Jump Race" in English: in another language its name is written in its place, in the logo's
            // gold with a dark rim, on a gentle arch.
            logo.enabled = false;
            float h = width / JAsp(art, 2f);
            var t = MakeTxt(logo.transform, "Name", JumpTitle, Mathf.RoundToInt(h * 0.42f), new Color(1f, 0.84f, 0.16f));
            Stretch(t.rectTransform);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rim = t.GetComponent<Outline>();
            if (rim != null) rim.effectDistance = new Vector2(h * 0.025f, -h * 0.025f);
            t.gameObject.AddComponent<BSArcText>().bend = 0.18f;
        }

        static Sprite _jumpSceneMask;

        /// White with its top corners rounded to <paramref name="radius"/> and its bottom ones square, sliced so the corners
        /// keep their size whatever the scene's.
        static Sprite CreateTopRoundedSprite(int w, int h, int radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float r = radius;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x < r ? r - x - 0.5f : (x > w - 1 - r ? x + 0.5f - (w - r) : 0f);
                    float dy = y > h - 1 - r ? y + 0.5f - (h - r) : 0f;
                    float a = dx > 0f && dy > 0f ? Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f) : 1f;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius + 2, 1, radius + 2, radius + 2));
        }

        /// A drawn scene filling the card's top inside its gold rim, as the designs frame their pictures. It covers the window, and where it must be cut, it is cut round <paramref name="focus"/> (0..1 across and down the picture), so
        /// a face or a chest is never cut off.
        RectTransform JScene(Transform card, string art, Vector2 pos, Vector2 size, Vector2 focus, bool goldRim = true)
        {
            // As on the user's references, the scene fills the card's top from the frame's gold rim on one side to the one on
            // the other and up to the rim's top under the title plate, its top corners following the rim's own inner curve (the
            // frame is drawn 1:1, its rim 48 wide at the sides, 47 at the top, its inner corners a 114 circle): no blue around it.
            // Only its lower edge is where the card asks, and that is under the cream box or the next thing on the card.
            if (_jumpSceneMask == null) _jumpSceneMask = CreateTopRoundedSprite(256, 256, 114);
            const float side = 48.5f, head = 47f;
            float cardW = card is RectTransform crt ? crt.sizeDelta.x : 0f;
            if (cardW > 0f) size.x = cardW - 2f * side;
            float bottom = pos.y - size.y * 0.5f;
            size.y = -head - bottom;
            pos = new Vector2(0f, -head - size.y * 0.5f);

            var window = MakePanel(card, "Scene", _jumpSceneMask, Color.white);
            window.raycastTarget = false;
            Center(window.rectTransform, new Vector2(0.5f, 1f), pos, size);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var view = window.rectTransform;
            // The title, its crown and the card's buttons stay over the scene.
            foreach (var n in new[] { "Crown", "TitlePlate", "Close", "Info" })
                card.Find(n)?.SetAsLastSibling();

            var img = MakeArt(view, "Art", "Festival/" + art, Color.white, false);
            img.raycastTarget = false;
            float aspect = JAsp(art, 1f);
            var cover = size.x / size.y > aspect ? new Vector2(size.x, size.x / aspect) : new Vector2(size.y * aspect, size.y);
            var spare = (cover - size) * 0.5f;
            var at = new Vector2(Mathf.Clamp(-(focus.x - 0.5f) * cover.x, -spare.x, spare.x), Mathf.Clamp((focus.y - 0.5f) * cover.y, -spare.y, spare.y));
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), at, cover);
            return view;
        }

        /// A big button whose word shrinks to fit it.
        Button JBtn(Transform parent, string name, string sprite, string label, int font, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, Vector2? anchor = null)
        {
            var b = MakeBarBtn(parent, name, sprite, label, font, onClick);
            Center(b.GetComponent<RectTransform>(), anchor ?? new Vector2(0.5f, 1f), pos, size);
            var t = b.GetComponentInChildren<Text>();
            if (t != null)
            {
                Stretch(t.rectTransform, size.y * 0.45f, 10f, size.y * 0.45f, 4f);
                JFit(t, Mathf.RoundToInt(font * 0.6f));
            }
            return b;
        }

        /// All of the race's words in the round display face of the designs (Lilita One), as built.
        void ApplyJumpFont(GameObject root)
        {
            if (root == null || _jumpFont == null) return;
            foreach (var t in root.GetComponentsInChildren<Text>(true)) JumpFont(t);
        }

        void JumpFont(Text t)
        {
            if (_jumpFont == null || t == null) return;
            t.font = _jumpFont;
            t.fontStyle = FontStyle.Normal; // the face is heavy already; Unity's made-up bold would blur it
        }

        // ------------------------------------------------------------------ Build

        void BuildJumpScreens(Transform root)
        {
            BuildJumpHowTo(root);
            BuildJumpOver(root);
            BuildJumpUnlock(root);
            BuildJumpEnded(root);
            BuildJumpCongrats(root); // BSUIJumpCongrats.cs
        }

        bool _jumpHowToJoins, _jumpHowToOpen;
        Coroutine _jumpHowToRun;
        RectTransform[] _jumpHowToBeats;           // what comes in, one after another
        Text _jumpHowToPlayers, _jumpHowToLevels, _jumpHowToPrize;
        Image[] _jumpHowToAvatars;

        /// How to Play over the darkened screen, as in the reference: the players, the levels, the prize island, the three
        /// stages' chests and the broken heart, each with its words, coming in one after another with gold arrows between
        /// the first ones; a tap brings the next at once, and once all are there a tap closes it.
        void BuildJumpHowTo(Transform root)
        {
            var shade = MakePanel(root, "JumpHowTo", null, new Color(0.01f, 0.02f, 0.07f, 0.975f), false); // as dark as the Duck Race's rules
            Stretch(shade.rectTransform, -4f, -4f, -4f, -4f);
            shade.gameObject.AddComponent<Tap>();
            _jumpInfo = shade.gameObject;
            var top = new Vector2(0.5f, 1f);
            JLogo(shade.transform, "jump_logo", new Vector2(0f, -200f), 640f);

            // 1. The players: a heap of tiles, the player's own in front.
            var heap = new GameObject("Players", typeof(RectTransform)).GetComponent<RectTransform>();
            heap.SetParent(shade.transform, false);
            Vector2[] at =
            {
                new Vector2(-105f, 60f), new Vector2(-35f, 60f), new Vector2(35f, 60f), new Vector2(105f, 60f),
                new Vector2(-70f, 10f), new Vector2(0f, 10f), new Vector2(70f, 10f),
                new Vector2(-35f, -40f), new Vector2(35f, -40f), new Vector2(0f, -85f),
            };
            _jumpHowToAvatars = new Image[at.Length];
            for (int k = 0; k < at.Length; k++)
            {
                bool me = k == at.Length - 1;
                var tile = MakeJumpAvatarTile(heap, "Tile" + k, me, out _jumpHowToAvatars[k]);
                Center(tile, new Vector2(0.5f, 0.5f), at[k] * 1.1f, Vector2.one * (me ? 100f : 84f));
            }
            _jumpHowToPlayers = JHowToText(shade.transform, "PlayersTxt");

            var arrow1 = JImg(shade.transform, "Arrow1", "info_arrow", top, Vector2.zero, new Vector2(150f, 131f));

            // 2. The levels: the ball knocking the cans over.
            var levels = JImg(shade.transform, "Levels", "info_step_cans", top, Vector2.zero, Vector2.one * 300f);
            _jumpHowToLevels = JHowToText(shade.transform, "LevelsTxt");

            var arrow2 = JImg(shade.transform, "Arrow2", "info_arrow", top, Vector2.zero, new Vector2(150f, 131f));

            // 3. The prize island with its chest of gold.
            var island = JImg(shade.transform, "Island", "jump_float_stage", top, Vector2.zero, new Vector2(360f, 243f));
            JImg(island.transform, "Chest", "jump_chest_1_open", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(172f, 134f));
            _jumpHowToPrize = JHowToText(shade.transform, "PrizeTxt");

            // 4. The three stages' chests, each bigger than the last, arrows between.
            var chests = new GameObject("Chests", typeof(RectTransform)).GetComponent<RectTransform>();
            chests.SetParent(shade.transform, false);
            for (int k = 0; k < 3; k++)
            {
                JImg(chests, "Chest" + k, "jump_chest_" + (k + 1), new Vector2(0.5f, 0.5f), new Vector2((k - 1) * 300f, 0f), new Vector2(170f, 128f));
                if (k == 2) continue;
                var a = JImg(chests, "To" + k, "info_arrow", new Vector2(0.5f, 0.5f), new Vector2((k - 0.5f) * 300f, 0f), new Vector2(84f, 73f));
                a.rectTransform.localEulerAngles = new Vector3(0f, 0f, 40f); // drawn going down to the right: turned to point right
            }
            var stagesTxt = JHowToText(shade.transform, "StagesTxt");
            stagesTxt.text = "Go on to the next stages for bigger rewards!";

            // 5. The warning: one level lost and the race is over.
            var heart = JImg(shade.transform, "Heart", "icon_heart_broken", top, Vector2.zero, Vector2.one * 140f);
            var loseTxt = JHowToText(shade.transform, "LoseTxt");
            loseTxt.text = "Lose a level and you are out of the race!";

            var hint = MakeTxt(shade.transform, "Hint", "Tap to Continue", 54, Color.white);
            Center(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(800f, 80f));
            JFit(hint, 36);

            _jumpHowToBeats = new[]
            {
                heap, _jumpHowToPlayers.rectTransform, arrow1.rectTransform,
                levels.rectTransform, _jumpHowToLevels.rectTransform, arrow2.rectTransform,
                island.rectTransform, _jumpHowToPrize.rectTransform,
                chests, stagesTxt.rectTransform,
                heart.rectTransform, loseTxt.rectTransform,
            };
            shade.gameObject.SetActive(false);
        }

        Text JHowToText(Transform parent, string name)
        {
            var t = MakeTxt(parent, name, "", 46, Color.white);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            JFit(t, 30);
            return t;
        }

        /// Laid out for the screen's real size: the steps share the height between the title and "Tap to Continue".
        void LayoutJumpHowTo()
        {
            var full = _canvasRt.rect;
            float W = full.width, H = full.height;
            const float head = 330f;
            float U = H - head - 200f, s = Mathf.Min(U * 0.2f, 320f);
            float Y(float f) => -(head + f * U);
            var top = new Vector2(0.5f, 1f);
            var b = _jumpHowToBeats;
            Center(b[0], top, new Vector2(-0.2f * W, Y(0.09f)), Vector2.one * s);
            b[0].localScale = Vector3.one * (s / 320f);
            Center(b[1], top, new Vector2(-0.2f * W, Y(0.205f)), new Vector2(0.52f * W, 110f));
            Center(b[2], top, new Vector2(0.27f * W, Y(0.11f)), new Vector2(150f, 131f));
            Center(b[3], top, new Vector2(0.2f * W, Y(0.30f)), Vector2.one * s);
            Center(b[4], top, new Vector2(0.2f * W, Y(0.415f)), new Vector2(0.52f * W, 80f));
            // Up and to the left of the cans, in the empty space between "Start with 100 players" and the island, clear of every
            // text (the user asked it moved there), pointing down to the island.
            Center(b[5], top, new Vector2(-0.04f * W, Y(0.36f)), new Vector2(150f, 131f));
            b[2].localScale = Vector3.one;
            b[5].localScale = new Vector3(-1f, 1f, 1f); // back down to the left, to the island
            Center(b[6], top, new Vector2(-0.2f * W, Y(0.55f)), new Vector2(s * 1.25f, s * 1.25f * 243f / 360f));
            Center(b[7], top, new Vector2(-0.2f * W, Y(0.665f)), new Vector2(0.56f * W, 120f));
            Center(b[8], top, new Vector2(0f, Y(0.775f)), new Vector2(W, 140f));
            b[8].localScale = Vector3.one * Mathf.Min(1f, W / 1000f);
            Center(b[9], top, new Vector2(0f, Y(0.85f)), new Vector2(0.94f * W, 70f));
            Center(b[10], top, new Vector2(-0.31f * W, Y(0.95f)), Vector2.one * Mathf.Min(150f, U * 0.1f));
            Center(b[11], top, new Vector2(0.13f * W, Y(0.95f)), new Vector2(0.66f * W, 170f));
            JFit(b[11].GetComponent<Text>(), 40); // as large as the other steps' words
        }

        void OpenJumpHowTo(bool joins)
        {
            _jumpHowToJoins = joins;
            _jumpHowToOpen = true;
            PlayerPrefs.SetInt(HowToSeenKey, 1);
            PlayerPrefs.Save();

            _jumpHowToPlayers.text = $"Start with {BSJumpRace.TotalPlayers} players";
            _jumpHowToLevels.text = $"Pass {BSJumpRace.TotalSteps} levels!";
            _jumpHowToPrize.text = $"Win your share of {BSJumpRace.GrandPrize} coins!";
            var rng = new System.Random(BSJumpRace.Seed + 11);
            for (int k = 0; k < _jumpHowToAvatars.Length; k++)
                _jumpHowToAvatars[k].sprite = Fest("avatar_" + (k == _jumpHowToAvatars.Length - 1 ? MyAvatar : PickRandomAvatar(rng)));

            LayoutJumpHowTo();
            _jumpInfo.transform.SetAsLastSibling();
            _jumpInfo.GetComponent<Tap>().Tapped = false;
            FadeIn(_jumpInfo, ShadeIn);
            if (_jumpHowToRun != null) StopCoroutine(_jumpHowToRun);
            _jumpHowToRun = StartCoroutine(JumpHowToRun());
        }

        /// Pictures spring in, words rise in under them, arrows grow; then "Tap to Continue" breathes until a tap.
        IEnumerator JumpHowToRun()
        {
            var tap = _jumpInfo.GetComponent<Tap>();
            var hint = Group(_jumpInfo.transform.Find("Hint").gameObject);
            hint.alpha = 0f;
            var rest = new Vector3[_jumpHowToBeats.Length];
            for (int k = 0; k < _jumpHowToBeats.Length; k++)
            {
                rest[k] = _jumpHowToBeats[k].localScale;
                _jumpHowToBeats[k].localScale = Vector3.zero;
            }
            yield return new WaitForSecondsRealtime(0.25f);
            for (int k = 0; k < _jumpHowToBeats.Length; k++)
            {
                var rt = _jumpHowToBeats[k];
                bool words = rt.GetComponent<Text>() != null;
                if (!words) BSAudioManager.Instance?.PlayUi(rt.name.StartsWith("Arrow") ? "whoosh" : "popupOpen");
                tap.Tapped = false;
                float dur = words ? 0.35f : 0.55f;
                for (float t = 0f; t < dur && !tap.Tapped; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    if (!_jumpInfo.activeSelf) yield break;
                    float x = t / dur;
                    float e = words ? 1f - (1f - x) * (1f - x) : 1f - Mathf.Exp(-7f * t) * Mathf.Cos(13f * t);
                    rt.localScale = rest[k] * e;
                    yield return null;
                }
                rt.localScale = rest[k];
                // A short pause after each step's words, none inside a step.
                if (words && !tap.Tapped)
                    for (float t = 0f; t < 0.45f && !tap.Tapped; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            }
            tap.Tapped = false;
            for (float t = 0f; !tap.Tapped; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                if (!_jumpInfo.activeSelf) yield break;
                hint.alpha = t < 0.5f ? t * 2f : 0.725f + 0.275f * Mathf.Cos((t - 0.5f) * 5f);
                yield return null;
            }
            BSAudioManager.Instance?.PlayUi("popupClose");
            CloseCard(_jumpInfo);
            _jumpHowToRun = null;
        }

        /// Once the rules were read on the way into a race (the first time), the race is joined when they close.
        void TickJumpHowTo()
        {
            if (!_jumpHowToOpen || _jumpInfo.activeSelf) return;
            _jumpHowToOpen = false;
            if (_jumpHowToJoins)
            {
                _jumpHowToJoins = false;
                JoinJumpRace();
            }
        }

        RectTransform _jumpOverTimer;
        Text _jumpOverTimerTxt;
        RectTransform _jumpOverFill;

        /// Laid out as the user's reference for this card (Design/ZiplamaYarisi/21_race_over_ref.png), measured from it at 1.152
        /// canvas units to its pixel: "Race Over" under its crown, the sad seagull in its lifebuoy, the cream box with the words,
        /// the levels done and their bar, the purple "Try again in" with the alarm clock (Try Again in green once it may),
        /// Back to Home, and the flowers in the bottom corners.
        void BuildJumpOver(Transform root)
        {
            const float k = 1.152f;
            float BY(float px) => -(px - 1030f) * k;   // a height on the reference, from the cream box's top
            // Top to bottom inside the 1530 card: the scene (-47..-700), the cream box (-688..-1088), 44 apart the purple
            // "Try again in" (-1132..-1282), 30 apart Back to Home (-1312..-1428), and 55 to the frame's gold rim (-1483).
            _jumpOver = JumpCard(root, "JumpOver", "Race Over", 961f, 1530f, CloseJumpOver, out var card, out _, -60f, 520f, 138f, 760f, -17f);
            _jumpOverCard = card;
            var close = card.Find("Close") as RectTransform;
            if (close != null) Center(close, new Vector2(1f, 1f), new Vector2(-71f, -35f), new Vector2(112f, 112f));
            JScene(card, "jump_raceover_scene", JTop(-47f, 653f), new Vector2(0f, 653f), new Vector2(0.5f, 0.5f));   // just under the cream box
            card.Find("TitlePlate")?.SetAsLastSibling();
            card.Find("Crown")?.SetSiblingIndex(card.Find("TitlePlate").GetSiblingIndex());
            if (close != null) close.SetAsLastSibling();

            var box = JBox(card, "Words", JTop(-688f, 403f), new Vector2(876f, 403f));
            JText(box, "Txt", "You fell out of the race!", 58, Navy, new Vector2(0f, BY(1083f)), new Vector2(820f, 70f));
            JImg(box, "Ornament", "jump_cream_ornament", new Vector2(0.5f, 1f), new Vector2(0f, BY(1130f)), new Vector2(369f, 369f / JAsp("jump_cream_ornament", 6.7f)));
            JText(box, "Sub", "Try again to reach the grand prize.", 38, Navy, new Vector2(0f, BY(1182f)), new Vector2(800f, 52f));
            var pill = MakeBar(box, "Levels", "jump_stat_pill");
            pill.raycastTarget = false;
            Center(pill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, BY(1287f)), new Vector2(760f, 144f));
            JImg(pill.transform, "Flag", "jump_icon_levels", new Vector2(0f, 0.5f), new Vector2(81f, 25f), new Vector2(104f, 104f));
            _jumpOverLevels = MakeTxt(pill.transform, "Txt", "0/7 Levels Completed", 42, Navy, TextAnchor.MiddleCenter, false);
            Center(_jumpOverLevels.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(29f, 31f), new Vector2(560f, 56f));
            JFit(_jumpOverLevels, 26);
            var track = MakeBar(pill.transform, "Bar", "jump_progress_track");
            track.raycastTarget = false;
            Center(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(29f, -32f), new Vector2(634f, 50f));
            var fill = MakeBar(track.transform, "Fill", "jump_progress_fill");
            fill.raycastTarget = false;
            _jumpOverFill = fill.rectTransform;
            _jumpOverFill.anchorMin = Vector2.zero;
            _jumpOverFill.anchorMax = new Vector2(0f, 1f);
            _jumpOverFill.pivot = new Vector2(0f, 0.5f);
            _jumpOverFill.offsetMin = new Vector2(6f, 6f);
            _jumpOverFill.offsetMax = new Vector2(60f, -6f);

            // "Try again in" on a purple plate while the race cools down; Try Again in green in its place once it may.
            var timer = MakeBar(card, "TryAgainIn", "jump_btn_purple");   // the purple button with no dark band low down
            timer.raycastTarget = false;
            _jumpOverTimer = timer.rectTransform;
            var btnAt = JTop(-1132f, 150f);
            var btnSize = new Vector2(600f, 150f);
            Center(_jumpOverTimer, new Vector2(0.5f, 1f), btnAt, btnSize);
            JImg(timer.transform, "Alarm", "jump_icon_alarm", new Vector2(0.5f, 0.5f), new Vector2(-188f, 0f), new Vector2(124f, 124f / JAsp("jump_icon_alarm", 1.0f)));
            var tin = MakeTxt(timer.transform, "In", "Try again in", 40, Color.white);
            Center(tin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(62f, 37f), new Vector2(400f, 52f));
            JFit(tin, 26);
            _jumpOverTimerTxt = MakeTxt(timer.transform, "Left", "29m 51s", 64, new Color(1f, 0.86f, 0.2f));
            Center(_jumpOverTimerTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(72f, -27f), new Vector2(420f, 74f));
            JFit(_jumpOverTimerTxt, 40);
            foreach (var (x, y, sz) in new[] { (-336f, 36f, 44f), (-362f, 4f, 28f), (336f, 36f, 44f), (362f, 4f, 28f) })
            {
                var spark = JImg(card, "Spark", JumpArt("jump_sparkle", "icon_score_star"), new Vector2(0.5f, 1f), btnAt + new Vector2(x, y), new Vector2(sz, sz));
                spark.color = new Color(1f, 0.95f, 0.7f, 1f);
            }

            var retry = JBtn(card, "Retry", "btn_green_large", "Try Again", 62, btnAt, btnSize, OnJumpRetry);
            _jumpOverRetry = retry.gameObject;
            _jumpOverRetryImg = retry.GetComponent<Image>();
            _jumpOverRetryTxt = retry.GetComponentInChildren<Text>();
            JBtn(card, "Home", "btn_blue_large", "Back to Home", 50, JTop(-1312f, 116f), new Vector2(540f, 116f), CloseJumpOver);

            if (Fest("jump_corner_flower") != null)
            {
                float fw = 190f, fh = fw / JAsp("jump_corner_flower", 1.2f);
                JImg(card, "FlowerL", "jump_corner_flower", new Vector2(0f, 0f), new Vector2(95f, 115f), new Vector2(fw, fh));
                JImg(card, "FlowerR", "jump_corner_flower", new Vector2(1f, 0f), new Vector2(-95f, 115f), new Vector2(fw, fh)).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        RectTransform _jumpOverCard;

        /// The card, its crown included (237 above its top, 1767 in all), fits between the screen's safe edges on any phone or
        /// tablet: it shrinks when the screen is shorter or narrower than it, and sits in the middle of the safe part.
        void FitJumpOver()
        {
            if (_jumpOverCard == null || _canvasRt == null) return;
            float h = _canvasRt.rect.height, w = _canvasRt.rect.width;
            float top = 0f, bottom = 0f;
            if (Screen.height > 0)
            {
                var safe = Screen.safeArea;
                top = Mathf.Max(0f, (Screen.height - safe.yMax) / Screen.height * h);
                bottom = Mathf.Max(0f, safe.yMin / Screen.height * h);
            }
            const float span = 1767f, crown = 237f;
            float fit = Mathf.Min(1f, Mathf.Min((h - top - bottom - 40f) / span, (w - 12f) / 975f));
            _jumpOverCard.localScale = new Vector3(fit, fit, 1f);
            // The span's middle on the safe part's middle: the card's centre sits half the crown's height below it.
            _jumpOverCard.anchoredPosition = new Vector2(0f, (bottom - top) * 0.5f - crown * 0.5f * fit);
        }

        void OpenJumpOver(int levelsDone, int steps)
        {
            FitJumpOver();
            _jumpOverLevels.text = $"{levelsDone}/{steps} Levels Completed";
            float k = steps > 0 ? Mathf.Clamp01(levelsDone / (float)steps) : 0f;
            float w = ((RectTransform)_jumpOverFill.parent).rect.width;
            if (w < 1f) w = 634f;
            _jumpOverFill.offsetMax = new Vector2(Mathf.Lerp(60f, w - 6f, k), -6f);
            _jumpOverFill.gameObject.SetActive(levelsDone > 0);
            RefreshJumpOverTimer();
            OpenCard(_jumpOver);
            _jumpOver.transform.SetAsLastSibling();
        }

        /// Try Again waits for the cooldown and counts it down on itself.
        void RefreshJumpOverTimer()
        {
            if (_jumpOver == null || !_jumpOver.activeSelf) return;
            bool cooling = BSJumpRace.State == BSJumpRace.RunState.Cooldown && BSJumpRace.CooldownLeft > System.TimeSpan.Zero;
            _jumpOverTimer.gameObject.SetActive(cooling);
            _jumpOverRetry.SetActive(!cooling);
            if (cooling) _jumpOverTimerTxt.text = BSJumpRace.FormatSpan(BSJumpRace.CooldownLeft);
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

        RectTransform _jumpUnlockCard;
        Image _jumpUnlockGlow;

        /// Laid out as the user's reference for this card (Design/ZiplamaYarisi/20_stage_unlocked_ref.png), measured from it at
        /// 1.152 canvas units to its pixel: the title under its crown, the open lock over the stage's chest, the three stages
        /// (done ticked, the new one glowing, the last locked), the cream box with "Stage N" between laurels, its levels and grand
        /// prize, Start Next Stage, Later, and the flowers in the bottom corners.
        void BuildJumpUnlock(Transform root)
        {
            const float k = 1.152f, w = 961f, h = 1659f;
            float Y(float px) => -(px - 250f) * k;   // a height on the reference, from the card's top
            float X(float px) => (px - 425f) * k;    // a place across the reference, from the card's middle
            _jumpUnlock = JumpCard(root, "JumpUnlock", "Stage Unlocked!", w, h, () => CloseJumpCards(), out var card, out _, -110f, 634f, 155f, 703f, -14f);
            _jumpUnlockCard = card;
            var close = card.Find("Close") as RectTransform;
            if (close != null) Center(close, new Vector2(1f, 1f), new Vector2(-66f, -23f), new Vector2(110f, 110f));
            JScene(card, "jump_unlock_scene", JTop(-47f, 853f), new Vector2(0f, 853f), new Vector2(0.5f, 0.5f));   // its water fades into the card's blue behind the stages
            // The scene sits under the title plate's ribbon tails, as on the reference.
            card.Find("TitlePlate")?.SetAsLastSibling();
            card.Find("Crown")?.SetSiblingIndex(card.Find("TitlePlate").GetSiblingIndex());
            if (close != null) close.SetAsLastSibling();

            // The three stages, linked.
            float ny = Y(980f);
            for (int i = 0; i < 2; i++)
                JImg(card, "Link" + i, "jump_stage_link", new Vector2(0.5f, 1f), new Vector2((i - 0.5f) * 283f, ny + 4f), new Vector2(130f, 130f / JAsp("jump_stage_link", 5.9f)));
            _jumpUnlockGlow = JImg(card, "Glow", "jump_reward_glow", new Vector2(0.5f, 1f), new Vector2(0f, ny + 6f), new Vector2(360f, 360f));
            _jumpUnlockGlow.color = new Color(1f, 0.92f, 0.55f, 0.6f);
            float[] nx = { X(178f), 0f, X(668f) };
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 232f : 214f;
                var node = JImg(card, "Node" + i, "jump_stage_node", new Vector2(0.5f, 1f), new Vector2(nx[i], ny), new Vector2(size, size * 1192f / 1096f));
                _jumpUnlockNodes[i] = node;
                float cw = size * 0.8f;
                JImg(node.transform, "Chest", "jump_chest_" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.06f), new Vector2(cw, cw / JAsp("jump_chest_1", 1.33f)));
                _jumpUnlockMarks[i] = JImg(node.transform, "Mark", "jump_icon_check", new Vector2(0.5f, 0.5f), new Vector2(size * 0.29f, -size * 0.36f), new Vector2(88f, 88f));
            }

            // The cream box: "Stage N" on its navy plate between laurels, the levels and the grand prize.
            var box = JBox(card, "Next", JTop(Y(1120f), 369f), new Vector2(864f, 369f));
            float lw = 104f, lh = lw / JAsp("jump_laurel", 0.62f);
            JImg(box, "LaurelL", "jump_laurel", new Vector2(0.5f, 1f), new Vector2(X(205f), -37f), new Vector2(lw, lh)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var lr = JImg(box, "LaurelR", "jump_laurel", new Vector2(0.5f, 1f), new Vector2(X(645f), -37f), new Vector2(lw, lh)).rectTransform;
            lr.localScale = new Vector3(-1f, 1f, 1f);
            lr.localRotation = Quaternion.Euler(0f, 0f, -18f);
            var plate = JImg(box, "StagePlate", "jump_stage_plate", new Vector2(0.5f, 1f), new Vector2(0f, -37f), new Vector2(415f, 109f));
            _jumpUnlockStage = MakeTxt(plate.transform, "Txt", "Stage 2", 62, Color.white);
            Stretch(_jumpUnlockStage.rectTransform, 40f, 10f, 40f, 12f);
            JFit(_jumpUnlockStage, 36);
            _jumpUnlockLevels = UnlockPill(box, "Levels", "jump_icon_levels", "10 Levels", -161f);
            _jumpUnlockPrize = UnlockPill(box, "Prize", "icon_coin", "3500 Grand Prize", -270f);

            JBtn(card, "Start", "btn_green_large", "Start Next Stage", 64, JTop(Y(1455f), 144f), new Vector2(714f, 144f), () =>
            {
                HideNow(_jumpUnlock);
                if (_jumpTrack.activeSelf) HideNow(_jumpTrack);
                _pendingJumpCoins = 0; // already in the counter; the next stage's search covers the page
                JoinJumpRace();
            });
            float ly = Y(1622f);
            for (int side = -1; side <= 1; side += 2)
            {
                var line = MakePanel(card, "LaterLine", null, new Color(1f, 0.82f, 0.25f, 1f), false);
                line.raycastTarget = false;
                Center(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(side * 168f, ly), new Vector2(116f, 7f));
            }
            var later = MakeTxt(card, "Later", "Later", 44, Color.white);
            Center(later.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, ly), new Vector2(200f, 70f));
            later.raycastTarget = true;
            var lb = later.gameObject.AddComponent<Button>();
            lb.transition = Selectable.Transition.None;
            lb.onClick.AddListener(() => { BSAudioManager.Instance?.PlayUi("tap"); CloseJumpCards(); });

            // The flowers in the bottom corners, once their picture is added (prompt 305).
            if (Fest("jump_corner_flower") != null)
            {
                float fw = 200f, fh = fw / JAsp("jump_corner_flower", 1.2f);
                JImg(card, "FlowerL", "jump_corner_flower", new Vector2(0f, 0f), new Vector2(100f, 118f), new Vector2(fw, fh));
                JImg(card, "FlowerR", "jump_corner_flower", new Vector2(1f, 0f), new Vector2(-100f, 118f), new Vector2(fw, fh)).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        /// A cream pill on the unlock card: its icon large at the left, the words in the middle.
        Text UnlockPill(Transform box, string name, string icon, string text, float y)
        {
            var pill = MakeBar(box, name, "jump_stat_pill");
            pill.raycastTarget = false;
            Center(pill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(657f, 88f));
            JImg(pill.transform, "Icon", icon, new Vector2(0f, 0.5f), new Vector2(86f, 2f), new Vector2(96f, 96f));
            var t = MakeTxt(pill.transform, "Txt", text, 48, Navy, TextAnchor.MiddleCenter, false);
            Stretch(t.rectTransform, 140f, 4f, 60f, 2f);
            JFit(t, 28);
            return t;
        }

        /// The race of the day ended while the player was in it, laid out as the reference the user drew for it: a wide card,
        /// the sunset pier scene filling its top, the gold alarm clock on the scene's lower edge, the words between two laurels
        /// over the star ornament, and a wide OK between the card's corner stars.
        void BuildJumpEnded(Transform root)
        {
            const float w = 945f, h = 1434f;
            _jumpEnded = JumpCard(root, "JumpEnded", "Event Ended", w, h, () => CloseCard(_jumpEnded), out var card, out _, -100f, 560f, 128f, 690f, 12f);
            var top = new Vector2(0.5f, 1f);
            // The close button at the end of the title plate.
            Center((RectTransform)card.Find("Close"), new Vector2(1f, 1f), new Vector2(-58f, 20f), new Vector2(108f, 108f));

            JScene(card, "jump_ended_scene", JTop(-47f, 918f), new Vector2(0f, 918f), new Vector2(0.5f, 0.5f));   // down under the cream box
            float aw = 300f;
            JImg(card, "Alarm", "jump_icon_alarm", top, new Vector2(0f, -848f), new Vector2(aw, aw / JAsp("jump_icon_alarm", 1.56f)));

            var box = JBox(card, "Words", JTop(-953f, 257f), new Vector2(858f, 257f), null, 46f, 380f);
            float lh = 180f, lw = lh * JAsp("jump_laurel", 0.62f);
            var laurelL = JImg(box, "LaurelL", "jump_laurel", new Vector2(0f, 1f), new Vector2(86f, -142f), new Vector2(lw, lh));
            laurelL.rectTransform.localEulerAngles = new Vector3(0f, 0f, 14f);
            var laurelR = JImg(box, "LaurelR", "jump_laurel", new Vector2(1f, 1f), new Vector2(-86f, -142f), new Vector2(lw, lh));
            laurelR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            laurelR.rectTransform.localEulerAngles = new Vector3(0f, 0f, -14f);
            JText(box, "Txt", "Jump Race has ended!", 76, Navy, new Vector2(0f, -76f), new Vector2(660f, 90f));
            JText(box, "Sub", "See you at the next race!", 52, Navy, new Vector2(0f, -152f), new Vector2(620f, 64f));

            JBtn(card, "Ok", "btn_green_large", "OK", 90, JTop(-1238f, 138f), new Vector2(553f, 138f), () => CloseCard(_jumpEnded));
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

        /// The stage's prize: the Congratulations flow, then (after stages 1 and 2) the next stage's card.
        void ShowJumpPrizeCards()
        {
            if (!BSJumpRace.PrizeWaits) return;
            _jumpPrizing = true;
            int round = BSJumpRace.PrizeRound, coins = BSJumpRace.PrizeCoins, winners = BSJumpRace.PrizeWinners;
            // Every stage, the last one too, ends with the Congratulations flow of the user's video (BSUIJumpCongrats.cs).
            StartCoroutine(JumpCongratsShow(round, coins, winners));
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
