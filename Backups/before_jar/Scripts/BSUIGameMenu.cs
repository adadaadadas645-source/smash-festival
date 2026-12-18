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
                OpenCard(_exitAsk);
            });
            _menuButtons[3].sprite = Fest("btn_game_exit");
            shade.gameObject.SetActive(false);

            // Put together as the other dialogs are: the name on its plate, a picture and the words on cream, the button below.
            _exitAsk = MakeModal(root, "ExitAsk", 880f, 830f, out var card);
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(plate.transform, "Title", "Leave Level", 64, Color.white).rectTransform, 0, 16, 0, 0);
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 420f));
            bool art = Fest("leave_level") != null;
            if (art) Center(MakeArt(info.transform, "Art", "Festival/leave_level", Color.white).rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(400f, 300f));
            var body = MakeTxt(info.transform, "Txt", art ? "Your progress will be <color=#D9201A>lost</color>!" : "Are you sure?\nYour progress in this level\nwill be <color=#D9201A>lost</color>!", art ? 44 : 50, Navy, TextAnchor.MiddleCenter, false);
            Center(body.rectTransform, new Vector2(0.5f, art ? 0.14f : 0.5f), Vector2.zero, new Vector2(700f, art ? 60f : 240f));
            var leave = MakeBarBtn(card, "Leave", "btn_red_large", "Leave", 60, () =>
            {
                BSGameManager.Instance.OpenMenu();
            });
            Center(leave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(640f, 172f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_exitAsk));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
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
            if (_gameMenu.gameObject.activeSelf) MoveMenu(FadeMenu());
        }

        void HideGameMenu()
        {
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
