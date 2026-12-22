using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The gear in play, as in Royal Smash: music, sound, vibration and leave drop out of it one after another.
    public partial class BSUIController
    {
        const float MenuButton = 136f, MenuStep = 146f, MenuFade = 0.16f;

        CanvasGroup _gameMenu;
        GameObject _exitAsk;
        readonly Image[] _menuButtons = new Image[4];
        Coroutine _menuMotion;

        void BuildGameMenu(Transform root)
        {
            var shade = MakePanel(root, "GameMenu", null, new Color(0.024f, 0.016f, 0.055f, 0.55f), false);
            Stretch(shade.rectTransform);
            var away = shade.gameObject.AddComponent<Button>();
            away.transition = Selectable.Transition.None;
            away.onClick.AddListener(CloseGameMenu);
            _gameMenu = shade.gameObject.AddComponent<CanvasGroup>();

            AddMenuButton(0, "Music", () => Flip(a => a.MusicOn = !a.MusicOn), null);
            AddMenuButton(1, "Sound", () => Flip(a => a.SoundOn = !a.SoundOn), null);
            AddMenuButton(2, "Vibration", () => Flip(a => a.HapticsOn = !a.HapticsOn), null);
            AddMenuButton(3, "Exit", () =>
            {
                HideGameMenu();
                OpenExitAsk();
            });
            _menuButtons[3].sprite = Fest("btn_game_exit");
            shade.gameObject.SetActive(false);

            BuildExitAsk(root);
        }

        CanvasGroup _exitTouch;
        RectTransform _exitFirst, _exitSure, _exitFeature;
        Text _exitFirstTxt, _exitSureTxt, _exitStreakTxt, _exitBalloonTxt, _exitDucksTxt;
        GameObject _exitLife, _exitLifeBadge, _exitStreak, _exitBalloon, _exitDucks;

        /// Leave Level, then, as it slides off, what goes with it: a life, the streak, the balloon's way up.
        void BuildExitAsk(Transform root)
        {
            var dim = MakePanel(root, "ExitAsk", null, new Color(0f, 0f, 0f, 0.68f), false);
            Stretch(dim.rectTransform);
            _exitAsk = dim.gameObject;
            _exitTouch = new GameObject("Panel", typeof(RectTransform)).AddComponent<CanvasGroup>();
            _exitTouch.transform.SetParent(dim.transform, false);
            Stretch((RectTransform)_exitTouch.transform);

            _exitFirst = MakeExitCard("First", "Leave Level", AskToLeave, out var info, out _exitFirstTxt);
            var art = MakeArt(info, "Art", "Festival/leave_level", Color.white);
            Center(art.rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(400f, 312f));
            _exitLife = LostHeart(info, 136f);
            Center((RectTransform)_exitLife.transform, new Vector2(0.5f, 0.60f), new Vector2(238f, 56f), Vector2.zero);

            _exitSure = MakeExitCard("Sure", "Are You Sure?", LeaveOrFeature, out info, out _exitSureTxt);
            _exitLifeBadge = LostHeart(info, 214f);
            _exitStreak = MakeLostBadge(info, "Streak", "badge_streak", out _exitStreakTxt);
            _exitDucks = MakeLostBadge(info, "Ducks", "badge_duck", out _exitDucksTxt);
            _exitBalloon = MakeLostBadge(info, "Balloon", "badge_balloon", out _exitBalloonTxt);
            // An event's own step after them (the Jump Race's), filled by the event; with nothing to lose it is skipped.
            _exitFeature = MakeExitCard("Feature", "Are You Sure?", () => BSGameManager.Instance.LeaveLevel(), out info, out _);
            BuildFeatureLoss(info, true);
            _exitFeature.gameObject.SetActive(false);
            _exitAsk.SetActive(false);
        }

        /// A heart with the one life that goes, and the red cross of the other things lost.
        GameObject LostHeart(Transform info, float size)
        {
            var go = new GameObject("Life", typeof(RectTransform));
            go.transform.SetParent(info, false);
            var heart = MakeArt(go.transform, "Heart", "Festival/icon_heart", Color.white);
            Center(heart.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size * 0.9f));
            Stretch(MakeTxt(heart.transform, "Num", "-1", Mathf.RoundToInt(size * 0.38f), Color.white).rectTransform, 0, size * 0.08f, size * 0.04f, 0);
            Center(MakeArt(go.transform, "Lost", "Festival/icon_lost", Color.white).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.38f, size * 0.34f), Vector2.one * (size * 0.38f));
            return go;
        }

        RectTransform MakeExitCard(string name, string title, UnityEngine.Events.UnityAction go, out Transform info, out Text txt)
        {
            var card = MakePanel(_exitTouch.transform, name, Fest("ui_popup_panel"), Color.white).rectTransform;
            Center(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 830f));
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(plate.transform, "Title", title, 64, Color.white).rectTransform, 0, 16, 0, 0);
            var panel = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(panel.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 420f));
            info = panel.transform;
            txt = MakeTxt(info, "Txt", "", 44, Navy, TextAnchor.MiddleCenter, false);
            Center(txt.rectTransform, new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(650f, 60f));
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 30;
            txt.resizeTextMaxSize = 44;
            var leave = MakeBarBtn(card, "Leave", "btn_red_large", "Leave", 60, go);
            Center(leave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(640f, 172f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_exitAsk));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
            return card;
        }

        void OpenExitAsk()
        {
            var gm = BSGameManager.Instance;
            bool own = !gm.Reviewing, life = own && gm.EndlessLivesSeconds == 0 && gm.Lives > 0;
            _exitLife.SetActive(life);
            _exitLifeBadge.SetActive(life);
            _exitFirstTxt.text = life ? "You will lose <color=#D9201A>progress</color> and a <color=#D9201A>life</color>!" : "Your progress will be <color=#D9201A>lost</color>!";
            _exitStreak.SetActive(own && gm.WinStreak > 0);
            _exitStreakTxt.text = "Streak x" + gm.WinStreak;
            _exitDucks.SetActive(own && BSDuckRace.Step > 0);
            _exitDucksTxt.text = "x" + BSDuckRace.Multiplier;
            _exitBalloon.SetActive(own && BSBalloon.Step > BSBalloon.Floor);
            _exitBalloonTxt.text = $"{BSBalloon.Step}/{BSBalloon.NextStop}";
            _exitSureTxt.text = life ? "You will lose <color=#D9201A>1 life</color>!" : "You will <color=#D9201A>lose</color> your progress!";
            LayLost((_exitLifeBadge, 250f), (_exitDucks, 214f), (_exitStreak, 214f), (_exitBalloon, 214f));
            _exitFirst.gameObject.SetActive(true);
            _exitSure.gameObject.SetActive(false);
            _exitFeature.gameObject.SetActive(false);
            DressFeatureLoss();
            _exitFirst.anchoredPosition = Vector2.zero;
            _exitTouch.blocksRaycasts = true;
            OpenCard(_exitAsk);
        }

        /// With nothing to lose but the level there is nothing more to ask.
        void AskToLeave()
        {
            bool feature = false;
            FeatureLoss(ref feature);
            if (_exitLifeBadge.activeSelf || _exitDucks.activeSelf || _exitStreak.activeSelf || _exitBalloon.activeSelf) StartCoroutine(SlideToAsk(_exitAsk, _exitTouch, _exitFirst, _exitSure));
            else if (feature) StartCoroutine(SlideToAsk(_exitAsk, _exitTouch, _exitFirst, _exitFeature));
            else BSGameManager.Instance.LeaveLevel();
        }

        /// After the life, ducks, streak and balloon: the event's own step, if it has something to lose.
        void LeaveOrFeature()
        {
            bool feature = false;
            FeatureLoss(ref feature);
            if (feature) StartCoroutine(SlideToAsk(_exitAsk, _exitTouch, _exitSure, _exitFeature));
            else BSGameManager.Instance.LeaveLevel();
        }

        void AddMenuButton(int i, string name, UnityEngine.Events.UnityAction press, string sound = "tap")
        {
            var btn = MakeArtBtn(_gameMenu.transform, name, "btn_game_exit", press, sound);
            _menuButtons[i] = btn.GetComponent<Image>();
            Center(_menuButtons[i].rectTransform, new Vector2(1f, 1f), MenuPlace(i), Vector2.one * MenuButton);
        }

        /// Straight under the gear, whose middle is 94 from the right and 214 from the top.
        static Vector2 MenuPlace(int i) => new Vector2(-94f, -214f - MenuStep * (i + 1));

        void Flip(Func<BSAudioManager, bool> change)
        {
            var a = BSAudioManager.Instance;
            if (a == null) return;
            bool on = change(a);
            a.ApplySettings();
            a.PlayUi(on ? "toggleOn" : "toggleOff");
            RefreshGameMenu();
        }

        void RefreshGameMenu()
        {
            var a = BSAudioManager.Instance;
            if (a == null) return;
            _menuButtons[0].sprite = Fest(a.MusicOn ? "btn_game_music_on" : "btn_game_music_off");
            _menuButtons[1].sprite = Fest(a.SoundOn ? "btn_game_sound_on" : "btn_game_sound_off");
            _menuButtons[2].sprite = Fest(a.HapticsOn ? "btn_game_vibration_on" : "btn_game_vibration_off");
        }

        void OpenGameMenu()
        {
            // Once the level is won the film is already on its way.
            if (BSGameManager.Instance == null || BSGameManager.Instance.State != BSGameState.Playing) return;
            RefreshGameMenu();
            _gameMenu.gameObject.SetActive(true);
            _gameMenu.blocksRaycasts = true;
            MoveMenu(DropMenu());
        }

        void CloseGameMenu()
        {
            if (!_gameMenu.gameObject.activeSelf) return;
            BSCannon.ClosedAt = Time.frameCount;
            MoveMenu(FadeMenu());
        }

        void HideGameMenu()
        {
            if (_gameMenu != null && _gameMenu.gameObject.activeSelf) BSCannon.ClosedAt = Time.frameCount;
            if (_gameMenu != null) _gameMenu.gameObject.SetActive(false);
            if (_exitAsk != null) HideNow(_exitAsk);
        }

        void MoveMenu(IEnumerator motion)
        {
            if (_menuMotion != null) StopCoroutine(_menuMotion);
            _menuMotion = StartCoroutine(motion);
        }

        IEnumerator DropMenu()
        {
            for (float t = 0f; ; t += Time.deltaTime)
            {
                _gameMenu.alpha = Mathf.Clamp01(t / MenuFade);
                for (int i = 0; i < _menuButtons.Length; i++)
                {
                    // Royal Smash's spring (friction 12, tension 220), each 40 ms after the one above.
                    float s = Mathf.Max(0f, t - i * 0.04f);
                    float k = 1f - Mathf.Exp(-6f * s) * (Mathf.Cos(13.56f * s) + 0.4425f * Mathf.Sin(13.56f * s));
                    _menuButtons[i].rectTransform.anchoredPosition = MenuPlace(i) + new Vector2(0f, (1f - k) * 68f * (i + 1));
                    _menuButtons[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.4f));
                }
                if (t > 1.2f) yield break;
                yield return null;
            }
        }

        IEnumerator FadeMenu()
        {
            _gameMenu.blocksRaycasts = false;
            float from = _gameMenu.alpha;
            for (float t = 0f; t < MenuFade; t += Time.deltaTime)
            {
                _gameMenu.alpha = from * (1f - t / MenuFade);
                yield return null;
            }
            _gameMenu.gameObject.SetActive(false);
        }
    }
}
