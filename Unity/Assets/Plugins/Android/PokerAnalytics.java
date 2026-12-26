package com.micorlov.pokervsdealer;

import android.content.Context;
import android.os.Bundle;
import android.telephony.TelephonyManager;
import com.google.firebase.FirebaseApp;
import com.google.firebase.analytics.FirebaseAnalytics;
import com.google.firebase.analytics.FirebaseAnalytics.ConsentStatus;
import com.google.firebase.analytics.FirebaseAnalytics.ConsentType;
import com.unity3d.player.UnityPlayer;
import java.util.EnumMap;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

public final class PokerAnalytics {
    private static FirebaseAnalytics analytics;

    public static String country() {
        TelephonyManager phone = UnityPlayer.currentActivity.getSystemService(TelephonyManager.class);
        return phone == null ? "" : phone.getNetworkCountryIso();
    }

    public static void enable(boolean allowed) {
        if (allowed && analytics == null) {
            Context context = UnityPlayer.currentActivity.getApplicationContext();
            FirebaseApp.initializeApp(context);
            analytics = FirebaseAnalytics.getInstance(context);
        }
        if (analytics == null) return;
        EnumMap<ConsentType,ConsentStatus> consent = new EnumMap<>(ConsentType.class);
        consent.put(ConsentType.AD_STORAGE, ConsentStatus.DENIED);
        consent.put(ConsentType.AD_USER_DATA, ConsentStatus.DENIED);
        consent.put(ConsentType.AD_PERSONALIZATION, ConsentStatus.DENIED);
        consent.put(ConsentType.ANALYTICS_STORAGE, allowed ? ConsentStatus.GRANTED : ConsentStatus.DENIED);
        analytics.setConsent(consent);
        analytics.setAnalyticsCollectionEnabled(allowed);
        if (!allowed) {
            analytics.resetAnalyticsData();
            analytics = null;
        }
    }

    public static void log(String event, String json) throws JSONException {
        if (analytics == null) return;
        Bundle params = new Bundle();
        JSONArray fields = new JSONObject(json).getJSONArray("fields");
        for (int i = 0; i < fields.length(); i++) {
            JSONObject item = fields.getJSONObject(i);
            String name = item.getString("key");
            if (item.getBoolean("numeric")) params.putLong(name, item.getLong("number"));
            else params.putString(name, item.getString("text"));
        }
        analytics.logEvent(event, params);
    }
}
