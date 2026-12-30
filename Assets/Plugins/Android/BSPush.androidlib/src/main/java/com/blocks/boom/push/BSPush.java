package com.blocks.boom.push;

import android.content.Context;

import com.google.firebase.FirebaseApp;
import com.google.firebase.messaging.FirebaseMessaging;

/** Firebase Cloud Messaging for Smash Festival (Scripts/BSPush.cs): start() asks for the phone's push token; token()
 *  answers it once known ("" till then, or when Firebase is not set up for this app). Android shows a push by itself
 *  while the game is in the background. */
public final class BSPush {
    private static volatile String token = "";

    private BSPush() {}

    public static void start(Context context) {
        try {
            if (FirebaseApp.getApps(context).isEmpty() && FirebaseApp.initializeApp(context) == null) return;
            FirebaseMessaging.getInstance().getToken().addOnCompleteListener(task -> {
                if (task.isSuccessful() && task.getResult() != null) token = task.getResult();
            });
        } catch (Throwable t) {
            token = "";
        }
    }

    public static String token() {
        return token == null ? "" : token;
    }
}
