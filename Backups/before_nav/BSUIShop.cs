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

            float y = AddRibbon(_shopContent, 36f, "ui_ribbon_gold", "Free Gifts");
            int left = BSAds.MysteryPerDay - BSAds.Watched("mystery");
            y = AddGift(y, "balloon_chest", "Mystery Gift", left > 0 ? $"{left} left today" : "Come back tomorrow!", left > 0, OpenMystery);
            foreach (var p in BSAds.TodaysPowers())
            {
                var info = BSPowers.Of(p);
                int seen = BSAds.Watched(info.Key);
                bool done = seen >= BSAds.VideosForPower;
                y = AddGift(y, info.Icon, $"{info.Name} x{BSAds.PowerGift}", done ? "Come back tomorrow!" : $"Videos: {seen}/{BSAds.VideosForPower}", !done, () => VideoForPower(p));
            }

            y = AddRibbon(_shopContent, y + 20f, "ui_ribbon_blue", "Bundles");
            foreach (var pack in BSStore.Packs) if (pack.OnShow) y = AddPack(_shopContent, y, pack);

            y = AddRibbon(_shopContent, y + 20f, "ui_ribbon_blue", "Powers");
            foreach (BSPower p in Enum.GetValues(typeof(BSPower)))
            {
                var info = BSPowers.Of(p);
                // One that is not opened yet is not for sale.
                if (BSPowers.Open(p)) y = AddRow(_shopContent, y, info.Icon, "x" + info.Pack, info.Price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), () => PowerFromShelf(p), true);
            }

            y = AddRibbon(_shopContent, y + 30f, "ui_ribbon_gold", "Coin Packs");
            foreach (var pack in BSStore.CoinPacks) y = AddRow(_shopContent, y, pack.Pile, pack.Title, pack.Price, () => Buy(pack));
            _shopContent.sizeDelta = new Vector2(0f, y + 70f);

            foreach (var b in _shopContent.GetComponentsInChildren<Button>())
                if (b.GetComponent<BSPress>() == null) b.gameObject.AddComponent<BSPress>();
        }

        // ---------------------------------------------------------------- shelves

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

            string coins = pack.Coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            float next = AddBundle(shelf, y, pack.Pile, coins, null, null, pack.Title, pack.Price, null, () => Buy(pack));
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
            if (!BSStore.Test) { ShowToast("Purchases are coming soon!"); return; }
            BSStore.Give(pack);
            BSAudioManager.Instance?.PlayUi("coinPile");
            ShowGift(pack.Pile, pack.Coins > 0 && pack.Id.StartsWith("coins") ? "+" + pack.Title : pack.Title + "!");
            RefreshPowers();
            FillShop();
        }

        void PowerFromShelf(BSPower p)
        {
            var info = BSPowers.Of(p);
            if (!BSGameManager.Instance.Spend(info.Price)) { ShowToast("Not enough coins!"); return; }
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
                BSGameManager.Instance.ClaimBonusCoins(coins);
                ShowGift("coins_small", "+" + coins);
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

        void WatchAd(Action done)
        {
            if (_adOn) return;
            if (!BSAds.Test) { ShowToast("No video right now. Try again later!"); return; }
            StartCoroutine(TestAd(done));
        }

        IEnumerator TestAd(Action done)
        {
            _adOn = true;
            ShowNow(_adScreen);
            for (int s = 3; s > 0; s--)
            {
                _adTxt.text = $"Your gift in {s}";
                yield return new WaitForSecondsRealtime(1f);
            }
            HideNow(_adScreen);
            _adOn = false;
            done?.Invoke();
        }
    }
}
