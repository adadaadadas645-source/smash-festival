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

            int count = Mathf.Clamp(amount / 10, 8, 16);
            var coins = new RectTransform[count];
            var spread = new Vector2[count];
            var bend = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var img = MakeArt(root, "Coin", "Festival/icon_coin", Color.white);
                img.raycastTarget = false;
                coins[i] = img.rectTransform;
                coins[i].sizeDelta = new Vector2(96f, 96f);
                coins[i].localScale = Vector3.zero;
                float a = Random.Range(0f, Mathf.PI * 2f);
                spread[i] = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(110f, 290f);
                bend[i] = (spread[i] + to) * 0.5f + new Vector2(Random.Range(-300f, 300f), 0f);
            }
            var plus = MakeTxt(root, "Plus", $"+{amount}", 150, new Color(1f, 0.86f, 0.20f));
            plus.enabled = out_ == null;
            plus.rectTransform.sizeDelta = new Vector2(900f, 220f);
            plus.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
            plus.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -10f);
            var plusFrom = new Vector2(0f, 60f);

            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            int landed = 0;
            float end = burst + hang + step * (count - 1) + fly;
            for (float t = 0f; landed < count || t < end; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < count; i++)
                {
                    if (coins[i] == null) continue;
                    if (t < burst)
                    {
                        float k = t / burst, e = 1f - (1f - k) * (1f - k);
                        coins[i].anchoredPosition = Vector2.Lerp(from, spread[i], e);
                        coins[i].localScale = Vector3.one * Mathf.Min(1f, e * 1.3f);
                        continue;
                    }
                    float f = Mathf.Clamp01((t - burst - hang - i * step) / fly);
                    f *= f;
                    coins[i].anchoredPosition = Vector2.Lerp(Vector2.Lerp(spread[i], bend[i], f), Vector2.Lerp(bend[i], to, f), f);
                    coins[i].localScale = Vector3.one;
                    if (f < 1f) continue;
                    Destroy(coins[i].gameObject);
                    coins[i] = null;
                    landed++;
                    counter.text = (start + amount * landed / count).ToString();
                    pill.localScale = Vector3.one * 1.12f;
                    if (landed % 2 == 1) BSAudioManager.Instance?.Play("coins", 0.55f);
                }
                pill.localScale = Vector3.MoveTowards(pill.localScale, Vector3.one, Time.unscaledDeltaTime * 1.4f);

                // "+N": pops up with the burst, waits a moment, then rises with the coins and fades.
                float pop = Mathf.Clamp01(t / 0.28f);
                float rise = Mathf.Clamp01((t - 0.75f) / 0.95f);
                rise = rise * rise * (3f - 2f * rise);
                plus.transform.SetAsLastSibling();
                plus.rectTransform.anchoredPosition = Vector2.Lerp(plusFrom, to + new Vector2(60f, -170f), rise);
                plus.rectTransform.localScale = Vector3.one * (pop * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI)) * Mathf.Lerp(1f, 0.5f, rise));
                plus.color = new Color(1f, 0.86f, 0.20f, 1f - Mathf.Clamp01((rise - 0.8f) / 0.2f));
                yield return null;
            }
            pill.localScale = Vector3.one;
            counter.text = total.ToString();
            Destroy(root.gameObject);
            _nav.blocksRaycasts = true;
            _coinsFlying = Mathf.Max(0, _coinsFlying - 1);
            done?.Invoke();
        }
    }
}
