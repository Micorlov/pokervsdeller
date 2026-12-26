package com.micorlov.pokervsdealer;

import android.app.Activity;
import android.os.Build;
import android.view.HapticFeedbackConstants;
import com.unity3d.player.UnityPlayer;

public final class PokerHaptics {
    public static void play(boolean win) {
        Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            if (!activity.hasWindowFocus()) return;
            int effect = HapticFeedbackConstants.VIRTUAL_KEY;
            if (win) effect = Build.VERSION.SDK_INT >= 30
                ? HapticFeedbackConstants.CONFIRM : HapticFeedbackConstants.LONG_PRESS;
            activity.getWindow().getDecorView().performHapticFeedback(effect);
        });
    }
}
