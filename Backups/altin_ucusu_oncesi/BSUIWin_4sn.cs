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

            // As in the reference (Dec 26 2026): a little heap of coins pops up round the "+N", then they fly up one after
            // another, spinning, each with a white streak behind it; every coin that lands adds its share to the counter at
            // once, the counter's coin flashes white with a few sparkles, and the phone gives a light tick.
            // The counter goes on climbing for about Climb seconds from the first coin out to the last one in (owner's
            // word, Dec 26 2026: four seconds, each coin quick on its way, one right after another).
            int count = Mathf.Clamp(amount, 16, 40);
            const float pop = 0.26f, wait = 0.1f, flight = 0.17f, Climb = 4f;
            float gap = Mathf.Clamp((Climb - pop - wait - flight) / Mathf.Max(1, count - 1), 0.05f, 0.25f);
            float size = Mathf.Clamp(counterCoin.rect.height * 1.05f, 70f, 120f);
            var coins = new RectTransform[count];
            var trails = new Image[count];
            var heap = new Vector2[count];
            var bend = new Vector2[count];
            var spin = new float[count];
            var last = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var img = MakeArt(root, "Coin", "Festival/icon_coin", Color.white);
                img.raycastTarget = false;
                coins[i] = img.rectTransform;
                coins[i].sizeDelta = new Vector2(size, size);
                coins[i].localScale = Vector3.zero;
                float a = Random.Range(0f, Mathf.PI * 2f);
                heap[i] = from + new Vector2(Mathf.Cos(a) * Random.Range(40f, 170f), Mathf.Sin(a) * Random.Range(30f, 110f));
                bend[i] = Vector2.Lerp(heap[i], to, 0.45f) + new Vector2(Random.Range(-120f, 120f), Random.Range(0f, 120f));
                spin[i] = Random.Range(0f, Mathf.PI);
                last[i] = heap[i];
                // The streak: a soft white light stretched behind the coin along its way.
                var tr = MakeArt(root, "Trail", null, new Color(1f, 1f, 1f, 0f), false);
                tr.sprite = CoinSpark;
                tr.raycastTarget = false;
                tr.rectTransform.pivot = new Vector2(0.5f, 1f);
                tr.transform.SetSiblingIndex(img.transform.GetSiblingIndex());
                trails[i] = tr;
            }
            var plus = MakeTxt(root, "Plus", $"+{amount}", 150, new Color(1f, 0.86f, 0.20f));
            plus.enabled = out_ == null;
            plus.rectTransform.sizeDelta = new Vector2(900f, 220f);
            plus.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
            plus.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -10f);
            var plusAt = from + new Vector2(0f, 40f);

            // The counter's coin: a white flash behind it and sparkles off it at each landing.
            var flash = MakeArt(root, "CoinFlash", "Festival/fx_coin_glow", new Color(1f, 1f, 0.85f, 0f), false);
            flash.raycastTarget = false;
            flash.rectTransform.anchoredPosition = to;
            flash.rectTransform.sizeDelta = Vector2.one * size * 1.6f;
            var sparks = new System.Collections.Generic.List<(RectTransform r, Image img, Vector2 v, float born, float turn)>();
            float flashAt = -9f;
            Vector3 coinScale = counterCoin.localScale;

            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            int landed = 0;
            float end = pop + wait + gap * (count - 1) + flight + 0.45f;
            for (float t = 0f; landed < count || t < end; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < count; i++)
                {
                    if (coins[i] == null) continue;
                    // The heap: each coin pops out with a little overshoot, one just after another.
                    float k = Mathf.Clamp01((t - i * 0.015f) / pop);
                    float launch = pop + wait + i * gap;
                    if (t < launch)
                    {
                        float e = 1f - (1f - k) * (1f - k);
                        coins[i].anchoredPosition = Vector2.Lerp(from, heap[i], e);
                        coins[i].localScale = new Vector3(Mathf.Max(0.25f, Mathf.Abs(Mathf.Cos(spin[i] + t * 9f))), 1f, 1f) * (k < 1f ? e * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)) : 1f);
                        continue;
                    }
                    // The flight: slow at first, then faster and faster into the counter, spinning all the way.
                    float f = Mathf.Clamp01((t - launch) / flight);
                    float g = f * f * (1.6f - 0.6f * f);
                    var at = Vector2.Lerp(Vector2.Lerp(heap[i], bend[i], g), Vector2.Lerp(bend[i], to, g), g);
                    coins[i].anchoredPosition = at;
                    float shrink = Mathf.Lerp(1f, 0.78f, g);
                    coins[i].localScale = new Vector3(Mathf.Max(0.18f, Mathf.Abs(Mathf.Cos(spin[i] + t * 16f))), 1f, 1f) * shrink;
                    var way = at - last[i];
                    last[i] = at;
                    var tr = trails[i].rectTransform;
                    tr.anchoredPosition = at;
                    float speed = way.magnitude / Mathf.Max(0.001f, Time.unscaledDeltaTime);
                    tr.sizeDelta = new Vector2(size * 0.42f, Mathf.Clamp(speed * 0.06f, 0f, size * 2.6f));
                    if (way.sqrMagnitude > 0.01f) tr.localRotation = Quaternion.FromToRotation(Vector3.down, -(Vector3)way.normalized);
                    trails[i].color = new Color(1f, 1f, 1f, 0.6f * Mathf.Clamp01(f * 4f));
                    if (f < 1f) continue;
                    Destroy(coins[i].gameObject);
                    Destroy(trails[i].gameObject);
                    coins[i] = null;
                    landed++;
                    counter.text = (start + amount * landed / count).ToString();
                    pill.localScale = Vector3.one * 1.12f;
                    counterCoin.localScale = coinScale * 1.28f;
                    flashAt = t;
                    for (int s2 = 0; s2 < 5; s2++)
                    {
                        var sp = MakeArt(root, "Spark", null, Color.white, false);
                        sp.sprite = CoinSpark;
                        sp.raycastTarget = false;
                        sp.rectTransform.anchoredPosition = to;
                        sp.rectTransform.sizeDelta = Vector2.one * Random.Range(22f, 40f);
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        sparks.Add((sp.rectTransform, sp, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(160f, 320f), t, Random.Range(-360f, 360f)));
                    }
                    BSAudioManager.Instance?.Tick();
                    if (landed % 2 == 1) BSAudioManager.Instance?.Play("coins", 0.4f);
                }
                pill.localScale = Vector3.MoveTowards(pill.localScale, Vector3.one, Time.unscaledDeltaTime * 1.4f);
                counterCoin.localScale = Vector3.MoveTowards(counterCoin.localScale, coinScale, Time.unscaledDeltaTime * 2.6f);

                // The flash: bright at the landing, gone in a quarter of a second.
                float fl = Mathf.Clamp01((t - flashAt) / 0.26f);
                flash.color = new Color(1f, 1f, 0.85f, (1f - fl) * 0.95f);
                flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.5f, fl);
                flash.transform.SetAsLastSibling();
                for (int s2 = sparks.Count - 1; s2 >= 0; s2--)
                {
                    var (r, img, v, born, turn) = sparks[s2];
                    float age = (t - born) / 0.38f;
                    if (age >= 1f) { Destroy(r.gameObject); sparks.RemoveAt(s2); continue; }
                    r.anchoredPosition = to + v * (age * (1f - 0.45f * age)) * 0.38f;
                    r.localRotation = Quaternion.Euler(0f, 0f, turn * age);
                    r.localScale = Vector3.one * (1f - age * 0.6f);
                    img.color = new Color(1f, 1f, 1f, 1f - age * age);
                    r.SetAsLastSibling();
                }

                // "+N": pops up over the heap, stays while the coins leave, then fades away where it is.
                float pk = Mathf.Clamp01(t / 0.28f);
                float fade = Mathf.Clamp01((t - (pop + wait + gap * (count - 1) + flight * 0.6f)) / 0.3f);
                plus.transform.SetAsLastSibling();
                plus.rectTransform.anchoredPosition = plusAt + new Vector2(0f, 30f * fade);
                plus.rectTransform.localScale = Vector3.one * pk * (1f + 0.35f * Mathf.Sin(pk * Mathf.PI));
                plus.color = new Color(1f, 0.86f, 0.20f, 1f - fade);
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
