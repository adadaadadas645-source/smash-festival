Put the Android app's `google-services.json` here (Firebase console → project aveniaapp → Android app
`com.blocks.boom` → Download google-services.json). Editor/BSFirebaseConfig.cs writes it into the Android build's
resources; without an app for com.blocks.boom in it, Android phones get no push (the game's own reminders still work).
