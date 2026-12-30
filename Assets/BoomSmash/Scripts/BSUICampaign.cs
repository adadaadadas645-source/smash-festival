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
        Text _campPrice;
        Image _campValueArt, _campTitleArt;
        RectTransform _campHolder;
        float _autoQuiet, _campTick, _campY;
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
            // The size at which the badge in the film is as large as its picture.
            if (own) AddBadgeFilm("CampaignBadge", "badge_campaign", 178.5f);
            _campBadge.SetActive(false);
            BuildCampaignCard(root);
        }

        // The card is one picture (deal_card: the tent, the frame, the chest on its stage and the empty boxes) made from the
        // user's own drawing of the screen (Design/Referans/welcome_deal.png). Everything that changes lies over it, at the place
        // it has in that drawing: DealAt takes the drawing's own pixels. The blue strip with the price is 50 taller than drawn.
        const float DealScale = 1.15f, DealLeft = 15f, DealTop = 190f, DealW = 820f, DealH = 1478f;

        static void DealAt(Graphic g, float x, float y, float w, float h)
        {
            g.raycastTarget = g.GetComponent<Button>() != null;
            Center(g.rectTransform, new Vector2(0f, 1f), new Vector2(x - DealLeft, DealTop - y) * DealScale, new Vector2(w, h) * DealScale);
        }

        /// Words at their place on the card, smaller when a language needs more room.
        Text DealTxt(Transform card, string name, string text, int size, Color colour, float x, float y, float w, float h, bool outline = true, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = MakeTxt(card, name, text, size, colour, align, outline);
            DealAt(t, x, y, w, h);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = size / 3;
            t.resizeTextMaxSize = size;
            return t;
        }

        void BuildCampaignCard(Transform root)
        {
            _campaign = MakeModal(root, "Campaign", DealW * DealScale, DealH * DealScale, out var card);
            var pic = card.GetComponent<Image>();
            pic.sprite = Fest("deal_card");
            pic.type = Image.Type.Simple;

            _campTitle = DealTxt(card, "Title", "", 88, Color.white, 425f, 399f, 490f, 76f);
            _campTitle.GetComponent<Outline>().effectDistance = new Vector2(4f, -4f);
            _campTitle.gameObject.AddComponent<BSArcText>().bend = 0.24f; // as the plate under it
            _campTitleArt = MakeArt(card, "TitleArt", "", Color.white);
            DealAt(_campTitleArt, 425f, 400f, 500f, 100f);

            _campValue = DealTxt(card, "Value", "", 88, Gold, 425f, 919f, 660f, 80f);
            _campValue.GetComponent<Outline>().effectDistance = new Vector2(4f, -4f);
            _campValueNote = DealTxt(card, "ValueNote", "than in the shop, same price", 42, Color.white, 425f, 977f, 640f, 46f);
            _campValueArt = MakeArt(card, "ValueArt", "", Color.white);
            DealAt(_campValueArt, 425f, 919f, 664f, 78f);
            DealTxt(card, "Limited", "LIMITED TIME", 46, Color.white, 425f, 1041f, 276f, 46f);

            // What is in the bundle: made anew each time the card opens.
            var holder = new GameObject("Things", typeof(RectTransform));
            holder.transform.SetParent(card, false);
            _campHolder = (RectTransform)holder.transform;
            Stretch(_campHolder);

            var buy = MakeBarBtn(card, "Buy", "btn_green_large", "", 64, () =>
            {
                var pack = BSCampaign.Current;
                if (pack != null) Buy(pack);
                else CampaignBought(); // its clock ran out under the finger
            });
            DealAt(buy.GetComponent<Image>(), 425f, 1436f, 430f, 128f);
            _campPrice = MakeTxt(buy.transform, "Price", "", 82, Color.white);
            SharpLabel(_campPrice, new Vector2(420f, 114f), Vector2.zero);

            var clock = MakeClock(card);
            DealAt(clock, 277f, 1571f, 68f, 68f);
            _campLeft = DealTxt(card, "Left", "", 40, Navy, 451f, 1571f, 250f, 50f, false);

            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_campaign));
            DealAt(close.GetComponent<Image>(), 784f, 413f, 104f, 104f);
        }

        /// The coins at the left and a tile for each other thing, however many the bundle has.
        void FillCampaign(BSStore.Pack pack)
        {
            for (int i = _campHolder.childCount - 1; i >= 0; i--)
            {
                var old = _campHolder.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            DealAt(MakeArt(_campHolder, "Coins", "Festival/" + pack.Pile, Color.white), 240f, 1197f, 258f, 156f);
            foreach (var (x, y, size) in new[] { (130f, 1152f, 46f), (153f, 1136f, 18f), (326f, 1136f, 24f), (356f, 1165f, 44f) })
                DealAt(MakeArt(_campHolder, "Sparkle", "Festival/jump_sparkle", Color.white), x, y, size, size);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (pack.Bonus <= 0) DealPill(238f, 1307f, 221f, 66f, pack.Coins.ToString(inv), 54);
            else
            {
                // The shelf's number struck out beside the offer's.
                DealPill(238f, 1307f, 244f, 66f, "", 54);
                Struck(DealTxt(_campHolder, "Was", pack.ShelfCoins.ToString(inv), 36, WasGrey, 176f, 1308f, 84f, 44f, false));
                DealTxt(_campHolder, "Now", pack.Coins.ToString(inv), 54, Navy, 284f, 1307f, 122f, 62f, false);
            }

            var things = new System.Collections.Generic.List<(string icon, string label)>();
            if (pack.LifeMinutes > 0) things.Add(("icon_heart_infinite", pack.LifeMinutes / 60 + "h"));
            foreach (BSPower p in System.Enum.GetValues(typeof(BSPower)))
                if (pack.Of(p) > 0) things.Add((BSPowers.Of(p).Icon, "x" + pack.Of(p)));

            // Up to two stand side by side as in the drawing; more go in two rows.
            const float left = 394f, top = 1124f, wide = 353f, high = 217f, gap = 11f;
            int rows = things.Count > 2 ? 2 : 1, first = (things.Count + rows - 1) / rows;
            for (int i = 0; i < things.Count; i++)
            {
                int row = i < first ? 0 : 1, n = row == 0 ? first : things.Count - first, k = row == 0 ? i : i - first;
                float w = Mathf.Min(171f, (wide - gap * (n - 1)) / n), h = (high - gap * (rows - 1)) / rows;
                float x = left + wide * 0.5f + (k - (n - 1) * 0.5f) * (w + gap), y = top + h * 0.5f + row * (h + gap);
                var tile = MakePanel(_campHolder, "Tile", Fest("deal_tile"), Color.white);
                tile.pixelsPerUnitMultiplier = rows == 1 ? 1.5f : 2.5f;
                DealAt(tile, x, y, w, h);
                bool big = rows == 1;
                float icon = big ? 138f : 62f;
                DealAt(MakeArt(_campHolder, "Icon", "Festival/" + things[i].icon, Color.white), x, big ? 1204f : y - 16f, icon, icon);
                if (big) DealPill(x, 1304f, 136f, 60f, things[i].label, 48);
                else DealPill(x, y + 32f, w * 0.78f, 34f, things[i].label, 30);
            }
        }

        static readonly Color WasGrey = new Color(0.45f, 0.42f, 0.45f);

        /// A red line through a number that no longer holds, as wide as the number.
        void Struck(Text was)
        {
            var line = MakePanel(was.transform, "Line", null, TagRed, false);
            line.raycastTarget = false;
            float w = Mathf.Min(was.preferredWidth, was.rectTransform.rect.width) + 10f;
            Center(line.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, 5f));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
        }

        void DealPill(float x, float y, float w, float h, string text, int size)
        {
            DealAt(MakeBar(_campHolder, "Pill", "deal_pill"), x, y, w, h);
            DealTxt(_campHolder, "Txt", text, size, Navy, x, y, w - h * 0.5f, h, false);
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
            // The name, too, is a picture bent as its plate is, one for each name there is.
            string title = BSCampaign.Title(pack);
            var name = BSLoc.Active ? null : Fest("deal_title_" + title.ToLowerInvariant().Replace(' ', '_'));
            _campTitleArt.sprite = name;
            _campTitleArt.enabled = name != null;
            _campTitle.text = name != null ? "" : title;
            // The golden words are a picture (one for each bonus there is); in another language, or without the picture, plain words.
            var art = BSLoc.Active ? null : Fest("deal_value_" + pack.Bonus);
            _campValueArt.sprite = art;
            _campValueArt.enabled = art != null;
            _campValue.text = art != null ? "" : pack.Bonus > 0 ? string.Format("+{0}% MORE COINS", pack.Bonus) : "Only for a short time!";
            _campValueNote.gameObject.SetActive(pack.Bonus > 0);
            FillCampaign(pack);
            _campPrice.text = pack.Tag;
            _campLeft.text = Clock(BSCampaign.Left);
            BSPerf.Log($"CAMPAIGN card {pack.Deal} {(byItself ? "by itself" : "tapped")}");
            OpenCard(_campaign);
        }

        /// Bought: its card closes and the badge goes.
        void CampaignBought()
        {
            if (_campaign != null && _campaign.activeSelf) CloseCard(_campaign);
            RefreshCampaign();
        }

        /// The badge under Remove Ads, or in its place once that is bought, with its clock; nothing is written over its picture.
        void RefreshCampaign()
        {
            if (_campBadge == null) return;
            var pack = BSCampaign.Current;
            bool on = pack != null;
            bool came = on && !_campBadge.activeSelf;
            if (_campBadge.activeSelf != on) _campBadge.SetActive(on);
            if (_campaign.activeSelf && !on) CloseCard(_campaign);
            if (!on) return;
            // Remove Ads bought: the deal moves up into its place (TickCampaign slides it there).
            _campY = _noAdsBadge == null || !_noAdsBadge.activeSelf ? -330f : _menuRoot.transform.Find("AllLevels") != null ? -770f : -550f;
            if (came) ((RectTransform)_campBadge.transform).anchoredPosition = new Vector2(-22f, _campY);
            string left = Clock(BSCampaign.Left);
            _campBadgeTxt.text = left;
            if (_campaign.activeSelf) _campLeft.text = left;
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
            var badge = (RectTransform)_campBadge.transform;
            badge.anchoredPosition = new Vector2(-22f, Mathf.MoveTowards(badge.anchoredPosition.y, _campY, 700f * dt));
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
