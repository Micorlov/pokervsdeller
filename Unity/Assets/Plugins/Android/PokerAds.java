package com.micorlov.pokervsdealer;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.FrameLayout;

import com.google.android.gms.ads.*;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.ump.*;
import com.unity3d.player.UnityPlayer;

// Public entry points run on Unity's game thread. Keep SDK state on Android's UI thread.
public final class PokerAds {
    private static final String TAG = "PokerAds";
    private final Activity activity = UnityPlayer.currentActivity;
    private final Handler ui = new Handler(Looper.getMainLooper());
    private final String receiver, bannerId, breakId;
    private ConsentInformation consent;
    private boolean closed, initializing, ready, paused, bannerScreen;
    private int width, bottom, reserved, height, generation;
    private AdView banner;
    private InterstitialAd ad;
    private long loadedAt;
    private boolean loading;

    public PokerAds(String receiver, String bannerId, String breakId) {
        this.receiver = receiver;
        this.bannerId = bannerId;
        this.breakId = breakId;
        ui.post(this::updateConsent);
    }

    private void send(String method, String value) {
        if (!closed) UnityPlayer.UnitySendMessage(receiver, method, value);
    }

    private void updateConsent() {
        if (closed) return;
        consent = UserMessagingPlatform.getConsentInformation(activity);
        consent.requestConsentInfoUpdate(activity, new ConsentRequestParameters.Builder().build(),
            () -> {
                if (!closed) UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity, this::onConsent);
            }, this::onConsent);
    }

    private void onConsent(FormError error) {
        if (closed) return;
        if (error != null) Log.w(TAG, "Consent: " + error.getMessage());
        boolean required = consent.getPrivacyOptionsRequirementStatus()
            == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        send("AdsPrivacy", required ? "1" : "0");
        Log.i(TAG, "Consent canRequestAds=" + consent.canRequestAds() + " privacyOptions=" + required);
        if (!consent.canRequestAds()) {
            if (error != null) ui.postDelayed(this::updateConsent, 60000);
            return;
        }
        if (ready) requestAds();
        else if (!initializing) {
            initializing = true;
            new Thread(() -> MobileAds.initialize(activity, status -> ui.post(() -> {
                ready = true;
                Log.i(TAG, "Mobile Ads initialized");
                requestAds();
            })), "PokerAdsInit").start();
        }
    }

    public void privacy() {
        ui.post(() -> {
            if (closed) return;
            generation++;
            ad = null;
            loading = false;
            removeBanner();
            UserMessagingPlatform.showPrivacyOptionsForm(activity, this::onConsent);
        });
    }

    private boolean allowed() {
        return !closed && ready && !paused && consent.canRequestAds();
    }

    private void requestAds() {
        if (!allowed()) return;
        if (bannerScreen && banner == null && width > 0) loadBanner();
        if (ad == null && !loading) preload();
    }

    public void layout(int pixels, int inset, int reserve, boolean visible) {
        ui.post(() -> {
            if (closed) return;
            boolean changed = bannerScreen != visible;
            bannerScreen = visible;
            if (pixels != width) removeBanner();
            if (changed && banner != null && !paused) {
                if (visible) banner.resume();
                else banner.pause();
            }
            width = pixels;
            bottom = inset;
            reserved = reserve;
            requestAds();
            positionBanner();
        });
    }

    // Keep the view hidden until Unity has made room above it.
    private void positionBanner() {
        if (banner == null) return;
        FrameLayout.LayoutParams params = (FrameLayout.LayoutParams) banner.getLayoutParams();
        params.bottomMargin = bottom;
        banner.setLayoutParams(params);
        banner.setVisibility(bannerScreen && height > 0 && reserved == height ? View.VISIBLE : View.INVISIBLE);
    }

    private void removeBanner() {
        if (banner == null) return;
        AdView old = banner;
        banner = null;
        ((ViewGroup)old.getParent()).removeView(old);
        old.destroy();
        height = 0;
        send("AdsHeight", "0");
    }

    private void loadBanner() {
        float density = activity.getResources().getDisplayMetrics().density;
        AdSize size = AdSize.getCurrentOrientationAnchoredAdaptiveBannerAdSize(activity, (int)(width / density));
        if (size.equals(AdSize.INVALID)) return;
        AdView view = new AdView(activity);
        banner = view;
        view.setAdUnitId(bannerId);
        view.setAdSize(size);
        view.setVisibility(View.INVISIBLE);
        activity.addContentView(view, new FrameLayout.LayoutParams(
            ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT,
            Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL));
        view.setAdListener(new AdListener() {
            @Override public void onAdLoaded() {
                if (view != banner) return;
                height = size.getHeightInPixels(activity) + Math.round(12 * density);
                send("AdsHeight", String.valueOf(height));
                Log.i(TAG, "Banner loaded");
            }
            @Override public void onAdImpression() { Log.i(TAG, "Banner impression"); }
            @Override public void onAdFailedToLoad(LoadAdError error) {
                if (view != banner) return;
                Log.w(TAG, "Banner: " + error.getMessage());
                ui.postDelayed(() -> {
                    if (banner != view || height != 0) return;
                    removeBanner();
                    requestAds();
                }, 60000);
            }
        });
        view.loadAd(new AdRequest.Builder().build());
    }

    private void preload() {
        final int request = generation;
        loading = true;
        InterstitialAd.load(activity, breakId, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(InterstitialAd result) {
                if (closed || generation != request) return;
                loading = false;
                ad = result;
                loadedAt = SystemClock.elapsedRealtime();
                Log.i(TAG, "Interstitial loaded");
            }
            @Override public void onAdFailedToLoad(LoadAdError error) {
                if (closed || generation != request) return;
                Log.w(TAG, "Interstitial: " + error.getMessage());
                ui.postDelayed(() -> {
                    if (generation != request) return;
                    loading = false;
                    requestAds();
                }, 60000);
            }
        });
    }

    public void showBreak() {
        ui.post(() -> {
            InterstitialAd current = ad;
            ad = null;
            if (!allowed() || current == null || SystemClock.elapsedRealtime() - loadedAt >= 3600000) {
                send("AdsFinished", "0");
                requestAds();
                return;
            }
            current.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdShowedFullScreenContent() { Log.i(TAG, "Interstitial shown"); }
                @Override public void onAdDismissedFullScreenContent() {
                    Log.i(TAG, "Interstitial dismissed");
                    send("AdsFinished", "1");
                    requestAds();
                }
                @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                    Log.w(TAG, "Show failed: " + error.getMessage());
                    send("AdsFinished", "0");
                    requestAds();
                }
            });
            current.show(activity);
        });
    }

    public void pause(boolean value) {
        ui.post(() -> {
            paused = value;
            if (bannerScreen && banner != null) {
                if (paused) banner.pause();
                else banner.resume();
            }
            if (!paused) requestAds();
        });
    }

    public void destroy() {
        ui.post(() -> {
            closed = true;
            ui.removeCallbacksAndMessages(null);
            ad = null;
            removeBanner();
        });
    }
}
