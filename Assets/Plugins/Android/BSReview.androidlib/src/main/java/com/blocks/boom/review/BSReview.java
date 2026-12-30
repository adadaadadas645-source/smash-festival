package com.blocks.boom.review;

import android.app.Activity;
import android.util.Log;

import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

/** Google Play's "Rate this game" card for Smash Festival (Scripts/BSReview.cs). Play decides itself whether it shows:
 *  a player who rated already, or was asked lately, sees nothing, and the game is never told either way. */
public final class BSReview {
    private BSReview() {}

    public static void ask(final Activity a) {
        a.runOnUiThread(() -> {
            final ReviewManager manager = ReviewManagerFactory.create(a);
            manager.requestReviewFlow().addOnCompleteListener(task -> {
                if (!task.isSuccessful()) {
                    Log.w("BSReview", "no card: " + task.getException());
                    return;
                }
                ReviewInfo info = task.getResult();
                manager.launchReviewFlow(a, info).addOnCompleteListener(done -> Log.i("BSReview", "card over"));
            });
        });
    }
}
