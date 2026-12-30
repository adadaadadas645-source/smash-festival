using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// What stands on the shop's shelves: gifts for a video, packs, powers for coins, coin packs.
    public partial class BSUIController
    {
        RectTransform _shopContent;

        void FillShop()
        {
            if (_shopContent == null || BSGameManager.Instance == null) return;
            for (int i = _shopContent.childCount - 1; i >= 0; i--)
            {
                var old = _shopContent.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            float y = 16f;
            if (BSAds.ShopVideos)
            {
                y = AddRibbon(_shopContent, 36f, "ui_ribbon_gold", "Free Gifts");
                int left = BSAds.MysteryPerDay - BSAds.Watched("mystery");
                y = AddGift(y, "balloon_chest", "Mystery Gift", left > 0 ? $"{left} left today" : "Come back tomorrow!", left > 0, OpenMystery);
                foreach (var p in BSAds.TodaysPowers())
                {
                    var info = BSPowers.Of(p);
                    int seen = BSAds.Watched(info.Key);
                    bool done = seen >= BSAds.VideosForPower;
                    y = AddGift(y, info.Icon, $"{info.Name} x{BSAds.PowerGift}", done ? "Come back tomorrow!" : $"Videos: {seen}/{BSAds.VideosForPower}", !done, () => VideoForPower(p));
                }
            }

            // The campaign running now on its own shelf at the top; the Starter Pack it is sold as stays among the bundles as it always is.
            var deal = BSCampaign.Current;
            if (deal != null)
            {
                y = AddRibbon(_shopContent, y + 20f, "ui_ribbon_gold", "Limited Time");
                y = AddPack(_shopContent, y, deal);
                var card = _shopContent.GetChild(_shopContent.childCount - 1);
                card.Find("Title").GetComponent<Text>().text = BSCampaign.Title(deal);
                if (deal.Bonus > 0)
                {
                    // Its usual number of coins struck out beside the offer's.
                    var now = card.Find("Amount").GetComponent<Text>();
                    Center(now.rectTransform, new Vector2(0f, 1f), new Vector2(304f, -274f), new Vector2(220f, 70f));
                    var was = MakeTxt(card, "Was", deal.ShelfCoins.ToString(System.Globalization.CultureInfo.InvariantCulture), 40, WasGrey, TextAnchor.MiddleCenter, false);
                    Center(was.rectTransform, new Vector2(0f, 1f), new Vector2(128f, -276f), new Vector2(130f, 60f));
                    Struck(was);
                }
                _shopDeal = true;
            }
            else _shopDeal = false;

            // A shelf's ribbon only over something on it.
            bool anyPack = false;
            foreach (var pack in BSStore.Packs) anyPack |= pack.OnShow;
            if (anyPack) y = AddRibbon(_shopContent, y + 20f, "ui_ribbon_blue", "Bundles");
            // Value anchors: the bundle that gives the most for its money, and the server's most popular ones.
            BSStore.Pack best = null;
            int bestMore = 0;
            foreach (var pack in BSStore.Packs)
            {
                if (!pack.OnShow) continue;
                int more = BSStore.MoreValue(pack);
                if (more > bestMore) { best = pack; bestMore = more; }
            }
            bool firstPack = true;
            foreach (var pack in BSStore.Packs)
            {
                if (!pack.OnShow) continue;
                // Room for the badge between the shelf's ribbon and its first bundle.
                if (firstPack && (pack == best || BSStore.Popular(pack))) y += 60f;
                firstPack = false;
                y = AddPack(_shopContent, y, pack);
                var card = _shopContent.GetChild(_shopContent.childCount - 1);
                if (pack == best) Badge(card, "tag_best_value", 1f, "BEST VALUE", TagGreen);
                else if (BSStore.Popular(pack)) Badge(card, "tag_most_popular", 1f, "MOST POPULAR", TagOrange);
            }

            bool anyPower = false;
            foreach (BSPower p in Enum.GetValues(typeof(BSPower))) anyPower |= BSPowers.Open(p);
            if (anyPower) y = AddRibbon(_shopContent, y + 20f, "ui_ribbon_blue", "Powers");
            foreach (BSPower p in Enum.GetValues(typeof(BSPower)))
            {
                var info = BSPowers.Of(p);
                // One that is not opened yet is not for sale.
                if (BSPowers.Open(p)) y = AddRow(_shopContent, y, info.Icon, "x" + info.Pack, info.Price.ToString(System.Globalization.CultureInfo.InvariantCulture), () => PowerFromShelf(p), true);
            }

            y = AddRibbon(_shopContent, y + (anyPack || anyPower || BSAds.ShopVideos ? 30f : 20f), "ui_ribbon_gold", "Coin Packs");
            BSStore.Pack mostCoins = null;
            int mostBonus = 0;
            foreach (var pack in BSStore.CoinPacks)
            {
                int bonus = BSStore.CoinBonus(pack);
                if (bonus > mostBonus) { mostCoins = pack; mostBonus = bonus; }
            }
            foreach (var pack in BSStore.CoinPacks)
            {
                y = AddRow(_shopContent, y, pack.Pile, pack.Title, pack.Tag, () => Buy(pack));
                var row = _shopContent.GetChild(_shopContent.childCount - 1);
                if (pack == mostCoins) Badge(row, "tag_best_value", 0.56f, "BEST VALUE", TagGreen);
                else if (BSStore.Popular(pack)) Badge(row, "tag_most_popular", 0.56f, "MOST POPULAR", TagOrange);
            }
            _shopContent.sizeDelta = new Vector2(0f, y + 70f);

            foreach (var b in _shopContent.GetComponentsInChildren<Button>())
                if (b.GetComponent<BSPress>() == null) b.gameObject.AddComponent<BSPress>();
        }

        // ---------------------------------------------------------------- shelves

        bool _shopDeal; // a deal lies on the Limited Time shelf
        int _ballsComing; // offers bought under "Continue?" whose five balls are still on their way

        /// A bundle card's tag, over its top edge at the left.
        void ShelfTag(Transform card, string text, Color colour) => AddTag(card, text, colour, new Vector2(0f, 1f), new Vector2(200f, 4f), 300f, 34);

        /// The golden badge with its words on it (Design/Referans/magaza_rozetleri.png), over the top edge at the left and over
        /// the shelf above; `scale` is 1 on a bundle, less on a coin row. In another language the plain tag with its words.
        void Badge(Transform card, string art, float scale, string text, Color colour)
        {
            if (BSLoc.Active || Fest(art) == null)
            {
                if (scale < 1f) RowTag(card, text, colour);
                else ShelfTag(card, text, colour);
                return;
            }
            bool popular = art == "tag_most_popular"; // a little larger, for its crown and its longer words
            var pic = MakeArt(card, "Badge", "Festival/" + art, Color.white);
            pic.raycastTarget = false;
            Center(pic.rectTransform, new Vector2(0f, 1f), new Vector2(popular ? 239f : 231f, popular ? 15f : 9f) * scale, (popular ? new Vector2(488f, 191f) : new Vector2(466f, 184f)) * scale);
        }

        /// A coin row's tag, over its top edge at the left.
        void RowTag(Transform row, string text, Color colour) => AddTag(row, text, colour, new Vector2(0f, 1f), new Vector2(176f, 2f), 260f, 28);

        /// The deal's shelf goes when its time is up, while the shop is open.
        void TickShopDeal()
        {
            if (_shopDeal && _shopPopup.activeInHierarchy && BSCampaign.Current == null && _coinsOnWay == 0) FillShop();
        }

        float AddGift(float y, string icon, string title, string note, bool open, UnityEngine.Events.UnityAction watch)
        {
            const float w = 930f, h = 178f;
            var row = MakeBar(_shopContent, title, "ui_coin_row");
            Place(row.rectTransform, TopMid, new Vector2(0f, -y), new Vector2(w, h));
            var left = new Vector2(0f, 0.5f);
            var ic = MakeArt(row.transform, "Icon", "Festival/" + icon, Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, left, new Vector2(114f, 6f), new Vector2(156f, 144f));
            var name = MakeTxt(row.transform, "Title", title, 42, Navy, TextAnchor.MiddleLeft, false);
            Center(name.rectTransform, left, new Vector2(416f, 34f), new Vector2(420f, 60f));
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 28;
            name.resizeTextMaxSize = 42;
            var txt = MakeTxt(row.transform, "Note", note, 34, Brown, TextAnchor.MiddleLeft, false);
            Center(txt.rectTransform, left, new Vector2(416f, -26f), new Vector2(420f, 50f));
            if (open)
            {
                var btn = MakeBarBtn(row.transform, "Watch", "btn_purple_large", null, 0, watch);
                Center(btn.GetComponent<RectTransform>(), left, new Vector2(766f, 6f), new Vector2(268f, 112f));
                var v = MakeArt(btn.transform, "Video", "Festival/icon_video", Color.white);
                v.raycastTarget = false;
                Center(v.rectTransform, left, new Vector2(62f, 3f), new Vector2(70f, 70f));
                Stretch(MakeTxt(btn.transform, "Lbl", "Free", 46, Color.white).rectTransform, 96, 6, 22, 0);
            }
            else
            {
                var tick = MakeArt(row.transform, "Done", "Festival/icon_check", Color.white);
                tick.raycastTarget = false;
                Center(tick.rectTransform, left, new Vector2(766f, 6f), new Vector2(104f, 104f));
            }
            return y + h + 18f;
        }

        /// A pack's card: its coins at the left, the rest in small tiles beside them.
        float AddPack(Transform shelf, float y, BSStore.Pack pack)
        {
            var things = new List<(string icon, string label)>();
            if (pack.LifeMinutes > 0) things.Add(("icon_heart_infinite", pack.LifeMinutes / 60 + "h"));
            foreach (BSPower p in Enum.GetValues(typeof(BSPower)))
                if (pack.Of(p) > 0) things.Add((BSPowers.Of(p).Icon, "x" + pack.Of(p)));
            if (pack.Balls > 0) things.Add(("offer_plus5", "Balls"));

            string coins = pack.Coins.ToString(System.Globalization.CultureInfo.InvariantCulture);
            float next = AddBundle(shelf, y, pack.Pile, coins, null, null, pack.Title, pack.Tag, null, () => Buy(pack));
            var card = shelf.GetChild(shelf.childCount - 1);
            if (things.Count <= 2)
            {
                for (int i = 0; i < things.Count; i++) AddTile(card, things.Count == 1 ? 662f : 552f + 220f * i, things[i].icon, things[i].label);
                return next;
            }
            int top = things.Count <= 4 ? 2 : 3;
            for (int i = 0; i < things.Count; i++)
            {
                bool lower = i >= top;
                int n = lower ? things.Count - top : top, k = lower ? i - top : i;
                float w = n == 3 ? 142f : 206f;
                SmallTile(card, 662f + (k - (n - 1) * 0.5f) * (w + 10f), lower ? -232f : -108f, w, things[i].icon, things[i].label);
            }
            return next;
        }

        void SmallTile(Transform card, float x, float y, float w, string icon, string label)
        {
            var tile = MakePanel(card, "Tile", Fest("ui_reward_tile"), Color.white);
            tile.pixelsPerUnitMultiplier = 3f;
            tile.raycastTarget = false;
            Center(tile.rectTransform, new Vector2(0f, 1f), new Vector2(x, y), new Vector2(w, 118f));
            var ic = MakeArt(tile.transform, "Icon", "Festival/" + icon, Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(w > 150f ? -36f : -14f, 4f), new Vector2(94f, 94f));
            if (icon == "offer_plus5")
            {
                // The picture says it all.
                Center(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 94f));
                return;
            }
            var txt = MakeTxt(tile.transform, "Txt", label, 38, Color.white);
            Center(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(w > 150f ? 48f : 34f, w > 150f ? 0f : -34f), new Vector2(110f, 50f));
        }

        // ---------------------------------------------------------------- buying

        void Buy(BSStore.Pack pack)
        {
            BSCampaign.Buying(pack);
            BSStore.Charge(pack.Id, paid =>
            {
                if (!paid) { ShowBuyFailed(() => Buy(pack)); return; }
                BSCampaign.Paid(pack.Id);
                bool deal = BSCampaign.On(pack);
                BSStore.Give(pack);
                if (deal) { BSCampaign.Bought(pack); CampaignBought(); }
                BSAudioManager.Instance?.PlayUi("coinPile");
                Action play = null;
                if (pack.Balls > 0)
                {
                    // Paid for: until its coins are in the counter and the balls given, the card under it takes no tap
                    // (a cross or coins then would lose the level, or spend coins, before the five balls come).
                    _ballsComing++;
                    play = () =>
                    {
                        _ballsComing = Mathf.Max(0, _ballsComing - 1);
                        BSGameManager.Instance.Continue(pack.Balls);
                    };
                }
                else if (OnHome) play = () => StartCoroutine(GoodsRun(pack));
                ShowCoins(pack.Pile, pack.Id.StartsWith("coins") ? "+" + pack.Title : pack.Title + "!", pack.Coins, play);
                RefreshPowers();
                FillShop();
            });
        }

        /// The store has told its prices: what is open shows them.
        public void PricesKnown()
        {
            if (_coinsOnWay > 0) return;
            FillShop();
            if (_failPopup.activeSelf) FillOffers();
        }

        public void PurchaseOnItsWay() => ShowToast("Your purchase is on its way!");

        /// Paid for earlier and only now let through (or Remove Ads, given back after a new install): handed over with a word.
        public void PurchaseCame(string id)
        {
            if (id == BSStore.NoAdsId)
            {
                BSStore.GiveNoAds();
                _noAdsBadge.SetActive(false);
                if (_noAds.activeSelf) CloseCard(_noAds);
                return;
            }
            var pack = BSCampaign.Paid(id);
            if (pack == null) return;
            bool deal = BSCampaign.On(pack);
            BSStore.Give(pack);
            if (deal) { BSCampaign.Bought(pack); CampaignBought(); FillShop(); }
            if (_coinsOnWay == 0)
                foreach (var t in new[] { _shopCoinsTxt, _failCoinsTxt }) t.text = BSGameManager.Instance.Coins.ToString();
            RefreshPowers();
            BSAudioManager.Instance?.PlayUi("coinPile");
            ShowToast((id.StartsWith("coins") ? pack.Title + " Coins" : pack.Title) + " received!");
            // Its five balls, should the level still be waiting for them.
            if (pack.Balls > 0) BSGameManager.Instance.Continue(pack.Balls);
        }

        GameObject _busy;

        /// Over everything while the store and the server are at it, so that nothing else is touched.
        public void ShowBusy(bool on)
        {
            if (!on)
            {
                if (_busy != null) Destroy(_busy);
                _busy = null;
                return;
            }
            if (_busy != null) return;
            var dim = MakePanel(_giftLayer.transform.parent, "Busy", null, new Color(0f, 0.01f, 0.06f, 0.7f), false);
            Stretch(dim.rectTransform);
            _busy = dim.gameObject;
            var mid = new Vector2(0.5f, 0.54f);
            var coin = MakeArt(dim.transform, "Coin", "Festival/icon_coin", Color.white);
            Center(coin.rectTransform, mid, Vector2.zero, new Vector2(190f, 190f));
            Center(MakeTxt(dim.transform, "Txt", "One moment...", 62, Color.white).rectTransform, mid, new Vector2(0f, -180f), new Vector2(900f, 100f));
            StartCoroutine(BusyRun(coin.rectTransform));
        }

        IEnumerator BusyRun(RectTransform coin)
        {
            for (float t = 0f; coin != null; t += Time.unscaledDeltaTime)
            {
                coin.localScale = new Vector3(Mathf.Cos(t * 4f), 1f, 1f);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- a purchase that did not go through

        GameObject _buyFailed;
        Text _buyFailedTxt;
        Action _buyAgain;

        /// One window for the shop, the offers under "Continue?" and Remove Ads: nothing was taken, and Try Again.
        void BuildBuyFailed(Transform root)
        {
            var card = TitledCard(root, "BuyFailed", "Purchase Failed", 900f, out _buyFailed);
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 490f));
            if (Fest("purchase_failed") != null)
                Center(MakeArt(info.transform, "Art", "Festival/purchase_failed", Color.white).rectTransform, new Vector2(0.5f, 0.63f), Vector2.zero, new Vector2(400f, 312f));
            else
            {
                var coin = MakeArt(info.transform, "Coin", "Festival/icon_coin", new Color(0.72f, 0.72f, 0.76f));
                Center(coin.rectTransform, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(250f, 250f));
                Center(MakeArt(info.transform, "Cross", "Festival/icon_lost", Color.white).rectTransform, new Vector2(0.5f, 0.64f), new Vector2(92f, -78f), new Vector2(116f, 116f));
            }
            _buyFailedTxt = MakeTxt(info.transform, "Txt", "", 42, Navy, TextAnchor.MiddleCenter, false);
            Center(_buyFailedTxt.rectTransform, new Vector2(0.5f, 0.17f), Vector2.zero, new Vector2(700f, 120f));
            var again = MakeBarBtn(card, "Again", "btn_green_large", "Try Again", 58, () =>
            {
                CloseCard(_buyFailed);
                _buyAgain?.Invoke();
            });
            Center(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(640f, 172f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_buyFailed));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
        }

        void ShowBuyFailed(Action again)
        {
            _buyAgain = again;
            _buyFailedTxt.text = Application.internetReachability == NetworkReachability.NotReachable
                ? "No internet connection!\nYou were <color=#D9201A>not charged</color>."
                : "Something went wrong.\nYou were <color=#D9201A>not charged</color>.";
            BSAudioManager.Instance?.Play("fail", 0.8f);
            BSAudioManager.Instance?.Thud();
            OpenCard(_buyFailed);
        }

        void PowerFromShelf(BSPower p)
        {
            var info = BSPowers.Of(p);
            if (!BSGameManager.Instance.Spend(info.Price, "buy_" + info.Key)) { ShowToast("Not enough coins!"); return; }
            WonPower(p, info.Pack);
        }

        // ---------------------------------------------------------------- videos

        void VideoForPower(BSPower p) => WatchAd(() =>
        {
            BSAds.Watch(BSPowers.Of(p).Key);
            if (BSAds.Watched(BSPowers.Of(p).Key) == BSAds.VideosForPower) WonPower(p, BSAds.PowerGift);
            else ShowToast("One more video to go!");
            FillShop();
        });

        /// Coins, a power or half an hour of unlimited lives.
        void OpenMystery() => WatchAd(() =>
        {
            BSAds.Watch("mystery");
            float luck = UnityEngine.Random.value;
            if (luck < 0.40f)
            {
                int coins = UnityEngine.Random.Range(5, 16) * 10;
                BSGameManager.Instance.ClaimBonusCoins(coins, "video_mystery");
                ShowCoins("coins_small", "+" + coins, coins);
            }
            else if (luck < 0.85f)
            {
                var open = new List<BSPower>();
                foreach (BSPower p in Enum.GetValues(typeof(BSPower))) if (BSPowers.Open(p)) open.Add(p);
                WonPower(open[UnityEngine.Random.Range(0, open.Count)], 1);
            }
            else
            {
                BSGameManager.Instance.AddEndlessLives(30);
                ShowGift("icon_heart_infinite", "30 min");
            }
            FillShop();
        });

        void WatchForLife()
        {
            if (BSGameManager.Instance.Lives >= BSGameManager.MaxLives) { ShowToast("Your lives are already full!"); return; }
            WatchAd(() =>
            {
                BSGameManager.Instance.ClaimChest(0, 1, 0);
                CloseCard(_livesPopup);
                ShowGift("icon_heart", "+1");
            });
        }

        GameObject _adScreen;
        Text _adTxt;
        bool _adOn;

        void BuildAdScreen(Transform root)
        {
            var bg = MakePanel(root, "AdScreen", null, new Color(0.03f, 0.03f, 0.05f, 1f), false);
            Stretch(bg.rectTransform);
            _adScreen = bg.gameObject;
            Center(MakeArt(bg.transform, "Video", "Festival/icon_video", Color.white).rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(280f, 300f));
            Center(MakeTxt(bg.transform, "Title", "TEST AD", 96, Color.white).rectTransform, new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(900f, 130f));
            _adTxt = MakeTxt(bg.transform, "Txt", "", 48, new Color(0.8f, 0.8f, 0.85f));
            Center(_adTxt.rectTransform, new Vector2(0.5f, 0.37f), Vector2.zero, new Vector2(900f, 80f));
            _adScreen.SetActive(false);
        }

        /// A video the player asked for: `done` only once it was seen to its end.
        void WatchAd(Action done)
        {
            if (_adOn || BSAdNetwork.Busy) return;
            if (BSAds.Test) { ShowTestAd(true, done); return; }
            if (Application.internetReachability == NetworkReachability.NotReachable) { ShowToast("No internet connection!"); return; }
            if (!BSAds.Set.Ready) { ShowToast("No video right now. Try again later!"); return; }
            StartCoroutine(VideoRun(done));
        }

        /// One that is still loading is waited for a few seconds.
        IEnumerator VideoRun(Action done)
        {
            _adOn = true;
            if (!BSAdNetwork.Has(false))
            {
                ShowBusy(true);
                for (float t = 0f; t < 6f && !BSAdNetwork.Has(false); t += Time.unscaledDeltaTime) yield return null;
                ShowBusy(false);
            }
            _adOn = false;
            if (!BSAdNetwork.Has(false)) { ShowToast("No video right now. Try again later!"); yield break; }
            BSAdNetwork.Show(false, seen => { if (seen) done?.Invoke(); });
        }

        /// Editor and simulator only.
        public void ShowTestAd(bool gift, Action done)
        {
            if (!_adOn) StartCoroutine(TestAd(gift, done));
        }

        IEnumerator TestAd(bool gift, Action done)
        {
            _adOn = true;
            ShowNow(_adScreen);
            for (int s = 3; s > 0; s--)
            {
                _adTxt.text = (gift ? "Your gift in " : "Closes in ") + s;
                yield return new WaitForSecondsRealtime(1f);
            }
            HideNow(_adScreen);
            _adOn = false;
            done?.Invoke();
        }
    }
}
