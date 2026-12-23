using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The settings page's buttons for the player's account, the card they open, and the card that says or asks something.
    public partial class BSUIController
    {
        static readonly Color Wrong = new Color(0.85f, 0.13f, 0.10f);

        GameObject _account, _notice;
        RectTransform _settingsRows;
        Text _saveLabel;

        // ------------------------------------------------------------------ Settings

        /// A button with its own picture at the left end once that is drawn ("btn_save_progress"); until then a plain one.
        Button MakeDrawnBtn(Transform parent, string name, string art, string plain, string label, int size, UnityEngine.Events.UnityAction onClick)
        {
            if (Fest(art) == null) return MakeBarBtn(parent, name, plain, label, size, onClick);
            var btn = MakeArtBtn(parent, name, art, onClick);
            var txt = MakeTxt(btn.transform, "Label", label, size, Color.white);
            Fit(txt, size);
            txt.rectTransform.anchorMin = new Vector2(0.315f, 0.14f);
            txt.rectTransform.anchorMax = new Vector2(0.945f, 0.90f);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        const float SettingsRowsTop = 724f, SettingsRowsHigh = 1116f;

        void BuildSettingsRows(Transform page)
        {
            _settingsRows = new GameObject("MenuRows", typeof(RectTransform)).GetComponent<RectTransform>();
            _settingsRows.SetParent(page, false);
            Place(_settingsRows, new Vector2(0.5f, 1f), new Vector2(0f, -SettingsRowsTop), new Vector2(640f, SettingsRowsHigh));
            float y = 0f;
            Button Row(string name, string art, string plain, string label, UnityEngine.Events.UnityAction onClick)
            {
                var b = MakeDrawnBtn(_settingsRows, name, art, plain, label, 50, onClick);
                Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -y), new Vector2(614f, 184f));
                y += 194f;
                return b;
            }
            _saveLabel = Row("SaveProgress", "btn_save_progress", "btn_blue_large", "Save Progress", OpenSaveProgress).GetComponentInChildren<Text>();
            Row("RestoreAccount", "btn_restore_account", "btn_purple_large", "Restore Account", () => OpenAccount(false));
            Row("RestorePurchases", "btn_restore_purchases", "btn_blue_large", "Restore Purchases", () => StartCoroutine(RestoreRun()));
            Row("Support", "btn_support", "btn_green_large", "Support", () => OpenLink(SupportUrl));
            Row("RemoveAccount", "btn_remove_account", "btn_red_large", "Remove Account", AskRemove);
            for (int i = 0; i < 2; i++)
            {
                string kind = i == 0 ? "terms" : "privacy";
                var b = MakeDrawnBtn(_settingsRows, kind, "btn_" + kind, "btn_dark_small", i == 0 ? "Terms" : "Privacy", 38, () => OpenLegal(kind));
                Center(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2((i - 0.5f) * 344f, -y - 62f), new Vector2(330f, 110f));
            }
        }

        /// On a short screen (a tablet) all of them stand that much smaller.
        void FitSettingsRows()
        {
            float room = ((RectTransform)_settingsPopup.transform).rect.height - SettingsRowsTop - 40f;
            _settingsRows.localScale = Vector3.one * Mathf.Min(1f, room / SettingsRowsHigh);
            _saveLabel.text = BSBackend.Username.Length > 0 ? "Progress Saved" : "Save Progress";
        }

        void OpenSaveProgress()
        {
            if (BSBackend.Username.Length == 0) OpenAccount(true);
            else Notice("Progress Saved", "Your username is <color=#1C62D6>" + BSBackend.Username + "</color>.\nOn a new phone, use Restore Account with your username and password.", "OK", null);
        }

        // ------------------------------------------------------------------ The card

        InputField _accountName, _accountPass;
        Text _accountTitle, _accountWords, _accountNote, _accountGo;
        Image _accountArt;
        bool _accountNew, _accountBusy;

        void BuildAccount(Transform root)
        {
            var card = TitledCard(root, "Account", "", 1070f, out _account);
            card.anchoredPosition = new Vector2(0f, 230f); // the keyboard comes up under it
            _accountTitle = card.Find("TitlePlate/Title").GetComponent<Text>();
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(770f, 660f));
            _accountArt = MakeArt(info.transform, "Art", "Festival/icon_check", Color.white);
            _accountArt.raycastTarget = false;
            Center(_accountArt.rectTransform, new Vector2(0f, 1f), new Vector2(142f, -134f), new Vector2(184f, 184f));
            _accountWords = MakeTxt(info.transform, "Txt", "", 36, Navy, TextAnchor.MiddleCenter, false);

            _accountName = AccountField(info.transform, "Name", "Username", -310f, 16, false);
            _accountPass = AccountField(info.transform, "Pass", "Password", -452f, 32, true);
            _accountNote = MakeTxt(info.transform, "Note", "", 32, Wrong, TextAnchor.MiddleCenter, false);
            Center(_accountNote.rectTransform, TopMid, new Vector2(0f, -576f), new Vector2(690f, 100f));

            var go = MakeBarBtn(card, "Go", "btn_green_large", "Save", 60, SendAccount);
            _accountGo = go.GetComponentInChildren<Text>();
            Center(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(600f, 168f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => { if (!_accountBusy) CloseCard(_account); });
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
        }

        InputField AccountField(Transform parent, string name, string hint, float y, int limit, bool secret)
        {
            var field = MakeBar(parent, name, "ui_badge_label");
            Center(field.rectTransform, TopMid, new Vector2(0f, y), new Vector2(660f, 124f));
            var txt = MakeTxt(field.transform, "Text", "", 48, Brown, TextAnchor.MiddleCenter, false);
            txt.supportRichText = false;
            BSText.Keep(txt);
            Stretch(txt.rectTransform, 40, 6, 40, 4);
            var ghost = MakeTxt(field.transform, "Hint", hint, 44, new Color(Brown.r, Brown.g, Brown.b, 0.45f), TextAnchor.MiddleCenter, false);
            Stretch(ghost.rectTransform, 40, 6, 40, 4);
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.textComponent = txt;
            input.placeholder = ghost;
            input.characterLimit = limit;
            input.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        /// `fresh`: a username and a password are chosen for what this phone has; otherwise an account's progress comes to this phone.
        void OpenAccount(bool fresh)
        {
            _accountNew = fresh;
            _accountBusy = false;
            _accountTitle.text = fresh ? "Save Progress" : "Restore Account";
            _accountGo.text = fresh ? "Save" : "Restore";
            _accountWords.text = fresh
                ? "Choose a username and a password to play on a new phone. The username <color=#D9201A>can't be changed</color> later."
                : "Enter your username and password. This phone's progress <color=#D9201A>will be replaced</color> by your account's.";
            var art = Fest(fresh ? "account_save" : "account_restore");
            _accountArt.gameObject.SetActive(art != null);
            _accountArt.sprite = art;
            Center(_accountWords.rectTransform, TopMid, new Vector2(art != null ? 108f : 0f, -134f), new Vector2(art != null ? 470f : 690f, 210f));
            // A new username fits the profile's plate (12); restoring, the 16 older accounts may have.
            _accountName.characterLimit = fresh ? 12 : 16;
            _accountPass.characterLimit = fresh ? 20 : 32;
            _accountName.text = _accountPass.text = "";
            NoteAccount("", true);
            OpenCard(_account);
        }

        void NoteAccount(string text, bool good)
        {
            _accountNote.color = good ? Navy : Wrong;
            _accountNote.text = text;
        }

        void SendAccount()
        {
            if (_accountBusy) return;
            string name = _accountName.text.Trim(), pass = _accountPass.text;
            if (!Regex.IsMatch(name, _accountNew ? @"^[\p{L}\p{N}_.]{3,12}$" : @"^[\p{L}\p{N}_.]{3,16}$")) { NoteAccount(AccountWrong("invalid_request"), false); return; }
            if (pass.Length < 4) { NoteAccount("Password: at least 4 characters.", false); return; }
            _accountBusy = true;
            NoteAccount("Please wait...", true);
            if (_accountNew) BSBackend.CreateAccount(name, pass, Done);
            else BSBackend.RecoverAccount(name, pass, Done);

            void Done(string wrong)
            {
                _accountBusy = false;
                if (wrong != null) { NoteAccount(AccountWrong(wrong), false); return; }
                _accountPass.text = "";
                CloseCard(_account);
                if (_accountNew)
                {
                    FitSettingsRows();
                    Notice("Progress Saved", "Your username is <color=#1C62D6>" + BSBackend.Username + "</color>.\nKeep your password safe: you need it on a new phone.", "OK", null);
                }
                else Notice("Welcome Back!", "Your account is restored.\nThe game will now start again.", "Play", BSBackend.Restart);
            }
        }

        static string AccountWrong(string code)
        {
            switch (code)
            {
                case "username_taken": return "This username is taken. Try another one.";
                case "account_exists": return "You already have an account.";
                case "invalid_credentials": return "Wrong username or password.";
                case "account_locked":
                case "rate_limited": return "Too many tries. Please wait 15 minutes.";
                case "offline": return "No connection. Check your internet and try again.";
                case "name_rude": return "This username is not allowed. Try another one.";
                case "invalid_request": return "Username: 3-12 letters or digits, no spaces (_ and . are fine).";
                default: return "Something went wrong. Please try again.";
            }
        }

        // ------------------------------------------------------------------ Remove Account

        void AskRemove() => Notice("Remove Account?",
            "This deletes your levels, coins, boosters, username and leaderboard places <color=#D9201A>for good</color>. It can't be undone.",
            "Remove", RemoveAccount, "Cancel", "account_remove");

        void RemoveAccount()
        {
            ShowBusy(true);
            BSBackend.DeleteAccount(wrong =>
            {
                ShowBusy(false);
                if (wrong == null) Notice("Account Removed", "Everything is deleted.\nThe game starts again as a new player.", "OK", BSBackend.Restart);
                else Notice("Could Not Remove", AccountWrong(wrong), "OK", null);
            });
        }

        /// The account plays on another phone now.
        public void AccountMoved()
        {
            ShowBusy(false);
            Notice("Account Moved", "Your account was opened on another phone. This phone starts a new game.\nTo play it here again, use Restore Account.", "OK", BSBackend.Restart);
        }

        // ------------------------------------------------------------------ Something said or asked

        Text _noticeTitle, _noticeWords;
        Image _noticeArt;
        Button _noticeYes, _noticeNo;

        void BuildNotice(Transform root)
        {
            var card = TitledCard(root, "Notice", "", 820f, out _notice);
            _noticeTitle = card.Find("TitlePlate/Title").GetComponent<Text>();
            Fit(_noticeTitle, 64);
            Stretch(_noticeTitle.rectTransform, 90, 30, 90, 14);
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 420f));
            _noticeArt = MakeArt(info.transform, "Art", "Festival/icon_check", Color.white);
            _noticeWords = MakeTxt(info.transform, "Txt", "", 42, Navy, TextAnchor.MiddleCenter, false);
            _noticeYes = MakeBarBtn(card, "Yes", "btn_green_large", "OK", 56, null);
            _noticeNo = MakeBarBtn(card, "No", "btn_green_large", "Cancel", 56, null);
        }

        /// One button; or, with `no`, two, and then `yes` is the red one that cannot be undone.
        void Notice(string title, string words, string yes, Action onYes, string no = null, string artName = null)
        {
            _noticeTitle.text = title;
            _noticeWords.text = words;
            var art = artName != null ? Fest(artName) : null;
            _noticeArt.gameObject.SetActive(art != null);
            _noticeArt.sprite = art;
            Center(_noticeArt.rectTransform, new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(220f, 220f));
            Center(_noticeWords.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(art != null ? 120f : 0f, 0f), new Vector2(art != null ? 450f : 680f, 370f));
            _noticeWords.fontSize = art != null ? 36 : 42;
            _noticeYes.GetComponent<Image>().sprite = Fest(no != null ? "btn_red_large" : "btn_green_large");
            Center(_noticeYes.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(no != null ? -196f : 0f, 146f), new Vector2(no != null ? 374f : 560f, no != null ? 136f : 162f));
            Center(_noticeNo.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(196f, 146f), new Vector2(374f, 136f));
            _noticeNo.gameObject.SetActive(no != null);
            Dress(_noticeYes, yes, onYes);
            Dress(_noticeNo, no, null);
            BSAudioManager.Instance?.PlayUi("popupOpen");
            OpenCard(_notice);

            void Dress(Button b, string label, Action then)
            {
                b.GetComponentInChildren<Text>(true).text = label ?? "";
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() =>
                {
                    BSAudioManager.Instance?.PlayUi("tap");
                    CloseCard(_notice);
                    then?.Invoke();
                });
            }
        }
    }
}
