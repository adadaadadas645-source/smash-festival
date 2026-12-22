# Update card (Güncelleme ekranı)

Code: `Assets/BoomSmash/Scripts/BSAppUpdate.cs` (when), `Assets/BoomSmash/Scripts/BSUIUpdate.cs` (the card).
Art: `Resources/UI/Festival/update_panel_frame.png`, `update_header_banner.png`, `update_illustration.png`, made from the
user's three pictures with `Design/tools/update_assets_prep.py` (the frame's picture window is cut out; the illustration
shows through it from behind).

## Versions: found by the server itself

The game asks `GET /api/v1/smash-festival/config/version/ios` (or `/android`) at start and when it comes back after
10 minutes. The server (smash_backend, `src/smashfestival/version.ts`, `versionStore.ts`) finds, at most twice an hour:

- **iOS:** the App Store's public lookup by bundle id `com.blocks.boom`: the version on sale (`latest`) and the app's
  own link (`itms-apps://apps.apple.com/app/id…`). A new version counts once Apple shows it as on sale.
- **Android:** Google Play's production track, read with the server's Play service account (it needs "View app
  information" for Blocks Boom! in Play Console): the highest versionCode whose rollout is complete (`latestCode`), and
  its version name. A staged rollout counts only once it reaches 100%. The game compares its own versionCode.

Nothing has to be typed when a version ships. Firestore (project aveniaapp) is only for what cannot be found:

    smash_festival_config/version_ios
    smash_festival_config/version_android
      min     (string)  the oldest version still allowed, e.g. "1.0.50" -> below it: the card with no X, no play
      latest  (string)  optional; only to ask for more than the store says (the higher one counts)
      url     (string)  optional; over the link found
      enabled (bool)    optional; false turns it off

No document: the optional card (with an X, once a day) still comes when the store has a newer version.

## Store links

- Android: `market://details?id=com.blocks.boom`.
- iOS: the link the server found; `BSAppUpdate.AppStoreId` only as a fallback, else the App Store's search for
  "Blocks Boom".

## Trying it in the editor

BoomSmash > Update Card > Show Offered (with X) / Show Required (no X) / Stop Test. The server is never asked in the
editor.

## Ne zaman açılır
- Sadece ana sayfada (Home sekmesi), seviye oynanırken hiç açılmaz.
- Ana sayfadaki her şeyden sonra gelir: coin uçuşu, ördek/balon/Jump "+1" rozet animasyonları, tırmanışlar, yarış sonucu, ödül, kayıp, balon sayfası, Jump Race kartları (78. seviyedeki aşama kartı dahil), isim sorma, reklam. Bunların hiçbiri sırada değilken sayfa 2 saniye boş kalırsa açılır (`HomeQuiet`).
- Bir şey takılı kalırsa sayfa 8 saniye boş kaldığında yine de açılır.
- İsteğe bağlı kart: açılış başına en fazla bir kez, aynı sürüm için günde bir kez. Zorunlu kart: her açılışta, X yok, sonradan açılan her şeyin üstünde kalır.
