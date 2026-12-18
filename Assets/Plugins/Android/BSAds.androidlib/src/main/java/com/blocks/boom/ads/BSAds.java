package com.blocks.boom.ads;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;

import androidx.annotation.NonNull;

import com.unity3d.mediation.LevelPlay;
import com.unity3d.mediation.LevelPlayAdError;
import com.unity3d.mediation.LevelPlayAdInfo;
import com.unity3d.mediation.LevelPlayConfiguration;
import com.unity3d.mediation.LevelPlayInitError;
import com.unity3d.mediation.LevelPlayInitListener;
import com.unity3d.mediation.LevelPlayInitRequest;
import com.unity3d.mediation.interstitial.LevelPlayInterstitialAd;
import com.unity3d.mediation.interstitial.LevelPlayInterstitialAdListener;
import com.unity3d.mediation.rewarded.LevelPlayReward;
import com.unity3d.mediation.rewarded.LevelPlayRewardedAd;
import com.unity3d.mediation.rewarded.LevelPlayRewardedAdListener;

import java.util.HashMap;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Unity LevelPlay for Smash Festival (Scripts/BSAdNetwork.cs): any number of ad units, each loaded, asked and shown by its id.
 * Everything runs on Android's UI thread and is told back as (event, unit, detail): "started", "nostart", "loaded", "failed",
 * "shown", "reward", "closed", "notshown".
 */
public final class BSAds {
    public interface Listener {
        void onEvent(String event, String unit, String detail);
    }

    private static Activity activity;
    private static Listener listener;
    private static String appKey;
    private static int tries;
    private static final Map<String, LevelPlayInterstitialAd> interstitials = new HashMap<>();
    private static final Map<String, LevelPlayRewardedAd> rewardeds = new HashMap<>();
    // Filled on the UI thread, read from Unity's.
    private static final Set<String> loaded = ConcurrentHashMap.newKeySet();

    private BSAds() {}

    public static void init(Activity a, Listener l, String key) {
        a.runOnUiThread(() -> {
            if (activity != null) return;
            activity = a;
            listener = l;
            appKey = key;
            start();
        });
    }

    /** Where the law asks for a consent form (the EU, the UK and their neighbours) and there is none yet, ads are not made personal. */
    private static boolean asksConsent() {
        String code = Locale.getDefault().getCountry();
        return code.length() == 2 && " AT BE BG HR CY CZ DK EE FI FR DE GR HU IE IT LV LT LU MT NL PL PT RO SK SI ES SE IS LI NO GB CH ".contains(" " + code + " ");
    }

    private static void start() {
        if (asksConsent()) LevelPlay.setConsent(false);
        LevelPlay.init(activity, new LevelPlayInitRequest.Builder(appKey).build(), new LevelPlayInitListener() {
            @Override
            public void onInitSuccess(@NonNull LevelPlayConfiguration configuration) { tell("started", "", ""); }

            @Override
            public void onInitFailed(@NonNull LevelPlayInitError error) {
                tell("nostart", "", error.getErrorCode() + " " + error.getErrorMessage());
                // Offline at the start, perhaps: tried again, a few times.
                if (++tries < 6) new Handler(Looper.getMainLooper()).postDelayed(BSAds::start, 30000L * tries);
            }
        });
    }

    public static boolean ready(String unit) { return loaded.contains(unit); }

    public static void load(String unit, boolean inter) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            if (inter) {
                LevelPlayInterstitialAd ad = interstitials.get(unit);
                if (ad == null) {
                    ad = new LevelPlayInterstitialAd(unit);
                    ad.setListener(new InterstitialEar(unit));
                    interstitials.put(unit, ad);
                }
                ad.loadAd();
            } else {
                LevelPlayRewardedAd ad = rewardeds.get(unit);
                if (ad == null) {
                    ad = new LevelPlayRewardedAd(unit);
                    ad.setListener(new RewardedEar(unit));
                    rewardeds.put(unit, ad);
                }
                ad.loadAd();
            }
        });
    }

    public static void show(String unit, boolean inter) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            loaded.remove(unit);
            if (inter) {
                LevelPlayInterstitialAd ad = interstitials.get(unit);
                if (ad != null && ad.isAdReady()) ad.showAd(activity);
                else tell("notshown", unit, "not ready");
            } else {
                LevelPlayRewardedAd ad = rewardeds.get(unit);
                if (ad != null && ad.isAdReady()) ad.showAd(activity);
                else tell("notshown", unit, "not ready");
            }
        });
    }

    private static void tell(String event, String unit, String detail) {
        Listener l = listener;
        if (l != null) l.onEvent(event, unit, detail == null ? "" : detail);
    }

    private static String why(LevelPlayAdError e) { return e.getErrorCode() + " " + e.getErrorMessage(); }

    private static final class InterstitialEar implements LevelPlayInterstitialAdListener {
        private final String unit;
        InterstitialEar(String unit) { this.unit = unit; }
        @Override public void onAdLoaded(@NonNull LevelPlayAdInfo info) { loaded.add(unit); tell("loaded", unit, info.getAdNetwork()); }
        @Override public void onAdLoadFailed(@NonNull LevelPlayAdError error) { loaded.remove(unit); tell("failed", unit, why(error)); }
        @Override public void onAdDisplayed(@NonNull LevelPlayAdInfo info) { tell("shown", unit, ""); }
        @Override public void onAdDisplayFailed(@NonNull LevelPlayAdError error, @NonNull LevelPlayAdInfo info) { tell("notshown", unit, why(error)); }
        @Override public void onAdClicked(@NonNull LevelPlayAdInfo info) { }
        @Override public void onAdClosed(@NonNull LevelPlayAdInfo info) { tell("closed", unit, ""); }
        @Override public void onAdInfoChanged(@NonNull LevelPlayAdInfo info) { }
    }

    private static final class RewardedEar implements LevelPlayRewardedAdListener {
        private final String unit;
        RewardedEar(String unit) { this.unit = unit; }
        @Override public void onAdLoaded(@NonNull LevelPlayAdInfo info) { loaded.add(unit); tell("loaded", unit, info.getAdNetwork()); }
        @Override public void onAdLoadFailed(@NonNull LevelPlayAdError error) { loaded.remove(unit); tell("failed", unit, why(error)); }
        @Override public void onAdDisplayed(@NonNull LevelPlayAdInfo info) { tell("shown", unit, ""); }
        @Override public void onAdRewarded(@NonNull LevelPlayReward reward, @NonNull LevelPlayAdInfo info) { tell("reward", unit, ""); }
        @Override public void onAdDisplayFailed(@NonNull LevelPlayAdError error, @NonNull LevelPlayAdInfo info) { tell("notshown", unit, why(error)); }
        @Override public void onAdClicked(@NonNull LevelPlayAdInfo info) { }
        @Override public void onAdClosed(@NonNull LevelPlayAdInfo info) { tell("closed", unit, ""); }
        @Override public void onAdInfoChanged(@NonNull LevelPlayAdInfo info) { }
    }
}
