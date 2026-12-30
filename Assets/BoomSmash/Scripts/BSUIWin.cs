using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BoomSmash
{
    /// End of a won level, as Royal Smash does it: the logo film over the darkened table with confetti,
    /// then the coins bursting out on the home page and flying up into the counter.
    public partial class BSUIController
    {
        RectTransform _canvasRt;
        CanvasGroup _winFilm;
        RawImage _filmImg;
        RenderTexture _filmTex;
        VideoPlayer _filmPlayer;
        Coroutine _winAnim;

        void BuildWinFilm(Transform root)
        {
            _canvasRt = (RectTransform)root;
            var dim = MakePanel(root, "WinFilm", null, new Color(0.024f, 0.016f, 0.055f, 0.86f), false);
            Stretch(dim.rectTransform, -4f, -4f, -4f, -4f);
            _winFilm = dim.gameObject.AddComponent<CanvasGroup>();

            var film = new GameObject("Film", typeof(RectTransform), typeof(RawImage));
            film.transform.SetParent(dim.transform, false);
            _filmImg = film.GetComponent<RawImage>();
            _filmImg.raycastTarget = false;
            _filmImg.enabled = false;
            dim.gameObject.SetActive(false);

            var clip = Resources.Load<VideoClip>("Video/win_film");
            var shader = Resources.Load<Shader>("Shaders/PackedAlphaFilm");
            if (clip == null || shader == null) return;
            _filmTex = new RenderTexture((int)clip.width, (int)clip.height, 0);
            _filmImg.texture = _filmTex;
            _filmImg.material = new Material(shader);

            // Kept on an object that is always active, so it can be made ready while the level is played.
            _filmPlayer = gameObject.AddComponent<VideoPlayer>();
            _filmPlayer.playOnAwake = false;
            _filmPlayer.clip = clip;
            _filmPlayer.isLooping = false; // holds its last frame
            _filmPlayer.renderMode = VideoRenderMode.RenderTexture;
            _filmPlayer.targetTexture = _filmTex;
            _filmPlayer.audioOutputMode = VideoAudioOutputMode.None;
            _filmPlayer.skipOnDrop = true;
            _filmPlayer.frameReady += (_, _) =>
            {
                _filmPlayer.sendFrameReadyEvents = false;
                _filmImg.enabled = true;
            };
        }

        void PrepareWinFilm()
        {
            if (_filmPlayer == null) return;
            _filmPlayer.Stop();
            _filmPlayer.Prepare();
        }

        public void PlayWinFilm()
        {
            HideGameMenu();
            // The picture is 16:9; its finished logo is 59% of its width, in the middle.
            float w = _canvasRt.rect.width, h = _canvasRt.rect.height;
            float fw = Mathf.Min(w * 0.78f, h * 0.45f) / 0.591f, fh = fw * 9f / 16f;
            var rt = _filmImg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.58f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(fw, fh);

            _filmImg.enabled = false;
            _winFilm.alpha = 0f;
            _winFilm.gameObject.SetActive(true);
            _winFilm.transform.SetAsLastSibling();
            if (_filmPlayer != null)
            {
                _filmPlayer.sendFrameReadyEvents = true;
                _filmPlayer.Play();
            }
            if (_winAnim != null) StopCoroutine(_winAnim);
            _winAnim = StartCoroutine(FadeFilm(1f, 0.09f));
            BSConfettiRain.Make(_canvasRt); // on over the home page until it has all fallen
            StartCoroutine(FilmBlows(rt));
        }

        // When the ball bursts, "Festival" slams down and the tent drops on its place, in the film's seconds; and how hard.
        static readonly (float at, float force, string sound)[] Blows = { (0.35f, 0.05f, "smash"), (1.56f, 0.13f, "hammerHit"), (2.27f, 0.15f, "hammerHit") };

        /// The film itself comes slowly enough to be seen; its landings are felt: the picture jumps and shakes, with a knock.
        IEnumerator FilmBlows(RectTransform film)
        {
            int next = 0;
            float since = 9f, force = 0f, clock = 0f;
            while (_winFilm.gameObject.activeSelf && (next < Blows.Length || since < 0.5f))
            {
                clock += Time.unscaledDeltaTime;
                float at = _filmPlayer != null && _filmPlayer.isPlaying ? (float)_filmPlayer.time : clock;
                since += Time.unscaledDeltaTime;
                if (next < Blows.Length && at >= Blows[next].at)
                {
                    force = Blows[next].force;
                    since = 0f;
                    BSAudioManager.Instance?.Play(Blows[next].sound, 1f);
                    next++;
                }
                float left = Mathf.Exp(-9f * since);
                film.localScale = Vector3.one * (1f + force * left * Mathf.Cos(since * 22f));
                film.anchoredPosition = Random.insideUnitCircle * (force * 170f * left);
                yield return null;
            }
            film.localScale = Vector3.one;
            film.anchoredPosition = Vector2.zero;
        }

        public void HideWinFilm()
        {
            if (_winAnim != null) StopCoroutine(_winAnim);
            _winAnim = StartCoroutine(FadeFilm(0f, 0.25f));
        }

        IEnumerator FadeFilm(float to, float seconds)
        {
            float from = _winFilm.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _winFilm.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            _winFilm.alpha = to;
            if (to <= 0f)
            {
                _winFilm.gameObject.SetActive(false);
                if (_filmPlayer != null) _filmPlayer.Stop();
            }
        }

        // ------------------------------------------------------------------ coins on the home page

        /// `amount` coins (already added) burst out of the middle of the page under a "+N" and fly into the counter.
        public void FlyCoins(int amount, int total)
        {
            if (amount > 0) StartCoroutine(FlyCoinsRoutine(amount, total, _menuCoinsTxt, _menuRoot.transform, null));
        }

        static Sprite _coinSpark;

        /// A small four-pointed white sparkle with a soft round heart, drawn once (no picture needed): the sparkles off the
        /// counter's coin and, stretched, the streak behind a flying coin.
        static Sprite CoinSpark
        {
            get
            {
                if (_coinSpark != null) return _coinSpark;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float au = Mathf.Abs(u), av = Mathf.Abs(v);
                    float a = Mathf.Exp(-au * 16f) * Mathf.Exp(-av * 2.6f) + Mathf.Exp(-av * 16f) * Mathf.Exp(-au * 2.6f) + Mathf.Exp(-(u * u + v * v) * 9f) * 0.8f;
                    a *= Mathf.Clamp01((1f - Mathf.Max(au, av)) * 6f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _coinSpark = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return _coinSpark;
            }
        }

        int _coinsFlying;   // coins still on their way into a counter
        float _coinsSince;

        /// `out_`: where they come out of, in the world; without it they come out of the middle of the page, under a "+N".
        IEnumerator FlyCoinsRoutine(int amount, int total, Text counter, Transform over, Vector3? out_, System.Action done = null)
        {
            _coinsFlying++;
            _coinsSince = Time.unscaledTime;
            const float burst = 0.30f, hang = 0.25f, fly = 0.55f, step = 0.06f;
            int start = total - amount;
            counter.text = start.ToString();

            // Covers the page: no tap lands until the coins are in.
            var cover = MakePanel(over, "CoinFlight", null, Color.clear, false);
            var root = cover.rectTransform;
            Stretch(root);
            _nav.blocksRaycasts = false;
            if (out_ == null) yield return new WaitForSecondsRealtime(0.30f);

            var pill = (RectTransform)counter.transform.parent;
            var counterCoin = (RectTransform)(pill.Find("CoinIc") ?? pill.Find("Coin"));
            Vector2 to = root.InverseTransformPoint(counterCoin.TransformPoint(counterCoin.rect.center));
            var from = out_ == null ? new Vector2(0f, -40f) : (Vector2)root.InverseTransformPoint(out_.Value);

            // Fly-to-HUD coin collect (the owner's spec, Dec 26 2026), about 1.6 s in all:
            //  1. "+N" in white with a yellow-orange outline pops in (0 -> 1.15 -> 1) over the level button, and fades out
            //     where it is (rising a little) over about 1.3 s once the coins start to fly.
            //  2. 8-10 bright coins burst out round it and a little below, for 0.25 s (ease-out), turning a little, each with
            //     a soft gold glow behind it.
            //  3. One after another, 0.07 s apart, they fly to the counter's coin on a quadratic Bezier arc, faster and faster
            //     (ease-in), growing smaller as they are taken in.
            //  4. At each one: a yellow-white starburst with sparkles on the counter's coin, a punch of its size (1 -> 1.25 ->
            //     1), its share added to the counter at once, and a light tick of the phone. The glow dies 0.2 s after the last.
            int count = Mathf.Clamp(amount / 5, 8, 10);
            const float pop = 0.25f, wait = 0.05f, gap = 0.07f, flight = 0.5f, tail = 0.2f;
            float size = Mathf.Clamp(counterCoin.rect.height * 1.05f, 70f, 120f);
            var coins = new RectTransform[count];
            var trails = new Image[count];
            var heap = new Vector2[count];
            var bend = new Vector2[count];
            var turn = new float[count];
            var last = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var img = MakeArt(root, "Coin", "Festival/icon_coin", Color.white);
                img.raycastTarget = false;
                coins[i] = img.rectTransform;
                coins[i].sizeDelta = new Vector2(size, size);
                coins[i].localScale = Vector3.zero;
                // Round the "+N" and a little below it: sideways and downwards.
                float a = Mathf.Lerp(-Mathf.PI * 0.95f, -Mathf.PI * 0.05f, (i + Random.Range(0.1f, 0.9f)) / count);
                heap[i] = from + new Vector2(Mathf.Cos(a) * Random.Range(120f, 230f), Mathf.Sin(a) * Random.Range(40f, 120f) - 20f);
                // The arc's pull: off to one side of the straight way, so no two take the same line.
                var mid = Vector2.Lerp(heap[i], to, 0.5f);
                var across = new Vector2(-(to - heap[i]).y, (to - heap[i]).x).normalized;
                bend[i] = mid + across * Random.Range(-260f, 260f) + new Vector2(0f, 60f);
                turn[i] = Random.Range(-40f, 40f);
                last[i] = heap[i];
                // The glow behind it: soft gold, stretched along its way.
                var tr = MakeArt(root, "Trail", "Festival/fx_coin_glow", new Color(1f, 0.82f, 0.25f, 0f), false);
                tr.raycastTarget = false;
                tr.rectTransform.pivot = new Vector2(0.5f, 0.85f);
                tr.transform.SetSiblingIndex(img.transform.GetSiblingIndex());
                trails[i] = tr;
            }
            var plus = MakeTxt(root, "Plus", $"+{amount}", 150, Color.white);
            plus.enabled = out_ == null;
            plus.rectTransform.sizeDelta = new Vector2(900f, 220f);
            var outline = plus.GetComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.55f, 0.08f);
            outline.effectDistance = new Vector2(7f, -7f);
            plus.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.78f, 0.12f); // a second, brighter ring inside
            plus.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -10f);
            var plusAt = from + new Vector2(0f, 40f);

            // The counter's coin: a starburst flash and sparkles at each landing.
            var flash = MakeArt(root, "CoinFlash", "Festival/fx_coin_glow", new Color(1f, 0.95f, 0.6f, 0f), false);
            flash.raycastTarget = false;
            flash.rectTransform.anchoredPosition = to;
            flash.rectTransform.sizeDelta = Vector2.one * size * 1.7f;
            var star = MakeArt(root, "CoinStar", null, new Color(1f, 1f, 0.9f, 0f), false);
            star.sprite = CoinSpark;
            star.raycastTarget = false;
            star.rectTransform.anchoredPosition = to;
            star.rectTransform.sizeDelta = Vector2.one * size * 2.2f;
            var sparks = new System.Collections.Generic.List<(RectTransform r, Image img, Vector2 v, float born, float spin)>();
            float flashAt = -9f, punchAt = -9f;
            Vector3 coinScale = counterCoin.localScale;

            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            int landed = 0;
            float firstOff = pop + wait, lastIn = firstOff + gap * (count - 1) + flight;
            for (float t = 0f; landed < count || t < lastIn + tail; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < count; i++)
                {
                    if (coins[i] == null) continue;
                    float launch = firstOff + i * gap;
                    if (t < launch)
                    {
                        // The burst: out to its place in a quarter of a second, easing out, turning a little.
                        float k = Mathf.Clamp01(t / pop), e = 1f - (1f - k) * (1f - k) * (1f - k);
                        coins[i].anchoredPosition = Vector2.LerpUnclamped(from, heap[i], e);
                        coins[i].localScale = Vector3.one * Mathf.Min(1f, e * 1.25f);
                        coins[i].localRotation = Quaternion.Euler(0f, 0f, turn[i] * e);
                        continue;
                    }
                    // The flight: a quadratic Bezier, easing in to hit the counter's coin.
                    float f = Mathf.Clamp01((t - launch) / flight);
                    float g = f * f;
                    var at = Vector2.Lerp(Vector2.Lerp(heap[i], bend[i], g), Vector2.Lerp(bend[i], to, g), g);
                    coins[i].anchoredPosition = at;
                    coins[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, g * g);
                    coins[i].localRotation = Quaternion.Euler(0f, 0f, turn[i] * (1f - g) + 180f * g);
                    var way = at - last[i];
                    last[i] = at;
                    var tr = trails[i].rectTransform;
                    tr.anchoredPosition = at;
                    float speed = way.magnitude / Mathf.Max(0.001f, Time.unscaledDeltaTime);
                    tr.sizeDelta = new Vector2(size * 1.1f, size * 1.1f + Mathf.Clamp(speed * 0.05f, 0f, size * 2.4f));
                    if (way.sqrMagnitude > 0.01f) tr.localRotation = Quaternion.FromToRotation(Vector3.down, -(Vector3)way.normalized);
                    trails[i].color = new Color(1f, 0.82f, 0.25f, 0.65f * Mathf.Clamp01(f * 5f) * coins[i].localScale.x);
                    if (f < 1f) continue;
                    Destroy(coins[i].gameObject);
                    Destroy(trails[i].gameObject);
                    coins[i] = null;
                    landed++;
                    counter.text = (start + amount * landed / count).ToString();
                    pill.localScale = Vector3.one * 1.08f;
                    flashAt = punchAt = t;
                    for (int s2 = 0; s2 < 6; s2++)
                    {
                        var sp = MakeArt(root, "Spark", null, Color.white, false);
                        sp.sprite = CoinSpark;
                        sp.raycastTarget = false;
                        sp.rectTransform.anchoredPosition = to;
                        sp.rectTransform.sizeDelta = Vector2.one * Random.Range(22f, 42f);
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        sparks.Add((sp.rectTransform, sp, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(170f, 330f), t, Random.Range(-360f, 360f)));
                    }
                    BSAudioManager.Instance?.Tick();
                    if (landed % 2 == 1 || landed == count) BSAudioManager.Instance?.Play("coins", 0.45f);
                }
                pill.localScale = Vector3.MoveTowards(pill.localScale, Vector3.one, Time.unscaledDeltaTime * 1.2f);

                // The counter's coin: 1 -> 1.25 -> 1 in 0.16 s at each landing.
                float pu = Mathf.Clamp01((t - punchAt) / 0.16f);
                counterCoin.localScale = coinScale * (1f + 0.25f * Mathf.Sin(pu * Mathf.PI));
                // The starburst: bright at the landing, gone in 0.2 s (so 0.2 s after the last coin all is quiet).
                float fl = Mathf.Clamp01((t - flashAt) / 0.2f);
                flash.color = new Color(1f, 0.95f, 0.6f, (1f - fl) * 0.95f);
                flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.45f, fl);
                star.color = new Color(1f, 1f, 0.9f, (1f - fl) * (1f - fl));
                star.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.2f, fl);
                star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f * fl);
                flash.transform.SetAsLastSibling();
                star.transform.SetAsLastSibling();
                for (int s2 = sparks.Count - 1; s2 >= 0; s2--)
                {
                    var (r, img, v, born, spin) = sparks[s2];
                    float age = (t - born) / 0.32f;
                    if (age >= 1f) { Destroy(r.gameObject); sparks.RemoveAt(s2); continue; }
                    r.anchoredPosition = to + v * (age * (1f - 0.45f * age)) * 0.36f;
                    r.localRotation = Quaternion.Euler(0f, 0f, spin * age);
                    r.localScale = Vector3.one * (1f - age * 0.6f);
                    img.color = new Color(1f, 1f, 0.85f, 1f - age * age);
                    r.SetAsLastSibling();
                }

                // "+N": pops 0 -> 1.15 -> 1 in a quarter of a second; once the coins leave, fades out where it is over 1.3 s.
                float pk = Mathf.Clamp01(t / 0.25f);
                float popScale = pk < 0.6f ? Mathf.Lerp(0f, 1.15f, pk / 0.6f) : Mathf.Lerp(1.15f, 1f, (pk - 0.6f) / 0.4f);
                float fade = Mathf.Clamp01((t - firstOff) / 1.3f);
                plus.transform.SetAsLastSibling();
                plus.rectTransform.anchoredPosition = plusAt + new Vector2(0f, 24f * fade);
                plus.rectTransform.localScale = Vector3.one * popScale;
                float alpha = 1f - fade * fade;
                plus.color = new Color(1f, 1f, 1f, alpha);
                foreach (var o in plus.GetComponents<Shadow>()) { var c = o.effectColor; c.a = alpha; o.effectColor = c; }
                yield return null;
            }
            foreach (var sp in sparks) if (sp.r != null) Destroy(sp.r.gameObject);
            counterCoin.localScale = coinScale;
            pill.localScale = Vector3.one;
            counter.text = total.ToString();
            Destroy(root.gameObject);
            _nav.blocksRaycasts = true;
            _coinsFlying = Mathf.Max(0, _coinsFlying - 1);
            done?.Invoke();
        }
    }
}
