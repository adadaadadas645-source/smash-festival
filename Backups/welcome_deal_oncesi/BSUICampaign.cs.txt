using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The campaign's badge on the home page (BSCampaign says which bundle and until when), its card, the small tags the shop's
    /// shelves and the offers under "Continue?" wear ("Best Value", "Most Popular", "Limited", "Recommended"), and the cards
    /// that open by themselves on the home page: "Tired of Ads?" (the Remove Ads card after the day's second ad) and a new
    /// campaign. Those come only in a calm moment: the home page free and quiet for a while (no race climbing, no balloon or
    /// Duck Race or Jump Race showing anything, no coins flying, no other card on its way, no update waiting), at most one of
    /// them each time the player comes back to the home page, and never over a level.
    public partial class BSUIController
    {
        const float AutoQuiet = 2.5f;   // after the Update card's own wait (2 s), so that it always goes first
        static readonly Color TagRed = new Color(0.90f, 0.16f, 0.20f), TagGreen = new Color(0.20f, 0.68f, 0.16f),
            TagOrange = new Color(1f, 0.55f, 0.08f), TagPurple = new Color(0.55f, 0.22f, 0.86f), Gold = new Color(1f, 0.84f, 0.24f);

        GameObject _campaign, _campBadge;
        Text _campBadgeTxt, _campTitle, _campValue, _campValueNote, _campLeft;
        RectTransform _campHolder;
        GameObject _campMore;
        float _autoQuiet, _campTick;
        bool _homeTold, _autoDone;

        void BuildCampaign(Transform root)
        {
            // The badge: its own picture when there is one, else the balloon's chest with a glow behind it.
            bool own = Fest("badge_campaign") != null;
            MakeEventMedallion(_menuRoot.transform, "CampaignBadge", own ? "badge_campaign" : "balloon_chest", "", new Vector2(1f, 1f), new Vector2(-22f, -550f), () => OpenCampaign(false));
            _campBadge = _menuRoot.transform.Find("CampaignBadge").gameObject;
            var art = _campBadge.transform.Find("Art");
            if (!own)
            {
                var glow = MakeArt(_campBadge.transform, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.45f, 0.9f));
                glow.raycastTarget = false;
                Place(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 18f), new Vector2(200f, 200f));
                glow.transform.SetAsFirstSibling();
            }
            _campBadgeTxt = _campBadge.transform.Find("Pill/Txt").GetComponent<Text>();
            _campMore = AddTag(art, "DEAL", TagRed, new Vector2(1f, 1f), new Vector2(-4f, -10f), 104f, 30).gameObject;
            _campBadge.SetActive(false);

            // The card.
            var card = TitledCard(root, "Campaign", "Special Deal", 1250f, out _campaign);
            _campTitle = card.Find("TitlePlate/Title").GetComponent<Text>();
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_campaign));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            _campValue = MakeTxt(card, "Value", "", 60, Gold);
            Center(_campValue.rectTransform, TopMid, new Vector2(0f, -176f), new Vector2(820f, 80f));
            _campValueNote = MakeTxt(card, "ValueNote", "than coins for the same price", 32, Color.white);
            Center(_campValueNote.rectTransform, TopMid, new Vector2(0f, -236f), new Vector2(820f, 46f));
            AddTag(card, "LIMITED TIME", TagRed, TopMid, new Vector2(0f, -300f), 320f, 40);

            // The bundle as the shop shows it, a little smaller to fit.
            var holder = new GameObject("Pack", typeof(RectTransform));
            holder.transform.SetParent(card, false);
            _campHolder = (RectTransform)holder.transform;
            Place(_campHolder, TopMid, new Vector2(0f, -350f), new Vector2(930f, 482f));
            _campHolder.localScale = Vector3.one * 0.88f;

            var timer = MakeBar(card, "Timer", "ui_timer");
            timer.raycastTarget = false;
            Center(timer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(460f, 84f));
            var clock = MakeClock(timer.transform);
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(72f, 72f));
            _campLeft = MakeTxt(timer.transform, "Left", "", 38, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_campLeft.rectTransform, 80, 0, 14, 0);
        }

        /// A tag: a ribbon picture of its colour when one is made (tag_red, tag_green, tag_orange, tag_purple: no words on
        /// them, so the words stay in the player's language), else a coloured pill; white words over it.
        RectTransform AddTag(Transform parent, string text, Color colour, Vector2 anchor, Vector2 pos, float width, int size)
        {
            string art = colour == TagGreen ? "tag_green" : colour == TagOrange ? "tag_orange" : colour == TagPurple ? "tag_purple" : "tag_red";
            var pic = Fest(art);
            float h = size * 1.7f;
            var tag = pic != null ? MakeArt(parent, "Tag", "Festival/" + art, Color.white, false) : MakePanel(parent, "Tag", _pillSprite, colour);
            tag.raycastTarget = false;
            Center(tag.rectTransform, anchor, pos, new Vector2(width, h));
            var txt = MakeTxt(tag.transform, "Txt", text, size, Color.white);
            Stretch(txt.rectTransform, 14, 2, 14, 0);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(12, size / 2);
            txt.resizeTextMaxSize = size;
            return tag.rectTransform;
        }

        static string Clock(System.TimeSpan left) => left.TotalHours >= 24
            ? BSRankData.Short(left)
            : $"{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";

        void OpenCampaign(bool byItself)
        {
            var pack = BSCampaign.Current;
            if (pack == null) { RefreshCampaign(); return; }
            BSCampaign.Seen();
            _campTitle.text = BSCampaign.Title(pack);
            int more = BSStore.MoreValue(pack);
            _campValue.text = more > 0 ? string.Format("+{0}% MORE VALUE", more) : "Only for a short time!";
            _campValueNote.gameObject.SetActive(more > 0);
            for (int i = _campHolder.childCount - 1; i >= 0; i--)
            {
                var old = _campHolder.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            AddPack(_campHolder, 0f, pack);
            var shown = (RectTransform)_campHolder.GetChild(_campHolder.childCount - 1);
            Center(shown, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(930f, 482f));
            foreach (var b in _campHolder.GetComponentsInChildren<Button>())
                if (b.GetComponent<BSPress>() == null) b.gameObject.AddComponent<BSPress>();
            _campLeft.text = Clock(BSCampaign.Left);
            BSPerf.Log($"CAMPAIGN card {pack.Id} {(byItself ? "by itself" : "tapped")}");
            OpenCard(_campaign);
        }

        /// Bought: its card closes and the badge goes.
        void CampaignBought()
        {
            if (_campaign != null && _campaign.activeSelf) CloseCard(_campaign);
            RefreshCampaign();
        }

        /// The badge where the right-hand column has room (under Remove Ads, while that is there), with its clock.
        void RefreshCampaign()
        {
            if (_campBadge == null) return;
            var pack = BSCampaign.Current;
            bool on = pack != null;
            if (_campBadge.activeSelf != on) _campBadge.SetActive(on);
            if (_campaign.activeSelf && !on) CloseCard(_campaign);
            if (!on) return;
            int slot = (_noAdsBadge != null && _noAdsBadge.activeSelf ? 1 : 0) + (_menuRoot.transform.Find("AllLevels") != null ? 1 : 0);
            ((RectTransform)_campBadge.transform).anchoredPosition = new Vector2(-22f, -330f - 220f * slot);
            string left = Clock(BSCampaign.Left);
            _campBadgeTxt.text = left;
            if (_campaign.activeSelf) _campLeft.text = left;
            int more = BSStore.MoreValue(pack);
            var moreTxt = _campMore.GetComponentInChildren<Text>();
            if (moreTxt != null) moreTxt.text = more > 0 ? "+" + more + "%" : "DEAL";
        }

        void TickCampaign()
        {
            if (_campBadge == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _campTick -= dt;
            bool second = _campTick <= 0f;
            if (second)
            {
                _campTick = 0.25f;
                TickShopDeal();
            }
            if (!_menuRoot.activeInHierarchy)
            {
                // Away from the home page (a level): the next time it comes, it is a new visit.
                _homeTold = _autoDone = false;
                _autoQuiet = 0f;
                return;
            }
            if (!_homeTold && _splash == null)
            {
                _homeTold = true;
                BSCampaign.Home();
                RefreshCampaign();
            }
            if (second) RefreshCampaign();
            TickAutoCards(dt);
        }

        /// "Tired of Ads?" or a new campaign, by themselves, in a calm moment only.
        void TickAutoCards(float dt)
        {
            bool due = BSAds.NoAdsAskDue || BSCampaign.Unseen;
            if (_autoDone || !due) { _autoQuiet = 0f; return; }
            bool calm = HomeIsFree() && (_showWall == null || !_showWall.activeSelf) && HomeQuiet() && !BSAppUpdate.Due
                        && _coinsOnWay == 0 && !BSAdNetwork.Busy && !_adOn && (_busy == null);
            _autoQuiet = calm ? _autoQuiet + dt : 0f;
            if (_autoQuiet < AutoQuiet) return;
            _autoQuiet = 0f;
            _autoDone = true;
            if (BSAds.NoAdsAskDue) AskNoAds();
            else OpenCampaign(true);
        }

        void AskNoAds()
        {
            BSAds.NoAdsAsked();
            BSPerf.Log($"NOADS asked by itself after {BSAds.SeenToday} ads today");
            OpenNoAds("Tired of Ads?");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// For a test (BoomSmash > Campaign): a campaign starts now and its card opens.
        public void TestCampaign()
        {
            BSCampaign.TestStart();
            RefreshCampaign();
            if (BSCampaign.Current != null) OpenCampaign(false);
            else ShowToast("No campaign: level 10 or more is needed.");
        }

        /// For a test: the Remove Ads card as it opens by itself.
        public void TestNoAdsAsk() => OpenNoAds("Tired of Ads?");
#endif
    }
}
