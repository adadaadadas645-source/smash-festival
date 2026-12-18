using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Profile page and the edit-profile popup.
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
            "crab", "sandcastle", "lifebuoy"
        };

        static readonly Color Brown = new Color(0.36f, 0.18f, 0.06f);
        static readonly Color Navy = new Color(0.08f, 0.22f, 0.56f);

        GameObject _profilePage;
        GameObject _profileEdit;
        Image _menuAvatar;
        Image _pageAvatar;
        Image _editAvatar;
        Text _pageNameTxt;
        Text _pageLevelTxt;
        InputField _nameInput;
        string _pendingAvatar;
        readonly Dictionary<string, GameObject> _avatarMarks = new Dictionary<string, GameObject>();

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

        void BuildProfile(Transform root)
        {
            BuildProfilePage(root);
            BuildProfileEdit(root);
        }

        void BuildProfilePage(Transform root)
        {
            _profilePage = new GameObject("ProfilePage", typeof(RectTransform));
            _profilePage.transform.SetParent(root, false);
            Stretch(_profilePage.GetComponent<RectTransform>());
            var page = _profilePage.transform;
            MakeCoverBg(page, "bg_page", 852f / 1846f);

            MakeHeader(page, "Profile", () => ClosePage(_profilePage));

            var card = MakePanel(page, "Card", Fest("ui_profile_card"), Color.white);
            card.rectTransform.anchorMin = new Vector2(0f, 1f);
            card.rectTransform.anchorMax = new Vector2(1f, 1f);
            card.rectTransform.pivot = new Vector2(0.5f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(0f, -420f);
            card.rectTransform.sizeDelta = new Vector2(-64f, 320f);

            _pageAvatar = MakeAvatar(card.transform, "Avatar", OpenProfileEdit);
            var avatarRt = (RectTransform)_pageAvatar.transform.parent;
            Place(avatarRt, new Vector2(0.29f, 1f), new Vector2(0f, 72f), new Vector2(236f, 236f));
            avatarRt.pivot = new Vector2(0.5f, 1f);
            var edit = MakeArtBtn(avatarRt, "Edit", "btn_edit", OpenProfileEdit);
            Place(edit.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(22f, -10f), new Vector2(80f, 80f));

            var field = MakeBar(card.transform, "NameField", "ui_name_field");
            Place(field.rectTransform, new Vector2(0.29f, 0f), new Vector2(0f, 46f), new Vector2(380f, 84f));
            field.rectTransform.pivot = new Vector2(0.5f, 0f);
            _pageNameTxt = MakeTxt(field.transform, "Name", PlayerName, 42, Color.white);
            Stretch(_pageNameTxt.rectTransform, 16, 2, 16, 0);

            var line = MakePanel(card.transform, "Divider", null, new Color(0.72f, 0.56f, 0.38f, 0.7f), false);
            line.rectTransform.anchorMin = new Vector2(0.60f, 0.17f);
            line.rectTransform.anchorMax = new Vector2(0.60f, 0.83f);
            line.rectTransform.sizeDelta = new Vector2(5f, 0f);

            var lvlLbl = MakeTxt(card.transform, "LevelLbl", "Level", 48, Navy, TextAnchor.MiddleCenter, false);
            Place(lvlLbl.rectTransform, new Vector2(0.79f, 0.70f), Vector2.zero, new Vector2(320f, 66f));
            lvlLbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _pageLevelTxt = MakeTxt(card.transform, "Level", "1", 96, new Color(1f, 0.82f, 0.14f));
            Place(_pageLevelTxt.rectTransform, new Vector2(0.79f, 0.38f), Vector2.zero, new Vector2(340f, 120f));
            _pageLevelTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _profilePage.SetActive(false);
        }

        void BuildProfileEdit(Transform root)
        {
            var available = new List<string>();
            foreach (var id in AvatarIds)
                if (Fest("avatar_" + id) != null) available.Add(id);

            const float cell = 210f, gap = 22f, pad = 38f;
            int rows = Mathf.Max(1, (available.Count + 2) / 3);
            float trayW = cell * 3f + gap * 2f + pad * 2f;
            float trayH = cell * rows + gap * (rows - 1) + pad * 2f;
            const float trayTop = 390f;

            var dim = MakePanel(root, "ProfileEdit", null, new Color(0f, 0f, 0f, 0.72f), false);
            Stretch(dim.rectTransform);
            _profileEdit = dim.gameObject;

            var panel = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(890f, trayTop + trayH + 250f));

            var titleArt = MakeArt(panel.transform, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(titleArt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(800f, 232f));
            var title = MakeTxt(titleArt.transform, "Title", "Edit Profile", 64, Color.white);
            Stretch(title.rectTransform, 0, 16, 0, 0);
            var close = MakeArtBtn(panel.transform, "Close", "btn_close", () => CloseCard(_profileEdit));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            _editAvatar = MakeAvatar(panel.transform, "Avatar", null);
            Place((RectTransform)_editAvatar.transform.parent, new Vector2(0f, 1f), new Vector2(74f, -152f), new Vector2(200f, 200f));

            var field = MakeBar(panel.transform, "NameInput", "ui_name_field");
            Place(field.rectTransform, new Vector2(1f, 1f), new Vector2(-74f, -198f), new Vector2(520f, 108f));
            var nameTxt = MakeTxt(field.transform, "Text", "", 44, Color.white);
            nameTxt.supportRichText = false;
            Stretch(nameTxt.rectTransform, 30, 6, 110, 4);
            _nameInput = field.gameObject.AddComponent<InputField>();
            _nameInput.targetGraphic = field;
            _nameInput.textComponent = nameTxt;
            _nameInput.characterLimit = 12;
            _nameInput.lineType = InputField.LineType.SingleLine;
            var pencil = MakeArtBtn(field.transform, "Edit", "btn_edit", () => _nameInput.ActivateInputField());
            Place(pencil.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(84f, 84f));

            var tray = MakePanel(panel.transform, "Tray", Fest("ui_avatar_tray"), Color.white);
            Place(tray.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -trayTop), new Vector2(trayW, trayH));
            for (int i = 0; i < available.Count; i++)
            {
                string id = available[i];
                var pic = MakeAvatar(tray.transform, id, () => SelectAvatar(id));
                pic.sprite = Fest("avatar_" + id);
                var cellRt = (RectTransform)pic.transform.parent;
                Place(cellRt, new Vector2(0f, 1f),
                    new Vector2(pad + (i % 3) * (cell + gap), -pad - (i / 3) * (cell + gap)), new Vector2(cell, cell));

                var mark = MakeArt(cellRt, "Selected", "Festival/ui_avatar_selected", Color.white, false);
                mark.raycastTarget = false;
                Stretch(mark.rectTransform, -5, -5, -5, -5);
                var check = MakeArt(mark.transform, "Check", "Festival/icon_check", Color.white);
                check.raycastTarget = false;
                Place(check.rectTransform, new Vector2(1f, 0f), new Vector2(10f, -10f), new Vector2(72f, 72f));
                _avatarMarks[id] = mark.gameObject;
            }

            var save = MakeGoldRimBtn(panel.transform, "Save", "Save", 62, new Color(0.14f, 0.78f, 0.16f), SaveProfile, out _);
            Place(save.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(480f, 152f));

            _profileEdit.SetActive(false);
        }

        void OpenProfile()
        {
            RefreshProfile(BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 1);
            OpenPage(_profilePage);
        }

        void OpenProfileEdit()
        {
            _nameInput.text = PlayerName;
            SelectAvatar(PlayerAvatar);
            OpenCard(_profileEdit);
        }

        void SelectAvatar(string id)
        {
            _pendingAvatar = id;
            _editAvatar.sprite = Fest("avatar_" + id);
            foreach (var kv in _avatarMarks) kv.Value.SetActive(kv.Key == id);
        }

        void SaveProfile()
        {
            string n = _nameInput.text.Trim();
            PlayerPrefs.SetString(NameKey, n.Length > 0 ? n : DefaultName);
            PlayerPrefs.SetString(AvatarKey, _pendingAvatar);
            PlayerPrefs.Save();
            CloseCard(_profileEdit);
            RefreshProfile(BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 1);
        }

        void RefreshProfile(int level)
        {
            var sprite = Fest("avatar_" + PlayerAvatar);
            _menuAvatar.sprite = sprite;
            _pageAvatar.sprite = sprite;
            _pageNameTxt.text = PlayerName;
            _pageLevelTxt.text = level.ToString();
        }
    }
}
