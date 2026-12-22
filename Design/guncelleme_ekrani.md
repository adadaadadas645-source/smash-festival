# Update card (Güncelleme ekranı)

Code: `Assets/BoomSmash/Scripts/BSAppUpdate.cs` (when), `Assets/BoomSmash/Scripts/BSUIUpdate.cs` (the card).
Art: `Resources/UI/Festival/update_panel_frame.png`, `update_header_banner.png`, `update_illustration.png`, made from the
user's three pictures with `Design/tools/update_assets_prep.py` (the frame's picture window is cut out; the illustration
shows through it from behind).

## Versions, without a new build

The game asks the server `GET /api/v1/smash-festival/config/version/ios` (or `/android`) at start and when it comes back
after 10 minutes. The server reads Firestore (project aveniaapp):

    smash_festival_config/version_ios
    smash_festival_config/version_android
      latest  (string)  the newest version in that store, e.g. "1.0.55"  -> below it: the card with an X, once a day
      min     (string)  the oldest version still allowed, e.g. "1.0.50"  -> below it: the card with no X, no play
      url     (string)  optional; where the button goes. Empty: the game's own store link
      enabled (bool)    optional; false turns it off

No document: nobody is asked. A version is compared part by part ("1.0.9" < "1.0.10") with Unity's
`Application.version` (Player Settings > Version, now 1.0.54).

## Store links

- Android: `market://details?id=com.blocks.boom` (the app's own package name).
- iOS: `itms-apps://apps.apple.com/app/id<AppStoreId>`. **`BSAppUpdate.AppStoreId` is empty**: put Blocks Boom's Apple ID
  there (App Store Connect > the app > App Information > Apple ID), or set `url` in `version_ios`. Until then the button
  opens the App Store's search for "Blocks Boom".

## Trying it in the editor

BoomSmash > Update Card > Show Offered (with X) / Show Required (no X) / Stop Test. The server is never asked in the
editor.
