using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace BoomSmash
{
    /// Purchases on Google Play and the App Store. What is paid for is handed over only once our server has checked it
    /// (POST /purchases/verify, on iPhone /purchases/ios/verify), and only then is it confirmed to the store. With no answer (offline, the server asleep) it
    /// stays open: it is asked about again every minute and at the next launch, so nothing paid for is lost.
    public class BSPurchases : MonoBehaviour, IDetailedStoreListener
    {
        /// price, currency: what the store showed the player, only for the owner's sale mail (0 and "" when not known).
        [Serializable] class Body { public string productId, receipt, currency; public double price; }
        [Serializable] class IosBody { public string productId, transactionId; }
        [Serializable] class Answer { public string status, tokenHash, reason; public bool grant; }
        class Open { public string Id, Ask; public Action Close; public bool Asking; }

        const string GivenKey = "bs_iap_given", SinceKey = "bs_iap_since_";
        /// 1 once anything was bought (BSGameManager.Buyer): kept with the account.
        public const string BuyerKey = "bs_buyer";
        const int QuickTries = 2;
        const float Patience = 75f;
        /// Google gives the money back after three days; a purchase our server could not be asked about for this long is handed over.
        const double GiveUpHours = 36.0;

        /// On the App Store an id is one of a kind in the whole developer account, so this game's carry the app's before them.
        const string IosPrefix = "com.blocks.boom.";

        static BSPurchases _it;
        IStoreController _store;
        IExtensionProvider _extensions;
        bool _starting;
        readonly Dictionary<string, Open> _open = new Dictionary<string, Open>();

        // The purchase the player is waiting for now.
        string _waitId;
        Action<bool> _waitDone;
        float _waited;

        public static bool Apple => Application.platform == RuntimePlatform.IPhonePlayer;
        public static bool Here => Application.platform == RuntimePlatform.Android || Apple && !BSStore.Test;

        /// Started with the game, so that what was left open last time comes through, and prices are known before the shop opens.
        public static void Begin()
        {
            if (_it != null || !Here) return;
            var go = new GameObject("Purchases");
            DontDestroyOnLoad(go);
            _it = go.AddComponent<BSPurchases>();
            _it.StartStore();
        }

        void StartStore()
        {
            if (_store != null || _starting) return;
            _starting = true;
            var b = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance(Apple ? AppStore.AppleAppStore : AppStore.GooglePlay));
            foreach (var p in BSStore.All) b.AddProduct(p.Id, ProductType.Consumable, Ids(p.Id));
            b.AddProduct(BSStore.NoAdsId, ProductType.NonConsumable, Ids(BSStore.NoAdsId));
            // Paid in a shop or at the bank: Google tells when the money is there.
            if (!Apple) b.Configure<IGooglePlayConfiguration>().SetDeferredPurchaseListener(p => Late(p.definition.id));
            BSPerf.Log($"PURCHASES starting, {BSStore.All.Count() + 1} products asked for");
            UnityPurchasing.Initialize(this, b);
        }

        static IDs Ids(string id) => new IDs { { IosPrefix + id, AppleAppStore.Name }, { id, GooglePlay.Name } };

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _starting = false;
            _store = controller;
            _extensions = extensions;
            foreach (var p in controller.products.all)
                BSPerf.Log($"PURCHASES product {p.definition.storeSpecificId}: {(p.availableToPurchase ? p.metadata.isoCurrencyCode + " " + p.metadata.localizedPrice : "NOT AVAILABLE")}");
            // A child's purchase waits for a parent's yes.
            if (Apple) extensions.GetExtension<IAppleExtensions>().RegisterPurchaseDeferredListener(p => Late(p.definition.id));
            BSGameManager.Instance?.UI?.PricesKnown();
        }

        public void OnInitializeFailed(InitializationFailureReason error) => OnInitializeFailed(error, null);

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            _starting = false;
            Debug.LogWarning($"PURCHASES could not start: {error} {message}");
        }

        /// In the player's own money as the store tells it, like "₺149.99"; null while it is not known.
        public static string Price(string id)
        {
            var m = _it?._store?.products.WithID(id)?.metadata;
            if (m == null || string.IsNullOrEmpty(m.isoCurrencyCode) || m.localizedPrice <= 0) return null;
            return Money(m.isoCurrencyCode, m.localizedPrice);
        }

        /// The price as a number with its money's code: the store's when it has told it, else the one written in the game
        /// ("TRY 149.99"). False when neither can be read.
        public static bool Amount(string id, string written, out decimal amount, out string code)
        {
            var m = _it?._store?.products.WithID(id)?.metadata;
            if (m != null && !string.IsNullOrEmpty(m.isoCurrencyCode) && m.localizedPrice > 0)
            {
                amount = m.localizedPrice;
                code = m.isoCurrencyCode;
                return true;
            }
            amount = 0;
            code = null;
            int at = written?.IndexOf(' ') ?? -1;
            if (at <= 0 || !decimal.TryParse(written.Substring(at + 1), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out amount)) return false;
            code = written.Substring(0, at);
            return true;
        }

        /// The money's sign before the amount, no thousands sign: "₺2499.99", "$4.99", "1,200 JPY" for a money without a sign.
        public static string Money(string code, decimal amount)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string number = amount.ToString(amount % 1 == 0 ? "0" : "0.00", inv);
            string sign = code switch
            {
                "TRY" => "₺", "USD" => "$", "EUR" => "€", "GBP" => "£", "JPY" => "¥", "INR" => "₹", "KRW" => "₩",
                "RUB" => "₽", "BRL" => "R$", "CAD" => "CA$", "AUD" => "A$", "MXN" => "MX$", _ => null,
            };
            return sign != null ? sign + number : number + " " + code;
        }

        /// A price written as "TRY 149.99" (the ones kept in the game till the store answers), made like the store's.
        public static string Money(string written)
        {
            int at = written?.IndexOf(' ') ?? -1;
            if (at <= 0 || !decimal.TryParse(written.Substring(at + 1), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var n)) return written;
            return Money(written.Substring(0, at), n);
        }

        /// `done` hears true when it is to be handed over, false when nothing was bought. Not called at all when the player
        /// changed their mind, or when it is paid but still being checked: then it is handed over as it comes through.
        public static void Buy(string id, Action<bool> done)
        {
            if (_it == null) { done(false); return; }
            var product = _it._store?.products.WithID(id);
            BSPerf.Log($"PURCHASES buy {id}: {(product == null ? "store not ready" : product.availableToPurchase ? "store asked" : "not available")}");
            if (product == null || !product.availableToPurchase)
            {
                _it.StartStore();
                done(false);
                return;
            }
            if (_it._waitId != null) return;
            _it._waitId = id;
            _it._waitDone = done;
            _it._waited = 0f;
            BSGameManager.Instance.UI.ShowBusy(true);
            _it._store.InitiatePurchase(product);
        }

        /// "Restore Purchases": Remove Ads bought before comes back like a new purchase. `done` hears whether the store answered.
        public static void Restore(Action<bool> done)
        {
            if (_it?._extensions == null)
            {
                if (_it != null) _it.StartStore();
                done(false);
            }
            else if (Apple) _it._extensions.GetExtension<IAppleExtensions>().RestoreTransactions(Heard);
            else _it._extensions.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(Heard);

            void Heard(bool ok, string why)
            {
                BSPerf.Log($"PURCHASES restore: {ok} {why}");
                if (!ok) Debug.LogWarning($"PURCHASES not restored: {why}");
                done(ok);
            }
        }

        /// Remove Ads came back from the store and our server is still looking at it.
        public static bool CheckingNoAds
        {
            get
            {
                if (_it == null) return false;
                foreach (var o in _it._open.Values) if (o.Id == BSStore.NoAdsId) return true;
                return false;
            }
        }

        void Update()
        {
            // Never left hanging, should the store or the server say nothing.
            if (_waitId == null) return;
            _waited += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_waited > Patience) Late(_waitId);
        }

        /// The one waiting on `id`, who is then no longer waiting; null when nobody is.
        Action<bool> Waiting(string id)
        {
            if (_waitId != id) return null;
            var done = _waitDone;
            _waitId = null;
            _waitDone = null;
            BSGameManager.Instance.UI.ShowBusy(false);
            return done;
        }

        void Late(string id)
        {
            if (Waiting(id) != null) BSGameManager.Instance.UI.PurchaseOnItsWay();
        }

        // ------------------------------------------------------------------ Bought

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            var p = e.purchasedProduct;
            BSPerf.Log($"PURCHASES {p.definition.id} paid, our server is asked");
            Check(p.definition.id, p.transactionID ?? p.definition.id, p.receipt, () => _store.ConfirmPendingPurchase(p));
            return PurchaseProcessingResult.Pending;
        }

        void Check(string id, string tx, string receipt, Action close)
        {
            if (_open.TryGetValue(tx, out var o)) { o.Close = close; return; }
            string since = SinceKey + BSStore.Short(tx);
            if (!PlayerPrefs.HasKey(since))
            {
                PlayerPrefs.SetString(since, DateTime.UtcNow.Ticks.ToString());
                PlayerPrefs.Save();
            }
            string ask = Apple ? JsonUtility.ToJson(new IosBody { productId = id, transactionId = tx }) : JsonUtility.ToJson(new Body { productId = id, receipt = receipt ?? "", price = PaidPrice(id), currency = PaidMoney(id) });
            _open[tx] = o = new Open { Id = id, Ask = ask, Close = close };
            StartCoroutine(Ask(tx, o));
        }

        IEnumerator Ask(string tx, Open o)
        {
            for (int turn = 0; _open.ContainsKey(tx); turn++)
            {
                Answer a = null;
                long bad = 0;
                yield return BSBackend.Verify(o.Ask, Apple, json => a = JsonUtility.FromJson<Answer>(json), code => bad = code);
                BSPerf.Log($"PURCHASES {o.Id} server, turn {turn}: {(a != null ? a.status + (a.grant ? ", given" : "") + " " + a.reason : "no answer, code " + bad)}");
                if (a != null && a.grant)
                {
                    HandOver(tx, o, string.IsNullOrEmpty(a.tokenHash) ? BSStore.Short(tx) : a.tokenHash);
                    yield break;
                }
                if (a != null && a.status == "rejected")
                {
                    Debug.LogWarning($"PURCHASES {o.Id} turned down: {a.reason}");
                    End(tx, o);
                    Waiting(o.Id)?.Invoke(false);
                    yield break;
                }
                if (a == null && (bad == 0 || bad >= 500) && OpenHours(tx) > GiveUpHours)
                {
                    HandOver(tx, o, BSStore.Short(tx));
                    yield break;
                }
                bool quick = a == null && turn < QuickTries;
                if (!quick) Late(o.Id);
                yield return new WaitForSecondsRealtime(quick ? 2f + 2f * turn : 60f);
            }
        }

        static double OpenHours(string tx) =>
            long.TryParse(PlayerPrefs.GetString(SinceKey + BSStore.Short(tx), ""), out long t) ? (DateTime.UtcNow - new DateTime(t, DateTimeKind.Utc)).TotalHours : 0.0;

        /// Given and written down in one go, then closed at the store: asked about again (the game was killed in between), it is not given twice.
        void HandOver(string tx, Open o, string key)
        {
            var given = new List<string>(PlayerPrefs.GetString(GivenKey, "").Split(' '));
            // Remove Ads is also given when this phone has had it but has it no more (the account was removed, then Restore Purchases).
            bool had = given.Contains(key);
            BSPerf.Log($"PURCHASES {o.Id} handed over{(had ? " (had it already)" : "")}");
            if (!had || o.Id == BSStore.NoAdsId && !BSStore.NoAds)
            {
                if (!had) given.Add(key);
                PlayerPrefs.SetInt(BuyerKey, 1);
                if (given.Count > 200) given.RemoveRange(0, given.Count - 200);
                PlayerPrefs.SetString(GivenKey, string.Join(" ", given).Trim());
                var done = Waiting(o.Id);
                // Remove Ads that nobody is waiting for was only brought back (Restore, a new phone): no new sale.
                var paid = _store?.products.WithID(o.Id)?.metadata;
                if (!had && paid != null && (done != null || o.Id != BSStore.NoAdsId)) BSMeta.Bought(o.Id, paid.localizedPrice, paid.isoCurrencyCode);
                if (done != null) done(true);
                else BSGameManager.Instance.UI.PurchaseCame(o.Id);
                PlayerPrefs.Save();
            }
            else Late(o.Id);
            End(tx, o);
        }

        double PaidPrice(string id)
        {
            try { var m = _store?.products.WithID(id)?.metadata; return m != null ? (double)m.localizedPrice : 0d; }
            catch (Exception) { return 0d; }
        }

        string PaidMoney(string id)
        {
            try { return _store?.products.WithID(id)?.metadata?.isoCurrencyCode ?? ""; }
            catch (Exception) { return ""; }
        }

        void End(string tx, Open o)
        {
            _open.Remove(tx);
            PlayerPrefs.DeleteKey(SinceKey + BSStore.Short(tx));
            PlayerPrefs.Save();
            o.Close();
        }

        // ------------------------------------------------------------------ Not bought

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            BSPerf.Log($"PURCHASES {product?.definition.id}: {description.reason} {description.message}");
            Failed(product, description.reason);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason) => Failed(product, reason);

        void Failed(Product product, PurchaseFailureReason reason)
        {
            string id = product?.definition.id ?? _waitId;
            Debug.Log($"PURCHASES {id} not bought: {reason}");
            // Bought before and still being checked.
            if (reason == PurchaseFailureReason.ExistingPurchasePending || reason == PurchaseFailureReason.DuplicateTransaction) Late(id);
            else
            {
                var done = Waiting(id);
                if (reason != PurchaseFailureReason.UserCancelled) done?.Invoke(false);
            }
        }
    }
}
