package com.blocks.boom.meta;

import android.app.Activity;
import android.os.Bundle;
import android.util.Log;

import com.facebook.FacebookSdk;
import com.facebook.appevents.AppEventsConstants;
import com.facebook.appevents.AppEventsLogger;
import com.facebook.appevents.internal.ActivityLifecycleTracker;

import java.math.BigDecimal;
import java.util.Currency;
import java.util.Locale;

/** Meta's SDK for Smash Festival (Scripts/BSMeta.cs), to measure our own ads. Everything runs on Android's UI thread. */
public final class BSMeta {
    private static Activity activity;
    private static AppEventsLogger logger;

    private BSMeta() {}

    /** As the ads (BSAds.java): where the law asks for a consent form and there is none yet, it stays off. */
    private static boolean asksConsent() {
        String code = Locale.getDefault().getCountry();
        return code.length() == 2 && " AT BE BG HR CY CZ DK EE FI FR DE GR HU IE IT LV LT LU MT NL PL PT RO SK SI ES SE IS LI NO GB CH ".contains(" " + code + " ");
    }

    public static void start(Activity a, String appId, String clientToken) {
        activity = a;
        tell(() -> {
            if (logger != null || asksConsent()) return;
            FacebookSdk.setApplicationId(appId);
            FacebookSdk.setClientToken(clientToken);
            FacebookSdk.sdkInitialize(a.getApplicationContext());
            FacebookSdk.setAutoInitEnabled(true);
            FacebookSdk.fullyInitialize();
            AppEventsLogger.activateApp(a.getApplication()); // the install, once
            // The game was on the screen before the SDK was: without these two its first opening is not counted.
            ActivityLifecycleTracker.onActivityCreated(a);
            ActivityLifecycleTracker.onActivityResumed(a);
            logger = AppEventsLogger.newLogger(a.getApplicationContext());
        });
    }

    public static void level(String level) {
        tell(() -> {
            if (logger == null) return;
            Bundle b = new Bundle();
            b.putString(AppEventsConstants.EVENT_PARAM_LEVEL, level);
            logger.logEvent(AppEventsConstants.EVENT_NAME_ACHIEVED_LEVEL, b);
        });
    }

    public static void purchase(double price, String currency, String id) {
        tell(() -> {
            if (logger == null) return;
            Bundle b = new Bundle();
            b.putString(AppEventsConstants.EVENT_PARAM_CONTENT_ID, id);
            b.putString(AppEventsConstants.EVENT_PARAM_CONTENT_TYPE, "product");
            logger.logPurchase(BigDecimal.valueOf(price), Currency.getInstance(currency), b);
        });
    }

    /** Measuring must never bring the game down. */
    private static void tell(Runnable what) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            try { what.run(); }
            catch (RuntimeException e) { Log.w("BSMeta", "not told", e); }
        });
    }
}
