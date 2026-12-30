using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BoomSmash
{
    /// The Captain's Balloon page: a lighthouse that scrolls, a bar of steps up its wall (the one of Arrow Smash's
    /// climb: it fills up to a plate that carries the number, stops turn green with a burst as it passes them), a deck
    /// with a chest at each stop and the captain's balloon beside it. The page opens where it was last seen and moves
    /// to where the player is now, the view following; a chest reached opens by itself.
    public partial class BSUIController
    {
        const float StepH = 125f, BarFoot = 480f, BarX = 100f, BarW = 108f, StopSize = 146f;
        const float TowerRing = 443f; // where that ring begins in the tower's picture, from its top
        const float TowerX = -50f, TowerW = 300f, DeckX = 226f, DeckW = 290f, ChestW = 214f, BalloonH = 660f;

        /// A transparent film (its picture over its alpha) with its own player; a still picture stands in until it runs.
        class PackedFilm
        {
            public VideoPlayer Player;
            public RawImage Screen;
            public bool Running;
        }

        class TouchNotice : MonoBehaviour, IPointerDownHandler
        {
            public System.Action On;
            public void OnPointerDown(PointerEventData e) => On?.Invoke();
        }

        GameObject _balPage, _balInfo, _balOpen;
        ScrollRect _balScroll;
        RectTransform _balWorld, _balFill, _balFlow, _balShine, _balHere, _balLamp, _balloon, _balPeek;
        Text _balHereTxt, _balTimer, _balBadgeTxt, _balNextTxt;
        CanvasGroup _balNext;
        Image _balStill;
        PackedFilm _balFilm, _chestFilm;
        readonly List<Image> _balStops = new List<Image>(), _balChests = new List<Image>();
        readonly List<GameObject> _balTicks = new List<GameObject>();
        bool[] _balLit;
        Coroutine _balRun;
        bool _balMoving;
        bool _balComing, _balHold; // after a win its page is still to open; the climb is being shown
        int _balTold = -1, _balSecond = -1;
        float _balAt, _balTop, _balNextFrom;

        RectTransform _chestCard, _chestPrizes;
        Image _chestStill;
        CanvasGroup _chestClaim;
        bool _chestTaken;

        static float StepY(float step) => BarFoot + step * StepH;

        // ------------------------------------------------------------------ Building

        static RectTransform AtFoot(Component c, float x, float y, float w, float h, float pivotY = 0f)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, pivotY);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RawImage Strip(Transform parent, string art, TextureWrapMode wrap, Rect uv)
        {
            var img = new GameObject(art, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            img.transform.SetParent(parent, false);
            img.raycastTarget = false;
            var tex = Fest(art).texture;
            tex.wrapMode = wrap;
            img.texture = tex;
            img.uvRect = uv;
            return img;
        }

        Image _balLantern;

        /// The lighthouse's top comes alive: its red flag (cut out of the picture, balloon_flag) waves in the wind from the
        /// pole by the star, and the lantern's light inside glows warmly, breathing slowly, with now and then a short flicker.
        /// Places are those in the 1020 x 1281 picture.
        void DressTowerTop(RectTransform top, float w, float h)
        {
            const float PW = 1020f, PH = 1281f;
            var lamp = MakeArt(top, "LanternGlow", "Festival/fx_coin_glow", new Color(1f, 0.82f, 0.35f, 0.6f), false);
            lamp.raycastTarget = false;
            var lr = lamp.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(470f / PW, 1f - 805f / PH);
            lr.pivot = new Vector2(0.5f, 0.5f);
            lr.anchoredPosition = Vector2.zero;
            lr.sizeDelta = new Vector2(w * 0.42f, w * 0.42f);
            _balLantern = lamp;

            if (Fest("balloon_flag") == null) return;
            var flag = MakeArt(top, "Flag", "Festival/balloon_flag", Color.white, false);
            flag.raycastTarget = false;
            var fr = flag.rectTransform;
            fr.anchorMin = fr.anchorMax = new Vector2(600f / PW, 1f - 63f / PH);
            fr.pivot = new Vector2(0f, 1f);
            fr.anchoredPosition = Vector2.zero;
            fr.sizeDelta = new Vector2(w * 420f / PW, h * 251f / PH);
            flag.gameObject.AddComponent<BSFlagWave>();
        }

        float _balFlicker, _balFlickerAt = 3f;

        /// The lantern's light: a slow warm breath, and every few seconds a quick flicker.
        void TickLantern()
        {
            if (_balLantern == null || !_balPage.activeInHierarchy) return;
            float t = Time.unscaledTime;
            float breath = 0.35f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 2.1f));
            if (t > _balFlickerAt) { _balFlicker = 0.35f; _balFlickerAt = t + 2.5f + Random.value * 3.5f; }
            if (_balFlicker > 0f)
            {
                _balFlicker -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                breath *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 47f));
            }
            var c = _balLantern.color;
            c.a = breath;
            _balLantern.color = c;
            _balLantern.rectTransform.localScale = Vector3.one * (0.92f + 0.12f * breath);
        }

        Image BalArt(string name, string art)
        {
            var img = MakeArt(_balWorld, name, "Festival/" + art, Color.white, false);
            img.raycastTarget = false;
            return img;
        }

        PackedFilm MakeFilm(Transform parent, string clipName, bool loop)
        {
            var clip = Resources.Load<VideoClip>("Video/" + clipName);
            var shader = Resources.Load<Shader>("Shaders/PackedAlphaFilm");
            if (clip == null || shader == null) return null;
            var film = new PackedFilm { Screen = new GameObject("Film", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>() };
            film.Screen.transform.SetParent(parent, false);
            film.Screen.raycastTarget = false;
            film.Screen.enabled = false;
            film.Screen.material = new Material(shader);
            // On an object that is always active, so it can get ready before its page is seen.
            var p = film.Player = gameObject.AddComponent<VideoPlayer>();
            p.playOnAwake = false;
            p.clip = clip;
            p.isLooping = loop;
            p.renderMode = VideoRenderMode.RenderTexture;
            p.targetTexture = new RenderTexture((int)clip.width, (int)clip.height, 0);
            p.audioOutputMode = VideoAudioOutputMode.None;
            p.skipOnDrop = true;
            film.Screen.texture = p.targetTexture;
            p.frameReady += (_, _) =>
            {
                p.sendFrameReadyEvents = false;
                film.Running = film.Screen.enabled = true;
            };
            return film;
        }

        static void RunFilm(PackedFilm film)
        {
            if (film == null) return;
            film.Running = film.Screen.enabled = false;
            film.Player.sendFrameReadyEvents = true;
            film.Player.Play();
        }

        static void RestFilm(PackedFilm film)
        {
            if (film == null) return;
            film.Player.Stop();
            film.Running = film.Screen.enabled = false;
        }

        void BuildBalloonPage(Transform root)
        {
            BuildBalloonBadge();
            _balLit = new bool[BSBalloon.Stops.Length];

            _balPage = new GameObject("BalloonPage", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D), typeof(TouchNotice));
            _balPage.transform.SetParent(root, false);
            Stretch((RectTransform)_balPage.transform);
            // While the label says Claim, nothing on the home page is for tapping: a tap opens the balloon.
            _claimWall = new GameObject("ClaimWall", typeof(RectTransform), typeof(Image), typeof(Button));
            _claimWall.transform.SetParent(root, false);
            Stretch((RectTransform)_claimWall.transform);
            _claimWall.GetComponent<Image>().color = Color.clear;
            var wall = _claimWall.GetComponent<Button>();
            wall.transition = Selectable.Transition.None;
            wall.onClick.AddListener(() => _claimFor = Mathf.Max(_claimFor, 10f));
            _claimWall.SetActive(false);
            _balPage.GetComponent<Image>().color = new Color(0.02f, 0.66f, 0.98f);
            _balPage.GetComponent<TouchNotice>().On = HidePeek;
            _balScroll = _balPage.GetComponent<ScrollRect>();
            _balScroll.viewport = (RectTransform)_balPage.transform;
            _balScroll.horizontal = false;
            _balScroll.movementType = ScrollRect.MovementType.Clamped;
            BuildBalloonHead();
            BuildChestOpening();
            _balPage.SetActive(false);
            BuildBalloonInfo(root);
        }

        /// Made when the page is first opened: it is tall, and laid out for the screen's real width.
        void BuildBalloonWorld()
        {
            _balWorld = new GameObject("World", typeof(RectTransform)).GetComponent<RectTransform>();
            _balWorld.SetParent(_balPage.transform, false);
            _balWorld.SetAsFirstSibling();
            _balWorld.anchorMin = Vector2.zero;
            _balWorld.anchorMax = new Vector2(1f, 0f);
            _balWorld.pivot = new Vector2(0.5f, 0f);
            _balWorld.anchoredPosition = Vector2.zero;
            _balScroll.content = _balWorld;

            float w = _canvasRt.rect.width;
            float groundH = w * 1536f / 1024f;
            // The lantern room's neck is as wide as the tower's wall.
            float topW = TowerW * 0.905f / 0.777f, topH = topW * 1281f / 1020f, towerTop = StepY(BSBalloon.Last) + 190f;
            _balTop = towerTop + topH + 420f;
            _balWorld.sizeDelta = new Vector2(0f, _balTop);

            // The sky's picture, every other copy mirrored so they join, the first one upside down on the ground's own sky.
            var sky = Strip(_balWorld, "balloon_sky", TextureWrapMode.Mirror, new Rect(0f, 1f, 1f, (_balTop - groundH) / groundH));
            AtFoot(sky, w / 2f, groundH - 1f, w, _balTop - groundH + 1f);
            AtFoot(BalArt("Ground", "balloon_ground"), w / 2f, 0f, w, groundH);
            BuildBalloonClouds(w, groundH);

            // Decks stand behind the tower's edge.
            var decks = new Image[BSBalloon.Stops.Length];
            for (int i = 0; i < decks.Length; i++)
            {
                float y = StepY(BSBalloon.Stops[i]);
                decks[i] = BalArt("Deck" + i, "balloon_deck");
                float dh = DeckW * 521f / 700f;
                AtFoot(decks[i], DeckX + DeckW / 2f, y - dh * 0.56f, DeckW, dh);
            }
            float towerFoot = w * 0.30f, tile = TowerW * 1264f / 493f;
            // The lantern room stands in one of the tower's golden rings, which hides where they meet.
            var towerTopArt = BalArt("TowerTop", "balloon_tower_top");
            AtFoot(towerTopArt, TowerX + TowerW * 0.487f + topW * (0.5f - 0.4476f), towerTop - 14f, topW, topH);
            DressTowerTop(towerTopArt.rectTransform, topW, topH);
            float tall = (towerTop - towerFoot) / tile;
            var tower = Strip(_balWorld, "balloon_tower", TextureWrapMode.Repeat, new Rect(0f, 1f - TowerRing / 1264f - tall, 1f, tall));
            AtFoot(tower, TowerX + TowerW / 2f, towerFoot, TowerW, towerTop - towerFoot);
            float plinth = w / 1024f * 1.17f;
            AtFoot(BalArt("Plinth", "balloon_foot"), 150f * plinth, (1536f - 1500f) * w / 1024f - 20f, 300f * plinth, 460f * plinth);

            BuildBalloonBar();

            for (int i = 0; i < decks.Length; i++)
            {
                int k = i;
                float y = StepY(BSBalloon.Stops[i]);
                var chest = MakeArt(_balWorld, "Chest" + i, "Festival/balloon_chest", Color.white);
                AtFoot(chest, DeckX + DeckW * 0.53f, y + 12f, ChestW, ChestW * 0.95f);
                var b = chest.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Peek(k));
                _balChests.Add(chest);
                var tick = BalArt("Tick" + i, "balloon_tick");
                AtFoot(tick, DeckX + DeckW * 0.53f + 74f, y + 2f, 104f, 82f);
                _balTicks.Add(tick.gameObject);
            }

            _balloon = new GameObject("Balloon", typeof(RectTransform)).GetComponent<RectTransform>();
            _balloon.SetParent(_balWorld, false);
            AtFoot(_balloon, 0f, 0f, 400f * BalloonH / 720f, BalloonH);
            _balStill = MakeArt(_balloon, "Still", "Festival/balloon_captain", Color.white);
            _balStill.raycastTarget = false;
            Center(_balStill.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BalloonH * 0.52f, BalloonH * 0.945f));
            _balFilm = MakeFilm(_balloon, "balloon_captain", true);
            if (_balFilm != null) Stretch(_balFilm.Screen.rectTransform);

            BuildPeek();
        }

        /// The sky is plain; the clouds are pictures of their own (balloon_cloud_1 to _4, prompt 308 in Design/balon_promptlari.md) that drift across it and come
        /// back in from the other side, behind the tower and its decks. Without the pictures the sky stays plain.
        void BuildBalloonClouds(float w, float groundH)
        {
            var arts = new System.Collections.Generic.List<string>();
            for (int i = 1; i <= 4; i++) if (Fest("balloon_cloud_" + i) != null) arts.Add("balloon_cloud_" + i);
            if (arts.Count == 0) return;
            var rng = new System.Random(7);
            int n = 0;
            for (float y = groundH * 0.62f; y < _balTop - 120f; y += 430f + (float)rng.NextDouble() * 260f, n++)
            {
                string art = arts[n % arts.Count];
                var sp = Fest(art);
                float cw = 300f + (float)rng.NextDouble() * 280f, ch = cw * sp.rect.height / sp.rect.width;
                var cloud = BalArt("Cloud" + n, art);
                cloud.color = new Color(1f, 1f, 1f, 0.85f + (float)rng.NextDouble() * 0.15f);
                AtFoot(cloud, (float)rng.NextDouble() * w, y, cw, ch);
                var drift = cloud.gameObject.AddComponent<BSCloudDrift>();
                drift.Width = w;
                drift.Speed = (n % 2 == 0 ? 1f : -1f) * (10f + (float)rng.NextDouble() * 16f);
            }
        }

        void BuildBalloonBar()
        {
            float foot = StepY(0f), top = StepY(BSBalloon.Last), inner = BarW * 65.8f / 140f;
            AtFoot(Strip(_balWorld, "balloon_bar", TextureWrapMode.Repeat, new Rect(0f, 0f, 1f, (top - foot) / (BarW * 624f / 140f))), BarX, foot, BarW, top - foot);
            _balFill = AtFoot(BalArt("Fill", "balloon_fill"), BarX, foot, inner, 0f);
            // A light runs up the green now and then, inside it.
            _balFlow = new GameObject("Flow", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            _balFlow.SetParent(_balWorld, false);
            AtFoot(_balFlow, BarX, foot, inner, 0f);
            var shine = MakeArt(_balFlow, "Shine", "Festival/fx_coin_glow", new Color(0.94f, 1f, 0.78f, 0.75f), false);
            shine.raycastTarget = false;
            _balShine = AtFoot(shine, inner / 2f, 0f, inner * 3.4f, 260f, 0.5f);
            for (int i = 1; i < BSBalloon.Last; i++)
            {
                if (System.Array.IndexOf(BSBalloon.Stops, i) >= 0) continue;
                AtFoot(MakePanel(_balWorld, "Notch", null, new Color(0.02f, 0.10f, 0.12f, 0.42f), false), BarX, StepY(i), inner, 4f).GetComponent<Image>().raycastTarget = false;
                AtFoot(MakePanel(_balWorld, "Notch", null, new Color(1f, 1f, 1f, 0.28f), false), BarX, StepY(i) - 3f, inner, 3f).GetComponent<Image>().raycastTarget = false;
            }
            _balLamp = AtFoot(BalArt("Lamp", "balloon_glow"), BarX, 0f, StopSize * 1.9f, StopSize * 1.9f, 0.5f);
            BarStop("balloon_stop_on", 0, out _);
            for (int i = 0; i < BSBalloon.Stops.Length; i++) _balStops.Add(BarStop("balloon_stop_off", BSBalloon.Stops[i], out _));
            var here = BarStop("balloon_here", 0, out _balHereTxt);
            here.name = "Here";
            _balHere = here.rectTransform;
        }

        /// A round badge of the bar; its middle is at 112 of the picture's 240 from the top.
        Image BarStop(string art, int number, out Text txt)
        {
            var b = BalArt("Stop" + number, art);
            AtFoot(b, BarX, StepY(number), StopSize, StopSize, 1f - 112f / 240f);
            txt = MakeTxt(b.transform, "N", number.ToString(), number > 99 ? 44 : 54, Color.white);
            Stretch(txt.rectTransform, 0f, StopSize * 16f / 240f, 0f, 0f);
            Fit(txt, number > 99 ? 44 : 54);
            return b;
        }

        void BuildBalloonHead()
        {
            var page = _balPage.transform;
            var plate = MakeArt(page, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(640f, 178f));
            var title = MakeTxt(plate.transform, "Text", "Captain's Balloon", 56, Color.white);
            Fit(title, 56);
            Stretch(title.rectTransform, 80, 12, 80, 0);
            var timer = MakeBar(page, "Timer", "ui_timer");
            timer.raycastTarget = false;
            Center(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -316f), new Vector2(256f, 70f));
            var clock = MakeClock(timer.transform);
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(62f, 62f));
            _balTimer = MakeTxt(timer.transform, "Left", "", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_balTimer.rectTransform, 66, 0, 12, 0);
            var info = MakeArtBtn(page, "Info", "btn_info", () => OpenGuide(_balInfo));
            Place(info.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(34f, -128f), new Vector2(124f, 124f));
            var close = MakeArtBtn(page, "Close", "btn_close", CloseBalloon);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-34f, -128f), new Vector2(124f, 124f));

            var next = MakeBar(page, "Next", "ui_timer");
            next.raycastTarget = false;
            Center(next.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(860f, 92f));
            _balNextTxt = MakeTxt(next.transform, "Text", "", 42, Brown, TextAnchor.MiddleCenter, false);
            Fit(_balNextTxt, 42);
            Stretch(_balNextTxt.rectTransform, 50, 4, 50, 4);
            _balNext = Group(next.gameObject);
            _balNext.blocksRaycasts = false;
        }

        void BuildBalloonInfo(Transform root) => _balInfo = MakeGuide(root, "BalloonInfo", "Captain's Balloon",
            ("info_step_cans", "Win levels in a row to rise!"),
            ("balloon_chest", "Reach a deck and open its chest!"),
            ("balloon_captain", "Lose and drop to your last chest!"));

        // ------------------------------------------------------------------ Opening and moving

        void OpenBalloon()
        {
            // What the last balloon still has to give comes first.
            if (BSBalloon.Over)
            {
                if (!_balPrizing) StartCoroutine(BalloonPrize());
                return;
            }
            OpenPage(_balPage);
            BeginBalloon();
        }

        bool _balPrizing;

        /// The ended balloon's chests that were reached and not opened: given together, over the home page, as the Duck Race's
        /// prize is; then the new balloon's page opens.
        IEnumerator BalloonPrize()
        {
            _balPrizing = true;
            int first = BSBalloon.Opened, chests = 0, coins = 0, lives = 0;
            var powers = new List<(BSPower power, int n)>();
            for (int i = first; i < BSBalloon.Stops.Length && BSBalloon.Stops[i] <= BSBalloon.Step; i++)
            {
                chests++;
                coins += BSBalloon.CoinsOf(i);
                lives += BSBalloon.LivesOf(i);
                foreach (var got in BSBalloon.PowersOf(i))
                {
                    int at = powers.FindIndex(p => p.power == got.power);
                    if (at < 0) powers.Add(got);
                    else powers[at] = (got.power, powers[at].n + got.n);
                }
            }
            var list = new List<(string art, string text)> { ("icon_coin", coins.ToString()), ("icon_heart", "+" + lives) };
            if (coins <= 0) list.RemoveAt(0);
            foreach (var (power, n) in powers) list.Add((BSPowers.Of(power).Icon, "+" + n));
            yield return PrizeShow("Captain's Balloon", "Won on your last balloon flight!", new BSBackend.Prize { coins = coins }, "balloon_chest_opened", null, () =>
            {
                for (int i = 0; i < chests; i++) BSBalloon.Open();
                BSGameManager.Instance.ClaimChest(0, lives, 0);
                foreach (var (power, n) in powers) BSPowers.Add(power, n);
            }, list, "balloon_end");
            yield return new WaitForSecondsRealtime(2.2f);
            for (float t = 0f; t < 2f && !HomeIsFree(); t += Time.unscaledDeltaTime) yield return null;
            _balPrizing = false;
            if (HomeIsFree()) OpenBalloon(); // else by itself, later (StartByItself)
        }

        /// The page as it was last seen, and from there on. A new balloon (and the first one of all) explains itself first.
        void BeginBalloon()
        {
            if (_balWorld == null) BuildBalloonWorld();
            float shown = BSBalloon.Shown;
            for (int i = 0; i < _balChests.Count; i++)
            {
                DressChest(i);
                _balLit[i] = false;
                _balStops[i].sprite = Fest("balloon_stop_off");
                _balStops[i].rectTransform.localScale = Vector3.one;
            }
            HidePeek();
            _balOpen.SetActive(false);
            _balTold = -1;
            _balMoving = false;
            _balScroll.enabled = true;
            PlaceBalloon(shown);
            LookAt(shown);
            TellNext();
            _balStill.enabled = true;
            RunFilm(_balFilm);
            if (_chestFilm != null) _chestFilm.Player.Prepare();
            if (_balRun != null) StopCoroutine(_balRun);
            if (BSBalloon.Fresh || !BSBalloon.IntroSeen)
            {
                BSBalloon.MarkFresh();
                BSBalloon.MarkIntro();
                OpenGuide(_balInfo);
                ShowNow(_balInfo);
            }
            _balRun = StartCoroutine(BalloonRun());
        }

        void CloseBalloon()
        {
            if (_balRun != null) StopCoroutine(_balRun);
            _balRun = null;
            _balHold = false;
            BSBalloon.MarkShown();
            ClosePage(_balPage);
        }

        void DressChest(int i)
        {
            bool open = i < BSBalloon.Opened;
            _balChests[i].sprite = Fest(open ? "balloon_chest_opened" : "balloon_chest");
            _balChests[i].rectTransform.sizeDelta = new Vector2(ChestW, ChestW * (open ? 574f / 560f : 516f / 560f));
            _balTicks[i].SetActive(open);
        }

        void TellNext()
        {
            int next = BSBalloon.NextStop, more = next - BSBalloon.Step;
            _balNextTxt.text = next < 0 ? "You reached the top!" : $"Win {more} more in a row for the next chest!";
            _balNextFrom = Time.unscaledTime;
        }

        void LookAt(float step)
        {
            float view = ((RectTransform)_balPage.transform).rect.height;
            _balWorld.anchoredPosition = new Vector2(0f, -Mathf.Clamp(StepY(step) - view * 0.44f, 0f, Mathf.Max(0f, _balTop - view)));
        }

        void PlaceBalloon(float step)
        {
            _balAt = step;
            float y = StepY(step), w = _canvasRt.rect.width;
            _balFill.sizeDelta = new Vector2(_balFill.sizeDelta.x, y - StepY(0f));
            _balFlow.sizeDelta = new Vector2(_balFlow.sizeDelta.x, y - StepY(0f));
            _balHere.anchoredPosition = _balLamp.anchoredPosition = new Vector2(BarX, y);
            _balLamp.gameObject.SetActive(_balMoving);

            // On the ground it stands on the launch pad; the first win lifts it off to its place by the tower.
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(step)), bob = Mathf.Sin(Time.unscaledTime * 1.7f);
            float fly = Mathf.Clamp(w - 240f, 740f, 800f);
            _balloon.anchoredPosition = new Vector2(Mathf.Lerp(w * 0.674f, fly, k), Mathf.Lerp(w * 0.376f, StepY(Mathf.Max(1f, step)) - 130f + bob * 9f, k));
            _balloon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.1f) * 1.6f * k);

            for (int i = 0; i < _balStops.Count; i++)
                if (!_balLit[i] && step >= BSBalloon.Stops[i] - 0.01f) StartCoroutine(LightStop(i, _balMoving));
                else if (_balLit[i] && step < BSBalloon.Stops[i] - 0.01f) { _balLit[i] = false; _balStops[i].sprite = Fest("balloon_stop_off"); }

            int n = Mathf.FloorToInt(step + 0.01f);
            if (n != _balTold)
            {
                _balTold = n;
                _balHereTxt.text = n.ToString();
                if (_balMoving) StartCoroutine(Jump(_balHere, 0.22f, 0.22f));
            }
            // Standing at a stop (or on the ground) its own badge tells the number.
            _balHere.gameObject.SetActive(_balMoving || (n > 0 && System.Array.IndexOf(BSBalloon.Stops, n) < 0));
        }

        IEnumerator Jump(RectTransform rt, float by, float seconds)
        {
            for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = 1f - Mathf.Pow(1f - t / seconds, 3f);
                rt.localScale = Vector3.one * (1f + by * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        /// A stop reached turns green; when the bar passes it now, with a jump, a ring and sparks.
        IEnumerator LightStop(int i, bool now)
        {
            _balLit[i] = true;
            _balStops[i].sprite = Fest("balloon_stop_on");
            if (!now) yield break;
            BSAudioManager.Instance?.PlayUi("unlock");
            StartCoroutine(Jump(_balStops[i].rectTransform, 0.4f, 0.42f));
            yield return Sparks(_balWorld, new Vector2(BarX, StepY(BSBalloon.Stops[i])), StopSize);
        }

        IEnumerator Sparks(Transform parent, Vector2 at, float size)
        {
            var root = new GameObject("Sparks", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            AtFoot(root.transform, at.x, at.y, 0f, 0f);
            var g = Group(root);
            g.blocksRaycasts = false;
            var glow = MakeArt(root.transform, "Glow", "Festival/balloon_glow", Color.white);
            Center(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 2.4f);
            var dots = new RectTransform[12];
            for (int j = 0; j < dots.Length; j++)
            {
                var dot = MakePanel(root.transform, "Dot", _circleSprite, j % 2 == 0 ? new Color(1f, 0.89f, 0.35f) : new Color(0.61f, 1f, 0.42f), false);
                Center(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (j % 3 == 0 ? 20f : 14f));
                dots[j] = dot.rectTransform;
            }
            for (float t = 0f; t < 0.62f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = 1f - Mathf.Pow(1f - t / 0.62f, 3f);
                for (int j = 0; j < dots.Length; j++)
                {
                    float a = j * Mathf.PI / 6f + 0.2f, r = size * (j % 2 == 0 ? 1.05f : 0.8f) * k;
                    dots[j].anchoredPosition = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 24f * k * k);
                }
                glow.rectTransform.localScale = Vector3.one * (0.6f + 0.6f * k);
                g.alpha = 1f - k * k;
                yield return null;
            }
            Destroy(root);
        }

        IEnumerator BalloonRun()
        {
            while (_balInfo.activeSelf) yield return null;
            yield return Fly();
            if (BSBalloon.Due >= 0) yield return new WaitForSecondsRealtime(0.45f);
            while (BSBalloon.Due >= 0) yield return OpenChest();
            _balRun = null;
        }

        /// From where the page last showed it to where it is now.
        IEnumerator Fly()
        {
            float from = BSBalloon.Shown, to = BSBalloon.Step;
            _balHold = Mathf.Abs(to - from) > 0.01f;
            yield return new WaitForSecondsRealtime(0.5f);
            if (Mathf.Abs(to - from) > 0.01f)
            {
                bool up = to > from;
                _balMoving = true;
                _balScroll.enabled = false;
                BSAudioManager.Instance?.PlayUi(up ? "whoosh" : "fail");
                float seconds = up ? Mathf.Clamp((to - from) * 0.95f, 1.1f, 4f) : Mathf.Clamp((from - to) * 0.35f, 1.2f, 2.4f);
                for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    float k = t / seconds;
                    k = 0.5f - 0.5f * Mathf.Cos(k * Mathf.PI);
                    _balAt = Mathf.Lerp(from, to, k);
                    LookAt(_balAt);
                    yield return null;
                }
                _balAt = to;
                PlaceBalloon(to);
                LookAt(to);
                yield return new WaitForSecondsRealtime(0.15f);
                _balMoving = false;
                _balScroll.enabled = true;
            }
            _balHold = false;
            BSBalloon.MarkShown();
            TellNext();
        }

        void TickBalloon()
        {
            if (_balPage == null) return;
            TickBadge();
            TickLantern();
            if (_balPage.activeSelf)
            {
                PlaceBalloon(_balAt);
                // The three days ended while its page is open.
                if (_balRun == null && BSBalloon.Fresh && !_balInfo.activeSelf) BeginBalloon();
                if (_balFilm != null && _balStill.enabled == _balFilm.Running) _balStill.enabled = !_balFilm.Running;
                float h = _balFlow.sizeDelta.y, run = Mathf.Min(h, 1500f), t = Time.unscaledTime / 2.6f % 1f / 0.6f;
                _balShine.gameObject.SetActive(t < 1f && h > 30f);
                _balShine.anchoredPosition = new Vector2(_balShine.anchoredPosition.x, h - run + Mathf.Lerp(-130f, run + 130f, t));
                // The line about the next chest comes and goes.
                float s = (Time.unscaledTime - _balNextFrom) % 9f;
                _balNext.alpha = _balMoving || _balOpen.activeSelf ? 0f : Mathf.Clamp01(Mathf.Min(s / 0.4f, (5.4f - s) / 0.4f));
            }
            else if (_balFilm != null && _balFilm.Player.isPlaying)
            {
                RestFilm(_balFilm);
                RestFilm(_chestFilm);
            }

            var left = BSBalloon.Left;
            if (left.Seconds == _balSecond) return;
            _balSecond = left.Seconds;
            _balTimer.text = _balBadgeTxt.text = left.Days > 0 ? $"{left.Days}d {left.Hours}h" : $"{left.Hours}h {left.Minutes}m";
        }

        // ------------------------------------------------------------------ A look into a chest

        void BuildPeek()
        {
            _balPeek = new GameObject("Peek", typeof(RectTransform)).GetComponent<RectTransform>();
            _balPeek.SetParent(_balWorld, false);
            Group(_balPeek.gameObject).blocksRaycasts = false;
            _balPeek.gameObject.SetActive(false);
        }

        void HidePeek()
        {
            if (_balPeek != null) _balPeek.gameObject.SetActive(false);
        }

        void Peek(int i)
        {
            if (_balMoving) return;
            BSAudioManager.Instance?.PlayUi("tap");
            if (i < BSBalloon.Opened) { ShowToast("You already took this prize!"); return; }
            bool same = _balPeek.gameObject.activeSelf && _balPeek.name == "Peek" + i;
            HidePeek();
            if (same) return;
            _balPeek.name = "Peek" + i;
            foreach (Transform c in _balPeek) Destroy(c.gameObject);
            int n = (BSBalloon.CoinsOf(i) > 0 ? 2 : 1) + BSBalloon.PowersOf(i).Count;
            float w = n * 140f + 50f;
            AtFoot(_balPeek, DeckX + DeckW * 0.53f, StepY(BSBalloon.Stops[i]) + 12f + ChestW * 0.95f + 14f, w, 196f);
            var tail = MakePanel(_balPeek, "Tail", null, new Color(1f, 0.76f, 0.10f), false);
            Center(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(40f, 40f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var rim = MakePanel(_balPeek, "Face", Fest("ui_reward_tile"), Color.white);
            rim.pixelsPerUnitMultiplier = 1.6f;
            Stretch(rim.rectTransform);
            AddPrizes(_balPeek, i, 140f, 96f, 40, false);
            _balPeek.SetAsLastSibling();
            _balPeek.gameObject.SetActive(true);
            StartCoroutine(Jump(_balPeek, 0.12f, 0.2f));
        }

        static string Plus(int n) => "+" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        void AddPrizes(Transform parent, int chest, float cell, float icon, int size, bool light)
        {
            var list = new List<(string art, int n)> { ("icon_coin", BSBalloon.CoinsOf(chest)), ("icon_heart", BSBalloon.LivesOf(chest)) };
            if (list[0].n <= 0) list.RemoveAt(0);   // a rocket's chest: no coins
            foreach (var (power, n) in BSBalloon.PowersOf(chest)) list.Add((BSPowers.Of(power).Icon, n));
            if (list.Count > 3) cell = Mathf.Min(cell, 226f);
            for (int j = 0; j < list.Count; j++)
            {
                var slot = new GameObject("Prize" + j, typeof(RectTransform)).GetComponent<RectTransform>();
                slot.SetParent(parent, false);
                Center(slot, new Vector2(0.5f, 0.5f), new Vector2((j - (list.Count - 1) / 2f) * cell, 0f), new Vector2(cell, icon * 1.6f));
                var pic = MakeArt(slot, "Icon", "Festival/" + list[j].art, Color.white);
                pic.raycastTarget = false;
                Center(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, icon * 0.22f), new Vector2(icon, icon));
                var t = MakeTxt(slot, "N", Plus(list[j].n), size, light ? Color.white : Navy, TextAnchor.MiddleCenter, light);
                Center(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -icon * 0.55f), new Vector2(cell, size * 1.4f));
            }
        }

        // ------------------------------------------------------------------ A chest reached opens

        const float ChestCardW = 980f;
        static readonly Vector2 ChestMouth = new Vector2(0f, -70f), PrizesAt = new Vector2(0f, 560f);

        void BuildChestOpening()
        {
            var dim = MakePanel(_balPage.transform, "Opening", null, new Color(0f, 0.03f, 0.16f, 0.78f), false);
            Stretch(dim.rectTransform, -4f, -4f, -4f, -4f);
            _balOpen = dim.gameObject;
            _chestCard = new GameObject("Chest", typeof(RectTransform)).GetComponent<RectTransform>();
            _chestCard.SetParent(dim.transform, false);
            Center(_chestCard, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ChestCardW, ChestCardW * 720f / 880f));
            // The film's closed chest is 569 of its 880 wide, its foot 657 of 720 down; the still stands exactly there.
            _chestStill = MakeArt(_chestCard, "Still", "Festival/balloon_chest", Color.white);
            _chestStill.raycastTarget = false;
            var s = _chestStill.rectTransform;
            s.anchorMin = new Vector2(154f / 880f, 1f - 657f / 720f);
            s.anchorMax = new Vector2(723f / 880f, 1f - 154f / 720f);
            s.offsetMin = s.offsetMax = Vector2.zero;
            _chestFilm = MakeFilm(_chestCard, "balloon_chest_open", false);
            if (_chestFilm != null) Stretch(_chestFilm.Screen.rectTransform);
            _chestPrizes = new GameObject("Prizes", typeof(RectTransform)).GetComponent<RectTransform>();
            _chestPrizes.SetParent(dim.transform, false);
            Center(_chestPrizes, new Vector2(0.5f, 0.5f), PrizesAt, new Vector2(900f, 320f));
            var claim = MakeBarBtn(dim.transform, "Claim", "btn_green_large", "Claim", 62, () => _chestTaken = true);
            Center(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -560f), new Vector2(500f, 156f));
            _chestClaim = Group(claim.gameObject);
            _balOpen.SetActive(false);
        }

        IEnumerator OpenChest()
        {
            int i = BSBalloon.Due;
            HidePeek();
            LookAt(BSBalloon.Stops[i]);
            _balScroll.velocity = Vector2.zero;
            // Given now, so a page closed or an app left in the middle loses nothing.
            BSBalloon.Open();
            BSGameManager.Instance.ClaimChest(BSBalloon.CoinsOf(i), BSBalloon.LivesOf(i), 0, "balloon");
            foreach (var (power, n) in BSBalloon.PowersOf(i)) BSPowers.Add(power, n);

            for (int c = _chestPrizes.childCount - 1; c >= 0; c--) DestroyImmediate(_chestPrizes.GetChild(c).gameObject);
            _chestClaim.alpha = 0f;
            _chestClaim.blocksRaycasts = false;
            _chestTaken = false;
            _chestStill.enabled = true;
            _chestStill.sprite = Fest("balloon_chest");
            var g = Group(_balOpen);
            g.alpha = 0f;
            _balOpen.SetActive(true);
            _balOpen.transform.SetAsLastSibling();

            // It comes from its deck to the middle of the screen.
            var deck = _balChests[i].rectTransform;
            Vector2 a = _balOpen.transform.InverseTransformPoint(deck.TransformPoint(deck.rect.center));
            float small = ChestW / (ChestCardW * 569f / 880f);
            _balChests[i].enabled = false;
            for (float t = 0f; t < 0.45f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = 1f - Mathf.Pow(1f - t / 0.45f, 3f);
                g.alpha = Mathf.Min(1f, k * 1.4f);
                _chestCard.anchoredPosition = Vector2.Lerp(a, Vector2.zero, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 70f);
                _chestCard.localScale = Vector3.one * Mathf.Lerp(small, 1f, k);
                yield return null;
            }
            g.alpha = 1f;
            _chestCard.anchoredPosition = Vector2.zero;
            _chestCard.localScale = Vector3.one;
            AddPrizes(_chestPrizes, i, 270f, 190f, 72, true);
            int prizes = _chestPrizes.childCount;
            var rest = new Vector2[prizes];
            for (int j = 0; j < prizes; j++)
            {
                var slot = (RectTransform)_chestPrizes.GetChild(j);
                rest[j] = slot.anchoredPosition;
                slot.localScale = Vector3.zero;
            }

            RunFilm(_chestFilm);
            float started = Time.realtimeSinceStartup, popped = 0f;
            bool rang = false;
            int shown = 0;
            while (!_chestTaken)
            {
                float now = Time.realtimeSinceStartup - started;
                bool running = _chestFilm != null && _chestFilm.Running;
                if (running && _chestStill.enabled) _chestStill.enabled = false;
                // No film on this device: the chest still shakes and opens.
                if (!running) _chestCard.localRotation = Quaternion.Euler(0f, 0f, now < 0.6f ? Mathf.Sin(now * 46f) * 3f : 0f);
                if (now > 0.6f && !rang)
                {
                    rang = true;
                    BSAudioManager.Instance?.PlayUi("unlock");
                    if (!running) _chestStill.sprite = Fest("balloon_chest_opened");
                }
                // Out of the light, at its brightest, the prizes rise one after another to their places, and hover there.
                if (now > 1.15f) popped += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                for (int j = 0; j < prizes; j++)
                {
                    float p = popped - j * 0.2f;
                    if (p <= 0f) continue;
                    if (j == shown) { shown++; BSAudioManager.Instance?.PlayUi(j == 0 && BSBalloon.CoinsOf(BSBalloon.Opened - 1) > 0 ? "coins" : "popupOpen"); }
                    var slot = (RectTransform)_chestPrizes.GetChild(j);
                    float k = Mathf.Clamp01(p / 0.6f), up = 1f - Mathf.Pow(1f - k, 3f), side = k * k * (3f - 2f * k);
                    Vector2 from = ChestMouth - PrizesAt;
                    float hover = Mathf.Clamp01((p - 0.6f) / 0.5f) * Mathf.Sin((p - 0.6f) * 2.4f) * 9f;
                    slot.anchoredPosition = new Vector2(Mathf.Lerp(from.x, rest[j].x, side), Mathf.Lerp(from.y, rest[j].y, up) + hover);
                    slot.localScale = Vector3.one * (Mathf.Lerp(0.15f, 1f, up) * (1f + 0.16f * Mathf.Sin(k * Mathf.PI)));
                }
                float ready = popped - (prizes - 1) * 0.2f - 0.7f;
                _chestClaim.alpha = Mathf.Clamp01(ready / 0.3f);
                _chestClaim.blocksRaycasts = ready > 0.1f;
                yield return null;
            }

            _balChests[i].enabled = true;
            DressChest(i);
            for (float t = 0f; t < 0.28f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                g.alpha = 1f - t / 0.28f;
                yield return null;
            }
            _balOpen.SetActive(false);
            g.alpha = 1f;
            RestFilm(_chestFilm);
            if (_chestFilm != null) _chestFilm.Player.Prepare();
            StartCoroutine(Jump((RectTransform)_balTicks[i].transform, 0.35f, 0.35f));
            TellNext();
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // ------------------------------------------------------------------ The home page's badge

        // The ring's measures on the badge: its middle and size, and how far round from its foot the label hides it.
        const float RingSize = 184f, RingHidden = 53f / 360f;
        static readonly Vector2 RingAt = new Vector2(0f, -84.5f);
        RectTransform _balBadgePill;
        Image _balBadgeRing, _balBadgeGreen;
        Text _balBadgeClaim;
        float _balBadgeAt = -1f; // how full the ring is drawn; -1: not drawn yet
        bool _balBadgeWaits;     // a level was won and its star is still on its way

        /// Round the balloon's badge a ring fills with green, level by level, up to the next chest; full, the label
        /// under it says Claim.
        void BuildBalloonBadge()
        {
            _balBadgeTxt = _menuRoot.transform.Find("EventBalloon/Pill/Txt").GetComponent<Text>();
            _balBadgePill = (RectTransform)_balBadgeTxt.transform.parent;
            var badge = _balBadgePill.parent;
            _balBadgeRing = BadgeRing(badge, "balloon_ring_fill");
            BadgeRing(badge, "balloon_ring_track"); // behind it, as each goes to the back
            _balBadgeRing.type = Image.Type.Filled;
            _balBadgeRing.fillMethod = Image.FillMethod.Radial360;
            _balBadgeRing.fillOrigin = (int)Image.Origin360.Bottom;
            _balBadgeRing.fillClockwise = true;
            _balBadgeGreen = MakeBar(_balBadgePill, "Green", "ui_badge_label_green");
            _balBadgeGreen.raycastTarget = false;
            Stretch(_balBadgeGreen.rectTransform);
            // Drawn at twice its size and shown at half: the label pulses up to 1.1, and stays sharp doing it.
            _balBadgeClaim = MakeTxt(_balBadgePill, "Claim", "Claim", 66, Color.white);
            var claimRt = _balBadgeClaim.rectTransform;
            claimRt.anchorMin = claimRt.anchorMax = new Vector2(0.5f, 0.5f);
            claimRt.sizeDelta = new Vector2(_balBadgePill.rect.width > 1f ? _balBadgePill.rect.width * 2f : 336f, 100f);
            claimRt.anchoredPosition = new Vector2(0f, 2f);
            claimRt.localScale = Vector3.one * 0.5f;
            var edge = _balBadgeClaim.GetComponent<Outline>();
            if (edge != null)
            {
                edge.effectColor = new Color(0.05f, 0.33f, 0.08f, 1f);
                edge.effectDistance = new Vector2(3f, -3f);
            }
            var shade = _balBadgeClaim.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(0.03f, 0.2f, 0.05f, 0.8f);
            shade.effectDistance = new Vector2(0f, -4f);
        }

        Image BadgeRing(Transform badge, string art)
        {
            var img = MakeArt(badge, art, "Festival/" + art, Color.white);
            img.raycastTarget = false;
            Center(img.rectTransform, new Vector2(0.5f, 1f), RingAt, Vector2.one * RingSize);
            img.transform.SetAsFirstSibling();
            return img;
        }

        void TickBadge()
        {
            if (!_menuRoot.activeInHierarchy) { _balBadgeAt = -1f; return; }
            int step = BSBalloon.Step, from = BSBalloon.Opened > 0 ? BSBalloon.Stops[BSBalloon.Opened - 1] : 0;
            bool top = BSBalloon.Opened >= BSBalloon.Stops.Length;
            int need = top ? 1 : BSBalloon.Stops[BSBalloon.Opened] - from;
            // Until the star of the level just won lands in the badge, the ring stays as it was.
            int have = top ? 1 : Mathf.Clamp((_balBadgeWaits ? Mathf.Min(step, BSBalloon.Shown) : step) - from, 0, need);
            float to = (float)have / need;
            _balBadgeAt = _balBadgeAt < 0f || to < _balBadgeAt ? to : Mathf.MoveTowards(_balBadgeAt, to, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 0.8f);
            bool claim = !top && have == need && _balBadgeAt >= 0.999f;
            _balBadgeRing.fillAmount = _balBadgeAt <= 0f ? 0f : _balBadgeAt >= 0.999f ? 1f : RingHidden + _balBadgeAt * (1f - 2f * RingHidden);
            _balBadgeTxt.gameObject.SetActive(!claim);
            _balBadgeGreen.gameObject.SetActive(claim);
            _balBadgeClaim.gameObject.SetActive(claim);
            StartByItself(claim || BSBalloon.Over || BSBalloon.Fresh);
            bool wall = claim && HomeIsFree() && !_balPage.activeSelf;
            if (_claimWall.activeSelf != wall)
            {
                _claimWall.SetActive(wall);
                if (wall) _claimWall.transform.SetAsLastSibling();
            }
            _balBadgePill.localScale = Vector3.one * (claim ? 1.05f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f) : 1f);
        }

        float _claimFor;
        GameObject _claimWall;

        /// The label says Claim, or a new balloon begins, and nothing else is going on: the balloon's page opens by itself. Also
        /// when the app was closed, or the page left, before the chest was given.
        void StartByItself(bool wants)
        {
            bool now = wants && !_balPrizing && !_raceNext && BSBackend.RaceEnded == null && !_cupRising && !_balComing && !_balBadgeWaits && _balRun == null && !_balPage.activeSelf && HomeIsFree();
            _claimFor = now ? _claimFor + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
            if (_claimFor < 0.7f) return;
            _claimWall.SetActive(false);
            _claimFor = 0f;
            BSAudioManager.Instance?.PlayUi("unlock");
            OpenBalloon();
        }

        // ------------------------------------------------------------------ After a win

        public void ShowBalloonWon()
        {
            _balBadgeWaits = true;
            _balComing = true;
            StartCoroutine(BalloonWon());
        }

        /// Once the coins are in and the Duck Race has shown its climb, the balloon's flame goes into its badge and its ring fills. Now and
        /// then (DucksThenRise) its page opens to show the climb; a full ring opens it every time.
        IEnumerator BalloonWon()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            while (_cupRising) yield return null;
            if (!HomeIsFree()) { _balBadgeWaits = _balComing = false; yield break; }
            var badge = (RectTransform)_menuRoot.transform.Find("EventBalloon");
            // As the Duck Race's ducks: the balloon's flame pops out with "+1", goes into the badge, the badge punches in hard.
            yield return BadgeWon(badge, "balloon_icon_flame", "icon_score_star", "+1");
            _balBadgeWaits = false;
            bool full = BSBalloon.Due >= 0;
            if (_balShows && !full) yield return new WaitForSecondsRealtime(0.9f);
            _balComing = false;
            if (!full && _balShows && HomeIsFree()) OpenBalloon(); // a full ring: StartByItself
        }

        /// The balloon is showing itself: the star dropping into its badge, the page opening by itself, the climb and a chest
        /// opening, up to its Claim (the How to Play card on top of the page keeps its taps).
        bool BalloonShowing()
        {
            if (_balPage == null) return false;
            if (_claimFor > 0.05f) return true;
            return _balRun != null && _balPage.activeSelf && !_balInfo.activeSelf && (_chestClaim == null || !_chestClaim.blocksRaycasts);
        }

        /// Nothing else was opened on the home page meanwhile.
        bool HomeIsFree()
        {
            if (_splash != null || _giftLayer.activeSelf || _consent.activeSelf || _notice.activeSelf || !_menuRoot.activeInHierarchy || !_nav.blocksRaycasts || _tab != 1 || _loadingScreen.activeSelf) return false;
            foreach (var p in Overlays) if (p != null && p.activeSelf) return false;
            return true;
        }
    }
}
