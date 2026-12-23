using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The profile card: the player's name and picture.
    public partial class BSUIController
    {
        const string NameKey = "bs_player_name";
        const string AvatarKey = "bs_player_avatar";
        const string DefaultName = "Player";
        const string DefaultAvatar = "seagull";

        // Grid order. Avatars whose PNG is not in Resources/UI/Festival yet are skipped automatically.
        static readonly string[] AvatarIds =
        {
            "starfish", "seagull", "flamingo",
            "coconut", "beach_ball", "bucket",
            "crab", "sandcastle", "lifebuoy",
            "parrot", "turtle", "octopus",
            "dolphin", "pineapple", "penguin",
            "seal", "ice_cream", "pelican"
        };

        static readonly Color Brown = new Color(0.36f, 0.18f, 0.06f);
        static readonly Color Navy = new Color(0.08f, 0.22f, 0.56f);

        GameObject _profileCard;
        ScrollRect _avatarScroll;
        Image _saveFace;
        Image _menuAvatar;
        Image _editAvatar;
        InputField _nameInput;
        string _pendingAvatar;
        readonly Dictionary<string, GameObject> _avatarMarks = new Dictionary<string, GameObject>();

        internal static string MyName => PlayerName;
        internal static string MyAvatar => PlayerAvatar;
        /// On a list of real players not everyone can be "Player".
        internal static void NameNewPlayer()
        {
            if (PlayerPrefs.GetString(NameKey, DefaultName) == DefaultName) PlayerPrefs.SetString(NameKey, DefaultName + Random.Range(1000, 10000));
        }

        static string PlayerName => PlayerPrefs.GetString(NameKey, DefaultName);

        static string PlayerAvatar
        {
            get
            {
                string id = PlayerPrefs.GetString(AvatarKey, DefaultAvatar);
                return Fest("avatar_" + id) != null ? id : DefaultAvatar;
            }
        }

        /// Framed avatar button. Returns the picture; its parent is the sized root.
        Image MakeAvatar(Transform parent, string name, UnityEngine.Events.UnityAction onClick)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var pic = MakeArt(root.transform, "Picture", "Festival/avatar_" + PlayerAvatar, Color.white, false);
            pic.rectTransform.anchorMin = new Vector2(0.065f, 0.065f);
            pic.rectTransform.anchorMax = new Vector2(0.935f, 0.935f);
            pic.rectTransform.offsetMin = pic.rectTransform.offsetMax = Vector2.zero;
            var frame = MakeArt(root.transform, "Frame", "Festival/ui_avatar_frame", Color.white, false);
            Stretch(frame.rectTransform);
            if (onClick != null)
            {
                var btn = root.AddComponent<Button>();
                btn.targetGraphic = frame;
                btn.onClick.AddListener(() =>
                {
                    BSAudioManager.Instance?.PlayUi("tap");
                    onClick.Invoke();
                });
            }
            return pic;
        }

        /// One card over the home page: the picture and the name at the top, every picture to choose from under them.
        void BuildProfile(Transform root)
        {
            var dim = MakePanel(root, "Profile", null, new Color(0f, 0f, 0f, 0.72f), false);
            Stretch(dim.rectTransform);
            _profileCard = dim.gameObject;

            const float trayTop = 440f, trayH = 716f;
            var top = new Vector2(0.5f, 1f);
            var panel = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, trayTop + trayH + 268f));

            var titleArt = MakeArt(panel.transform, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(titleArt.rectTransform, top, new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(titleArt.transform, "Title", "Profile", 72, Color.white).rectTransform, 0, 16, 0, 0);
            var close = MakeArtBtn(panel.transform, "Close", "btn_close", () => CloseCard(_profileCard));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            var band = MakePanel(panel.transform, "Me", Fest("ui_avatar_tray"), Color.white);
            Place(band.rectTransform, top, new Vector2(0f, -146f), new Vector2(826f, 262f));
            _editAvatar = MakeAvatar(band.transform, "Avatar", null);
            Center((RectTransform)_editAvatar.transform.parent, new Vector2(0f, 0.5f), new Vector2(146f, 0f), new Vector2(206f, 206f));
            var field = MakeBar(band.transform, "NameInput", "ui_badge_label");
            Center(field.rectTransform, new Vector2(0f, 0.5f), new Vector2(530f, 0f), new Vector2(516f, 124f));
            _nameField = field.rectTransform;
            BuildMyCups(band.transform);
            var nameTxt = MakeTxt(field.transform, "Text", "", 50, Brown, TextAnchor.MiddleLeft, false);
            nameTxt.supportRichText = false;
            BSText.Keep(nameTxt);
            Stretch(nameTxt.rectTransform, 40, 6, 112, 4);
            _nameInput = field.gameObject.AddComponent<InputField>();
            _nameInput.targetGraphic = field;
            _nameInput.textComponent = nameTxt;
            _nameInput.characterLimit = 12;
            _nameInput.lineType = InputField.LineType.SingleLine;
            _nameInput.onValueChanged.AddListener(_ => RefreshSave());
            var pencil = MakeArtBtn(field.transform, "Edit", "btn_edit", () => _nameInput.ActivateInputField());
            Center(pencil.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-64f, 1f), new Vector2(90f, 90f));

            var tray = MakePanel(panel.transform, "Tray", Fest("ui_offer_panel"), Color.white);
            Place(tray.rectTransform, top, new Vector2(0f, -trayTop), new Vector2(826f, trayH));
            var view = new GameObject("View", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(Mask));
            view.transform.SetParent(tray.transform, false);
            Stretch(view.GetComponent<RectTransform>(), 25, 25, 25, 25);
            // The pictures are cut along the tray's round corners.
            var hole = view.GetComponent<Image>();
            hole.sprite = Fest("ui_offer_panel");
            hole.type = Image.Type.Sliced;
            view.GetComponent<Mask>().showMaskGraphic = false;
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = top;
            _avatarScroll = view.GetComponent<ScrollRect>();
            _avatarScroll.content = content;
            _avatarScroll.horizontal = false;

            const float cell = 222f, step = 250f, pad = 18f;
            int n = 0;
            foreach (var id in AvatarIds)
            {
                if (Fest("avatar_" + id) == null) continue;
                var pic = MakeAvatar(content, id, () => SelectAvatar(id));
                pic.sprite = Fest("avatar_" + id);
                var cellRt = (RectTransform)pic.transform.parent;
                Place(cellRt, top, new Vector2((n % 3 - 1) * step, -pad - n / 3 * step), new Vector2(cell, cell));
                n++;

                var mark = MakeArt(cellRt, "Selected", "Festival/ui_avatar_selected", Color.white, false);
                mark.raycastTarget = false;
                Stretch(mark.rectTransform, -6, -6, -6, -6);
                var check = MakeArt(mark.transform, "Check", "Festival/icon_check", Color.white);
                check.raycastTarget = false;
                Place(check.rectTransform, new Vector2(1f, 0f), new Vector2(12f, -10f), new Vector2(82f, 82f));
                _avatarMarks[id] = mark.gameObject;
            }
            content.sizeDelta = new Vector2(0f, (n + 2) / 3 * step - (step - cell) + pad * 2f);

            var save = MakeGoldRimBtn(panel.transform, "Save", "Save", 66, new Color(0.14f, 0.78f, 0.16f), SaveProfile, out _saveFace);
            Place(save.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(600f, 164f));

            _profileCard.SetActive(false);
        }

        void OpenProfile()
        {
            // With an account the name is the username, for good: only the picture can change.
            bool free = BSBackend.Username.Length == 0;
            _nameInput.text = free ? PlayerName : BSBackend.Username;
            _nameInput.readOnly = !free;
            _nameInput.enabled = free;
            _nameField.Find("Edit").gameObject.SetActive(free);
            SelectAvatar(PlayerAvatar);
            FillMyCups();
            OpenCard(_profileCard);
            // The picture in use is in sight.
            float over = _avatarScroll.content.sizeDelta.y - 666f;
            float at = -((RectTransform)_avatarMarks[PlayerAvatar].transform.parent).anchoredPosition.y - 250f;
            _avatarScroll.StopMovement();
            _avatarScroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, Mathf.Max(0f, over)));
        }

        RectTransform _nameField, _myCups;
        readonly Text[] _myCupTxt = new Text[3];

        /// The Monthly Champion's Cups won, one kind for each of the first three places. Shown only to who has any.
        void BuildMyCups(Transform band)
        {
            _myCups = new GameObject("Cups", typeof(RectTransform)).GetComponent<RectTransform>();
            _myCups.SetParent(band, false);
            Center(_myCups, new Vector2(0f, 0.5f), new Vector2(530f, -66f), new Vector2(516f, 92f));
            for (int i = 0; i < 3; i++)
            {
                var cup = MakeArt(_myCups, "Cup" + i, CupArt(i + 1), Color.white);
                cup.raycastTarget = false;
                Center(cup.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 166f - 34f, 0f), new Vector2(92f, 92f));
                _myCupTxt[i] = MakeTxt(cup.transform, "N", "", 42, Color.white, TextAnchor.MiddleLeft);
                Center(_myCupTxt[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(46f, 0f), new Vector2(84f, 60f));
            }
        }

        static string CupArt(int place)
        {
            string art = "cup_month_" + (place == 1 ? "gold" : place == 2 ? "silver" : "bronze");
            return "Festival/" + (Fest(art) != null ? art : "icon_trophy");
        }

        void FillMyCups()
        {
            var c = BSBackend.MyCups ?? new BSBackend.Cups();
            var n = new[] { c.first, c.second, c.third };
            bool any = n[0] + n[1] + n[2] > 0;
            _myCups.gameObject.SetActive(any);
            _nameField.anchoredPosition = new Vector2(530f, any ? 54f : 0f);
            for (int i = 0; i < 3; i++)
            {
                _myCupTxt[i].text = "x" + n[i];
                _myCupTxt[i].transform.parent.GetComponent<CanvasRenderer>().SetAlpha(n[i] > 0 ? 1f : 0.35f);
            }
        }

        void SelectAvatar(string id)
        {
            _pendingAvatar = id;
            _editAvatar.sprite = Fest("avatar_" + id);
            foreach (var kv in _avatarMarks) kv.Value.SetActive(kv.Key == id);
            RefreshSave();
        }

        string NewName => BSBackend.Username.Length > 0 ? BSBackend.Username : _nameInput.text.Trim().Length > 0 ? _nameInput.text.Trim() : DefaultName;
        bool ProfileChanged => NewName != PlayerName || _pendingAvatar != PlayerAvatar;

        /// Grey until there is something to save.
        void RefreshSave() => _saveFace.sprite = Fest(ProfileChanged ? "btn_green_large" : "btn_gray_large");

        void SaveProfile()
        {
            if (!ProfileChanged) return;
            PlayerPrefs.SetString(NameKey, NewName);
            PlayerPrefs.SetString(AvatarKey, _pendingAvatar);
            PlayerPrefs.Save();
            CloseCard(_profileCard);
            RefreshProfile();
            BSBackend.ProfileChanged();
        }

        // ---------------------------------------------------------------- a player still called "Player1234" is asked for a name

        const string NameAskKey = "bs_name_ask";
        const int FirstNameAsk = 5, NameAskEvery = 10; // levels

        GameObject _nameAsk;
        InputField _askInput;
        Image _askAvatar, _askFace;

        static bool IsNamed
        {
            get
            {
                if (BSBackend.Username.Length > 0) return true;
                string name = PlayerName;
                if (!name.StartsWith(DefaultName)) return true;
                for (int i = DefaultName.Length; i < name.Length; i++) if (!char.IsDigit(name[i])) return true;
                return false;
            }
        }

        void BuildNameAsk(Transform root)
        {
            var card = TitledCard(root, "NameAsk", "Your Name", 1010f, out _nameAsk);
            card.anchoredPosition = new Vector2(0f, 250f); // the keyboard comes up under it
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 600f));
            _askAvatar = MakeAvatar(info.transform, "Avatar", null);
            Center((RectTransform)_askAvatar.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(230f, 230f));
            var words = MakeTxt(info.transform, "Txt", "Choose a name to show\non the leaderboard!", 42, Navy, TextAnchor.MiddleCenter, false);
            Center(words.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -346f), new Vector2(700f, 110f));

            var field = MakeBar(info.transform, "Name", "ui_badge_label");
            Center(field.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -490f), new Vector2(620f, 128f));
            var txt = MakeTxt(field.transform, "Text", "", 52, Brown, TextAnchor.MiddleCenter, false);
            txt.supportRichText = false;
            BSText.Keep(txt);
            Stretch(txt.rectTransform, 40, 6, 40, 4);
            var hint = MakeTxt(field.transform, "Hint", "Enter your name", 46, new Color(Brown.r, Brown.g, Brown.b, 0.45f), TextAnchor.MiddleCenter, false);
            Stretch(hint.rectTransform, 40, 6, 40, 4);
            _askInput = field.gameObject.AddComponent<InputField>();
            _askInput.targetGraphic = field;
            _askInput.textComponent = txt;
            _askInput.placeholder = hint;
            _askInput.characterLimit = 12;
            _askInput.lineType = InputField.LineType.SingleLine;
            _askInput.onValueChanged.AddListener(_ => RefreshAsk());

            var save = MakeGoldRimBtn(card, "Save", "Save", 64, new Color(0.14f, 0.78f, 0.16f), SaveAskedName, out _askFace);
            Center(save.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(600f, 164f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_nameAsk));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
        }

        void RefreshAsk() => _askFace.sprite = Fest(_askInput.text.Trim().Length > 0 ? "btn_green_large" : "btn_gray_large");

        /// On the home page with nothing else going on: after a few levels, and then every ten until there is a name.
        void AskName()
        {
            int level = BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 0;
            if (level < PlayerPrefs.GetInt(NameAskKey, FirstNameAsk) || IsNamed || _cupRising || _balComing || !HomeIsFree()) return;
            PlayerPrefs.SetInt(NameAskKey, level + NameAskEvery);
            _askAvatar.sprite = Fest("avatar_" + PlayerAvatar);
            _askInput.text = "";
            RefreshAsk();
            OpenCard(_nameAsk);
        }

        void SaveAskedName()
        {
            string name = _askInput.text.Trim();
            if (name.Length == 0) { _askInput.ActivateInputField(); return; }
            PlayerPrefs.SetString(NameKey, name);
            PlayerPrefs.Save();
            CloseCard(_nameAsk);
            BSBackend.ProfileChanged();
            ShowToast("Nice to meet you, " + name + "!");
        }

        void RefreshProfile() => _menuAvatar.sprite = Fest("avatar_" + PlayerAvatar);
    }
}
