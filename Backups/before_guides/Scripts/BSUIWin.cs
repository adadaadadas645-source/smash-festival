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
        static readonly Color[] ConfettiColors =
        {
            new Color(0.97f, 0.27f, 0.27f), new Color(1f, 0.80f, 0.16f), new Color(0.20f, 0.72f, 0.98f),
            new Color(0.36f, 0.85f, 0.35f), new Color(0.72f, 0.38f, 0.95f), new Color(1f, 0.50f, 0.75f),
        };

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
            // The picture is 16:9; its finished logo is 59% of its width, centred 46% across and 49% down.
            float w = _canvasRt.rect.width, h = _canvasRt.rect.height;
            float fw = Mathf.Min(w * 0.78f, h * 0.45f) / 0.588f, fh = fw * 9f / 16f;
            var rt = _filmImg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.58f);
            rt.pivot = new Vector2(0.4625f, 0.506f);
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
            StartCoroutine(ConfettiRain(_winFilm.transform, 90, 0.35f));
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

        IEnumerator ConfettiRain(Transform parent, int count, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var root = new GameObject("Confetti", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            Stretch(root);
            float w = _canvasRt.rect.width, h = _canvasRt.rect.height;
            var bits = new RectTransform[count];
            var start = new Vector2[count];
            var move = new Vector4[count]; // fall speed, sway, spin, phase
            for (int i = 0; i < count; i++)
            {
                var img = MakePanel(root, "Bit", null, ConfettiColors[i % ConfettiColors.Length], false);
                img.raycastTarget = false;
                bits[i] = img.rectTransform;
                bits[i].sizeDelta = new Vector2(Random.Range(14f, 24f), Random.Range(20f, 36f));
                start[i] = new Vector2(Random.Range(-0.5f, 0.5f) * w, h * 0.5f + Random.Range(20f, h * 0.55f));
                move[i] = new Vector4(Random.Range(0.75f, 1.15f) * h, Random.Range(20f, 60f), Random.Range(-360f, 360f), Random.Range(0f, 6f));
            }
            for (float t = 0f; t < 2.6f && root != null; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    var m = move[i];
                    bits[i].anchoredPosition = start[i] + new Vector2(Mathf.Sin(t * 3f + m.w) * m.y, -m.x * t);
                    bits[i].localRotation = Quaternion.Euler(0f, 0f, m.z * t);
                    bits[i].localScale = new Vector3(Mathf.Cos(t * 7f + m.w), 1f, 1f);
                }
                yield return null;
            }
            if (root != null) Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------ coins on the home page

        /// `amount` coins (already added) burst out of the middle of the page under a "+N" and fly into the counter.
        public void FlyCoins(int amount, int total)
        {
            if (amount > 0) StartCoroutine(FlyCoinsRoutine(amount, total));
        }

        IEnumerator FlyCoinsRoutine(int amount, int total)
        {
            const float burst = 0.30f, hang = 0.25f, fly = 0.55f, step = 0.06f;
            int start = total - amount;
            _menuCoinsTxt.text = start.ToString();

            // Covers the page: no tap lands until the coins are in.
            var cover = MakePanel(_menuRoot.transform, "CoinFlight", null, Color.clear, false);
            var root = cover.rectTransform;
            Stretch(root);
            _nav.blocksRaycasts = false;
            yield return new WaitForSecondsRealtime(0.30f);

            var pill = (RectTransform)_menuCoinsTxt.transform.parent;
            var counterCoin = (RectTransform)pill.Find("CoinIc");
            Vector2 to = root.InverseTransformPoint(counterCoin.TransformPoint(counterCoin.rect.center));
            var from = new Vector2(0f, -40f);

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
                    _menuCoinsTxt.text = (start + amount * landed / count).ToString();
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
            _menuCoinsTxt.text = total.ToString();
            Destroy(root.gameObject);
            _nav.blocksRaycasts = true;
        }
    }
}
