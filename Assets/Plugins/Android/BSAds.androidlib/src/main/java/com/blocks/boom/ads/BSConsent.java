package com.blocks.boom.ads;

import android.app.Activity;
import android.preference.PreferenceManager;
import android.util.Log;

import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import java.util.Locale;

/** Google's consent form (UMP) for Smash Festival, the Android twin of Plugins/iOS/BSConsent.mm (Scripts/BSConsent.cs). */
public final class BSConsent {
    // The bits of Scripts/BSConsent.cs.
    private static final int SHOWING = 1, FAILED = 2, NOT_NEEDED = 4, ANSWERED = 8, PERSONAL = 16, MEASURE = 32;

    private static Activity activity;
    private static ConsentInformation info;
    // Set on the UI thread, read from Unity's.
    private static volatile int state;
    private static volatile boolean choices;

    private BSConsent() {}

    /** The countries where the law asks for a consent form (the EU, the UK and their neighbours), by the phone's region. */
    public static boolean region() {
        String code = Locale.getDefault().getCountry();
        return code.length() == 2 && " AT BE BG HR CY CZ DK EE FI FR DE GR HU IE IT LV LT LU MT NL PL PT RO SK SI ES SE IS LI NO GB CH ".contains(" " + code + " ");
    }

    /** The AdMob app's id is read from the manifest (AndroidManifest.xml of this library). */
    public static void ask(Activity a) {
        a.runOnUiThread(() -> {
            if (activity != null) return;
            activity = a;
            try {
                info = UserMessagingPlatform.getConsentInformation(a);
                info.requestConsentInfoUpdate(a, new ConsentRequestParameters.Builder().build(), () -> {
                    state = SHOWING;
                    UserMessagingPlatform.loadAndShowConsentFormIfRequired(a, error -> {
                        if (error != null) Log.w("BSConsent", "no form: " + error.getMessage());
                        read();
                    });
                }, error -> {
                    // Offline: an answer from an earlier launch still counts.
                    Log.w("BSConsent", "not asked: " + error.getMessage());
                    read();
                });
            } catch (RuntimeException e) {
                Log.w("BSConsent", "not asked", e);
                state = FAILED;
            }
        });
    }

    public static int state() { return state; }

    public static boolean choices() { return choices; }

    public static void again() {
        Activity a = activity;
        if (a != null) a.runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(a, error -> read()));
    }

    /** The answer, from where the form keeps it (IAB TCF, in the app's default preferences). */
    private static void read() {
        choices = info.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        int status = info.getConsentStatus();
        if (status == ConsentInformation.ConsentStatus.NOT_REQUIRED) { state = NOT_NEEDED; return; }
        if (status == ConsentInformation.ConsentStatus.REQUIRED) { state = ANSWERED; return; } // asked for, not given: a no
        if (status != ConsentInformation.ConsentStatus.OBTAINED) { state = FAILED; return; }
        String yes = PreferenceManager.getDefaultSharedPreferences(activity).getString("IABTCF_PurposeConsents", "");
        int s = ANSWERED;
        if (purpose(yes, 1) && purpose(yes, 3) && purpose(yes, 4)) s |= PERSONAL; // stored on the phone, a profile made, ads chosen by it
        if (purpose(yes, 1) && purpose(yes, 7)) s |= MEASURE;                      // stored on the phone, how ads do is measured
        state = s;
    }

    private static boolean purpose(String yes, int n) { return yes.length() >= n && yes.charAt(n - 1) == '1'; }
}
