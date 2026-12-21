package com.plugins.nativebridge;

import android.app.Activity;
import android.view.Gravity;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.TextView;
import com.google.android.gms.ads.AdLoader;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.nativead.MediaView;
import com.google.android.gms.ads.nativead.NativeAd;
import com.google.android.gms.ads.nativead.NativeAdView;

import com.gameup.ads.UnityCallbackExecutor;

import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

public class UnityNativeFullScreen {

    public interface INativeAdCallback {
        void onAdLoaded(); void onAdFailedToLoad(String error); void onAdClosed();
        void onAdPaid(double value, String currency); void onLog(String message);
    }

    // Map được đọc/ghi từ cả thread Unity (loadAd/isAdLoaded) lẫn UI thread (callback AdLoader, showAd)
    // nên phải là ConcurrentHashMap. Lưu ý: ConcurrentHashMap ném NPE khi key null → luôn kiểm tra key.
    private static final Map<String, NativeAd> loadedAdsMap = new ConcurrentHashMap<>();
    private static final Map<String, Boolean> loadingStatesMap = new ConcurrentHashMap<>();
    private static final Map<String, INativeAdCallback> callbacksMap = new ConcurrentHashMap<>();

    // Ba field dưới chỉ được đụng tới trên UI thread (showAd/hideAd/renderFullScreenAd).
    private static View mainContainer;
    private static NativeAd currentShowingAd = null;
    private static String currentShowingUnitId = null;
    private static volatile int ctaClickRate = 100;

    private static void sendLog(String unitId, final String msg) {
        String key = unitId != null ? unitId : currentShowingUnitId;
        if (key == null) return;
        final INativeAdCallback cb = callbacksMap.get(key);
        if (cb != null) UnityCallbackExecutor.post(() -> cb.onLog(msg));
    }

    public static void setCtaClickRate(int rate) { ctaClickRate = Math.max(0, Math.min(100, rate)); }

    public static void loadAd(final Activity activity, final String adUnitId, final INativeAdCallback callback) {
        if (activity == null || adUnitId == null || callback == null) return;
        callbacksMap.put(adUnitId, callback);
        if (loadedAdsMap.containsKey(adUnitId) || Boolean.TRUE.equals(loadingStatesMap.get(adUnitId))) return;

        loadingStatesMap.put(adUnitId, true);
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                com.google.android.gms.ads.nativead.NativeAdOptions adOptions = 
                    new com.google.android.gms.ads.nativead.NativeAdOptions.Builder()
                        .setAdChoicesPlacement(com.google.android.gms.ads.nativead.NativeAdOptions.ADCHOICES_TOP_LEFT)
                        .build();

                AdLoader adLoader = new AdLoader.Builder(activity, adUnitId)
                    .forNativeAd(new NativeAd.OnNativeAdLoadedListener() {
                        @Override
                        public void onNativeAdLoaded(NativeAd nativeAd) {
                            loadedAdsMap.put(adUnitId, nativeAd);
                            loadingStatesMap.put(adUnitId, false);
                            
                            nativeAd.setOnPaidEventListener(new com.google.android.gms.ads.OnPaidEventListener() {
                                @Override
                                public void onPaidEvent(com.google.android.gms.ads.AdValue adValue) {
                                    final INativeAdCallback cb = callbacksMap.get(adUnitId);
                                    final double value = adValue.getValueMicros() / 1000000d;
                                    final String currency = adValue.getCurrencyCode();
                                    if (cb != null) UnityCallbackExecutor.post(() -> cb.onAdPaid(value, currency));
                                }
                            });
                            final INativeAdCallback cb = callbacksMap.get(adUnitId);
                            if (cb != null) UnityCallbackExecutor.post(cb::onAdLoaded);
                        }
                    })
                    .withAdListener(new AdListener() {
                        @Override
                        public void onAdFailedToLoad(LoadAdError adError) {
                            super.onAdFailedToLoad(adError);
                            loadingStatesMap.put(adUnitId, false);
                            final INativeAdCallback cb = callbacksMap.get(adUnitId);
                            final String error = adError.getMessage();
                            if (cb != null) UnityCallbackExecutor.post(() -> cb.onAdFailedToLoad(error));
                        }
                        @Override
                        public void onAdClicked() {
                            super.onAdClicked();
                            if (mainContainer != null) {
                                mainContainer.postDelayed(new Runnable() {
                                    @Override
                                    public void run() { hideAd(activity); }
                                }, 1500);
                            }
                        }
                    })
                    .withNativeAdOptions(adOptions)
                    .build();
                adLoader.loadAd(new AdRequest.Builder().build());
            }
        });
    }

    public static boolean isAdLoaded(String adUnitId) { return adUnitId != null && loadedAdsMap.containsKey(adUnitId); }

    public static void showAd(final Activity activity, final String adUnitId) {
        if (activity == null || adUnitId == null) return;

        // Kiểm tra + lấy ad phải nằm CÙNG trên UI thread. Trước đây containsKey chạy ở thread Unity còn
        // remove chạy ở UI thread → gọi showAd 2 lần liền thì lần 2 remove ra null và NPE tại getHeadline().
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (mainContainer != null) {
                    // Đang hiện một ad khác: bỏ qua, KHÔNG gọi onAdClosed (ad đang hiện vẫn sẽ tự close).
                    sendLog(adUnitId, "showAd skipped: another full-screen native ad is showing");
                    return;
                }

                currentShowingUnitId = adUnitId;

                if (activity.isFinishing() || activity.isDestroyed()) {
                    sendLog(adUnitId, "showAd skipped: activity finishing/destroyed");
                    hideAd(activity);
                    return;
                }

                NativeAd ad = loadedAdsMap.remove(adUnitId);
                if (ad == null) {
                    sendLog(adUnitId, "showAd skipped: ad not loaded (null)");
                    hideAd(activity);
                    return;
                }

                currentShowingAd = ad;
                try {
                    if (!renderFullScreenAd(activity, ad)) {
                        sendLog(adUnitId, "showAd failed: missing layout/view resources");
                        hideAd(activity);
                    }
                } catch (Exception e) {
                    sendLog(adUnitId, "showAd failed: " + e);
                    hideAd(activity);
                }
            }
        });
    }

    /** @return false nếu thiếu resource layout/view bắt buộc; ad chưa được gắn vào màn hình. */
    private static boolean renderFullScreenAd(final Activity activity, final NativeAd nativeAd) {
        int layoutId = activity.getResources().getIdentifier("gameup_native_fullscreen", "layout", activity.getPackageName());
        if (layoutId == 0) return false;
        mainContainer = LayoutInflater.from(activity).inflate(layoutId, null);

        int safeLeft = 0, safeRight = 0, safeTop = 0, safeBottom = 0;
        if (android.os.Build.VERSION.SDK_INT >= android.os.Build.VERSION_CODES.P) {
            WindowInsets insets = activity.getWindow().getDecorView().getRootWindowInsets();
            if (insets != null) {
                if (insets.getDisplayCutout() != null) {
                    safeLeft = insets.getDisplayCutout().getSafeInsetLeft();
                    safeRight = insets.getDisplayCutout().getSafeInsetRight();
                    safeTop = insets.getDisplayCutout().getSafeInsetTop();
                    safeBottom = insets.getDisplayCutout().getSafeInsetBottom();
                }
                safeTop = Math.max(safeTop, insets.getSystemWindowInsetTop());
                safeBottom = Math.max(safeBottom, insets.getSystemWindowInsetBottom());
            }
        }
        mainContainer.setPadding(safeLeft, safeTop, safeRight, safeBottom);

        NativeAdView adView = mainContainer.findViewById(activity.getResources().getIdentifier("native_ad_view", "id", activity.getPackageName()));
        MediaView mediaView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_media", "id", activity.getPackageName()));
        TextView headlineView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_headline", "id", activity.getPackageName()));
        TextView bodyView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_body", "id", activity.getPackageName()));
        Button ctaView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_call_to_action", "id", activity.getPackageName()));
        ImageView iconView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_app_icon", "id", activity.getPackageName()));
        com.google.android.gms.ads.nativead.AdChoicesView adChoicesView = mainContainer.findViewById(activity.getResources().getIdentifier("ad_choices", "id", activity.getPackageName()));

        if (adView == null || headlineView == null || bodyView == null || ctaView == null || iconView == null) return false;

        adView.setMediaView(mediaView);
        adView.setHeadlineView(headlineView);
        adView.setBodyView(bodyView);
        adView.setCallToActionView(ctaView);
        adView.setIconView(iconView);
        adView.setAdChoicesView(adChoicesView);

        String headline = nativeAd.getHeadline();
        headlineView.setText(headline != null ? headline : "");
        if (nativeAd.getBody() != null) { bodyView.setVisibility(View.VISIBLE); bodyView.setText(nativeAd.getBody()); } else bodyView.setVisibility(View.GONE);
        if (nativeAd.getCallToAction() != null) { ctaView.setVisibility(View.VISIBLE); ctaView.setText(nativeAd.getCallToAction()); } else ctaView.setVisibility(View.INVISIBLE);
        if (nativeAd.getIcon() != null) { iconView.setVisibility(View.VISIBLE); iconView.setImageDrawable(nativeAd.getIcon().getDrawable()); } else iconView.setVisibility(View.GONE);

        // =========================================================================
        // THIẾT KẾ CĂN CHỈNH SÁT MÉP ADCHOICES
        // =========================================================================
        float density = activity.getResources().getDisplayMetrics().density;
        
        TextView adBadge = new TextView(activity);
        adBadge.setText("Ad");
        adBadge.setTextColor(android.graphics.Color.BLACK);
        android.graphics.drawable.GradientDrawable adBg = new android.graphics.drawable.GradientDrawable();
        adBg.setColor(android.graphics.Color.parseColor("#FFCC00"));
        adBg.setCornerRadius(3 * density);
        adBadge.setBackground(adBg);
        adBadge.setTextSize(10);
        adBadge.setTypeface(null, android.graphics.Typeface.BOLD);
        adBadge.setGravity(Gravity.CENTER);
        adBadge.setPadding((int)(4*density), 0, (int)(4*density), 0);

        // Chiều cao fix chuẩn 15dp bằng với icon AdChoices, Y = 0, X = 18dp
        FrameLayout.LayoutParams badgeParams = new FrameLayout.LayoutParams(FrameLayout.LayoutParams.WRAP_CONTENT, (int)(15 * density));
        badgeParams.gravity = Gravity.TOP | Gravity.LEFT;
        badgeParams.setMargins((int)(18 * density), 0, 0, 0);
        adView.addView(adBadge, badgeParams);

        // 2. Chữ Sponsored (Center)
        TextView sponsoredText = new TextView(activity);
        String sponStr = "Sponsored";
        if (nativeAd.getAdvertiser() != null || nativeAd.getStore() != null) {
            String advName = nativeAd.getAdvertiser() != null ? nativeAd.getAdvertiser() : nativeAd.getStore();
            sponStr += " • " + advName;
            if (nativeAd.getAdvertiser() != null) adView.setAdvertiserView(sponsoredText);
            else adView.setStoreView(sponsoredText);
        }
        sponsoredText.setText(sponStr);
        sponsoredText.setTextColor(android.graphics.Color.WHITE);
        sponsoredText.setTextSize(12);
        sponsoredText.setTypeface(null, android.graphics.Typeface.BOLD);
        sponsoredText.setShadowLayer(5, 1, 1, android.graphics.Color.parseColor("#FF000000"));

        // Kéo lên sát đỉnh màn hình (Y = 0)
        FrameLayout.LayoutParams sponParams = new FrameLayout.LayoutParams(FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT);
        sponParams.gravity = Gravity.TOP | Gravity.CENTER_HORIZONTAL;
        sponParams.setMargins(0, (int)(8 * density), 0, 0);
        adView.addView(sponsoredText, sponParams);

        if (adChoicesView != null) {
            adChoicesView.bringToFront();
        }

        ImageView blurBg = mainContainer.findViewById(activity.getResources().getIdentifier("ad_blur_bg", "id", activity.getPackageName()));
        if (blurBg != null && nativeAd.getImages() != null && nativeAd.getImages().size() > 0) {
            try {
                android.graphics.drawable.Drawable drawable = nativeAd.getImages().get(0).getDrawable();
                if (drawable instanceof android.graphics.drawable.BitmapDrawable) {
                    android.graphics.Bitmap bitmap = ((android.graphics.drawable.BitmapDrawable) drawable).getBitmap();
                    int w = Math.round(bitmap.getWidth() * 0.1f);
                    int h = Math.round(bitmap.getHeight() * 0.1f);
                    if (w > 0 && h > 0) {
                        android.graphics.Bitmap scaled = android.graphics.Bitmap.createScaledBitmap(bitmap, w, h, true);
                        blurBg.setImageBitmap(scaled);
                        blurBg.setColorFilter(android.graphics.Color.argb(180, 255, 255, 255)); 
                    }
                }
            } catch (Exception ignored) { }
        }

        int roll = new java.util.Random().nextInt(100);
        boolean enableTrap = (roll < ctaClickRate);

        View btnClose = mainContainer.findViewById(activity.getResources().getIdentifier("btn_close_ad", "id", activity.getPackageName()));

        if (enableTrap) {
            View overlayTrap = new View(activity);
            overlayTrap.setBackgroundColor(android.graphics.Color.TRANSPARENT);
            ((ViewGroup) adView).addView(overlayTrap, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
            overlayTrap.bringToFront();
            
            adView.setCallToActionView(overlayTrap);

            if (btnClose != null) { btnClose.setOnClickListener(null); btnClose.setClickable(false); }
            if (blurBg != null) { blurBg.setOnClickListener(null); blurBg.setClickable(false); }
            mainContainer.setOnClickListener(null);
            adView.setOnClickListener(null);
            
        } else {
            adView.setCallToActionView(ctaView);

            View.OnClickListener normalCloseTrigger = new View.OnClickListener() {
                @Override
                public void onClick(View v) { hideAd(activity); }
            };

            if (btnClose != null) { btnClose.setOnClickListener(normalCloseTrigger); btnClose.bringToFront(); }
            if (blurBg != null) blurBg.setOnClickListener(normalCloseTrigger);
            mainContainer.setOnClickListener(normalCloseTrigger);
        }

        adView.setNativeAd(nativeAd);

        FrameLayout.LayoutParams rootParams = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT);
        activity.addContentView(mainContainer, rootParams);
        return true;
    }

    public static void hideAd(final Activity activity) {
        if (activity == null) return;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                // Luôn reset mainContainer, kể cả khi render lỗi giữa chừng (chưa addContentView → parent null);
                // nếu không, cờ "đang hiện" kẹt vĩnh viễn và mọi lần showAd sau bị bỏ qua.
                if (mainContainer != null && mainContainer.getParent() != null) {
                    ((ViewGroup) mainContainer.getParent()).removeView(mainContainer);
                }
                mainContainer = null;
                if (currentShowingAd != null) {
                    currentShowingAd.destroy();
                    currentShowingAd = null; 
                }
                if (currentShowingUnitId != null) {
                    final INativeAdCallback cb = callbacksMap.get(currentShowingUnitId);
                    if (cb != null) UnityCallbackExecutor.post(cb::onAdClosed);
                    currentShowingUnitId = null;
                }
            }
        });
    }
}