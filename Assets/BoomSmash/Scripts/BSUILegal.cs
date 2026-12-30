using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// "Terms & Privacy": both documents on one page (Resources/Legal), and the card of the very first start, which asks
    /// to accept them before anything is played or sent to the server.
    public partial class BSUIController
    {
        const string TermsKey = "bs_terms_accepted";

        GameObject _legal, _consent;
        RectTransform _legalText, _legalPanel;
        GameObject _privacyChoices;
        readonly Button[] _legalTabs = new Button[2];
        string _legalShown;

        public static bool TermsAccepted => PlayerPrefs.GetInt(TermsKey, 0) == 1;

        // ------------------------------------------------------------------ The first start

        /// No X: the game begins once it is accepted.
        void BuildConsent(Transform root)
        {
            var card = TitledCard(root, "Consent", "Welcome!", 1130f, out _consent);
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(770f, 720f));
            var art = MakeArt(info.transform, "Art", "Festival/" + (Fest("consent_scroll") != null ? "consent_scroll" : "logo_festival"), Color.white);
            art.raycastTarget = false;
            Center(art.rectTransform, TopMid, new Vector2(0f, -184f), new Vector2(440f, 300f));
            var words = MakeTxt(info.transform, "Txt", "Before you play, please read and accept our Terms of Use and Privacy Policy.", 42, Navy, TextAnchor.MiddleCenter, false);
            Center(words.rectTransform, TopMid, new Vector2(0f, -432f), new Vector2(670f, 170f));
            for (int i = 0; i < 2; i++)
            {
                string kind = i == 0 ? "terms" : "privacy";
                var b = MakeDrawnBtn(info.transform, kind, "btn_" + kind, "btn_blue_large", i == 0 ? "Terms" : "Privacy", 42, () => OpenLegal(kind));
                Center(b.GetComponent<RectTransform>(), TopMid, new Vector2((i - 0.5f) * 352f, -606f), new Vector2(336f, 122f));
            }
            var go = MakeBarBtn(card, "Accept", "btn_green_large", "Accept & Play", 60, () =>
            {
                PlayerPrefs.SetInt(TermsKey, 1);
                PlayerPrefs.Save();
                CloseCard(_consent);
                BSBackend.Begin();
            });
            Center(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(640f, 172f));
        }

        // ------------------------------------------------------------------ The documents

        void BuildLegal(Transform root)
        {
            _legal = MakePage(root, "LegalPage");
            var page = _legal.transform;
            var title = MakeHeader(page, "Terms & Privacy", () => ClosePage(_legal)).transform.Find("Title").GetComponent<Text>();
            Fit(title, 76);
            for (int i = 0; i < 2; i++)
            {
                string kind = i == 0 ? "terms" : "privacy";
                _legalTabs[i] = MakeDrawnBtn(page, kind, "btn_" + kind, "btn_blue_large", i == 0 ? "Terms" : "Privacy", 44, () => ShowLegal(kind));
                Center(_legalTabs[i].GetComponent<RectTransform>(), TopMid, new Vector2((i - 0.5f) * 452f, -396f), new Vector2(436f, 132f));
            }
            var panel = MakePanel(page, "Panel", Fest("ui_offer_panel"), Color.white);
            _legalPanel = panel.rectTransform;
            Stretch(_legalPanel, 26f, 60f, 26f, 480f);
            // Where Google's consent form applies (BSConsent): the form again.
            var choices = MakeBarBtn(page, "PrivacyChoices", "btn_blue_large", "Privacy Choices", 48, BSConsent.Choices);
            Center(choices.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(560f, 140f));
            _privacyChoices = choices.gameObject;
            _privacyChoices.SetActive(false);
            var view = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            view.transform.SetParent(panel.transform, false);
            view.GetComponent<Image>().color = Color.clear;
            Stretch((RectTransform)view.transform, 60f, 46f, 60f, 46f);
            _legalText = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            _legalText.SetParent(view.transform, false);
            _legalText.anchorMin = new Vector2(0f, 1f);
            _legalText.anchorMax = Vector2.one;
            _legalText.pivot = new Vector2(0.5f, 1f);
            var scroll = view.GetComponent<ScrollRect>();
            scroll.content = _legalText;
            scroll.viewport = (RectTransform)view.transform;
            scroll.horizontal = false;
            _legal.SetActive(false);
        }

        void OpenLegal(string kind)
        {
            bool choices = BSConsent.ChoicesShown;
            _privacyChoices.SetActive(choices);
            Stretch(_legalPanel, 26f, choices ? 224f : 60f, 26f, 480f);
            OpenPage(_legal);
            ShowLegal(kind);
        }

        /// Headings are the lines that begin with "# "; what is under one stands together.
        void ShowLegal(string kind)
        {
            for (int i = 0; i < 2; i++) _legalTabs[i].GetComponent<Image>().color = i == 0 == (kind == "terms") ? Color.white : new Color(0.55f, 0.60f, 0.72f);
            _legalText.anchoredPosition = Vector2.zero;
            if (_legalShown == kind) return;
            _legalShown = kind;
            foreach (Transform t in _legalText) Destroy(t.gameObject);
            float width = ((RectTransform)_legal.transform).rect.width - 2f * (26f + 60f), y = 6f;
            var doc = Resources.Load<TextAsset>("Legal/" + kind);
            foreach (var part in ("\n" + doc.text.Replace("\r", "").Trim()).Split(new[] { "\n# " }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int line = part.IndexOf('\n');
                Write(part.Substring(0, line), 38, RankNavy, FontStyle.Bold, 10f);
                Write(part.Substring(line + 1).Trim(), 31, new Color(0.16f, 0.20f, 0.34f), FontStyle.Normal, 38f);
            }
            _legalText.sizeDelta = new Vector2(0f, y);

            void Write(string text, int size, Color color, FontStyle style, float after)
            {
                var t = MakeTxt(_legalText, "Part", text, size, color, TextAnchor.UpperLeft, false);
                t.fontStyle = style;
                t.supportRichText = false;
                t.lineSpacing = 1.08f;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(width, 100f));
                float high = Mathf.Ceil(t.preferredHeight);
                t.rectTransform.sizeDelta = new Vector2(width, high);
                y += high + after;
            }
        }
    }
}
