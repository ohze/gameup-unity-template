package com.gameup.ads;

import android.app.Activity;
import android.util.Log;

import com.google.android.ump.ConsentDebugSettings;
import com.google.android.ump.ConsentForm;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.FormError;
import com.google.android.ump.UserMessagingPlatform;
import com.unity3d.player.UnityPlayer;

/**
 * Luồng UMP (GDPR consent) chạy trọn trong Java, báo kết quả về C# bằng UnitySendMessage.
 *
 * Vì sao không dùng thẳng plugin UMP của GMA Unity (GoogleMobileAds.Ump):
 * plugin đó gọi ngược vào C# qua AndroidJavaProxy, và UnityConsentForm bắn
 * onConsentFormDismissed trên một Thread Java MỚI, đồng thời UI thread đang chạy một
 * AndroidJavaRunnable của C#. Hai thread lạ cùng attach vào IL2CPP một lúc chính là
 * pattern ANR "nativeProxyInvoke" thấy trên Play Console (7/9 mẫu, chủ yếu Android 8–9).
 *
 * Ở đây không có thread Java nào chạm vào IL2CPP: listener của UMP chạy trên UI thread,
 * chỉ gọi UnitySendMessage — hàm native này chỉ XẾP HÀNG message, Unity xử lý nó ở
 * vòng lặp kế tiếp của UnityMain. UI thread không bao giờ phải chờ C#.
 *
 * Payload gửi về: "<canRequestAds 0|1>|<thông báo lỗi, rỗng nếu thành công>".
 */
public final class GameUpConsent {
    private static final String TAG = "GameUpConsent";

    private GameUpConsent() { }

    /** requestConsentInfoUpdate → loadAndShowConsentFormIfRequired; luôn gửi đúng MỘT message về. */
    public static void requestConsent(final Activity activity, final String receiver, final String method,
                                      final boolean debugEea, final String testDeviceIdsCsv) {
        if (activity == null) {
            send(receiver, method, false, "activity null");
            return;
        }

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    final ConsentInformation info = UserMessagingPlatform.getConsentInformation(activity);
                    info.requestConsentInfoUpdate(activity, buildParams(activity, debugEea, testDeviceIdsCsv),
                            new ConsentInformation.OnConsentInfoUpdateSuccessListener() {
                                @Override
                                public void onConsentInfoUpdateSuccess() {
                                    showFormIfRequired(activity, info, receiver, method);
                                }
                            },
                            new ConsentInformation.OnConsentInfoUpdateFailureListener() {
                                @Override
                                public void onConsentInfoUpdateFailure(FormError error) {
                                    // Lỗi update thường do mạng lúc cold start; consent lưu từ phiên trước
                                    // vẫn hiệu lực nên vẫn đọc canRequestAds() thật thay vì gán false.
                                    send(receiver, method, info.canRequestAds(), "update: " + describe(error));
                                }
                            });
                } catch (Throwable t) {
                    send(receiver, method, safeCanRequestAds(activity), "exception: " + t);
                }
            }
        });
    }

    /** Mở lại form cho user đổi lựa chọn (nút "Quản lý quyền riêng tư" trong Settings). */
    public static void showPrivacyOptionsForm(final Activity activity, final String receiver, final String method) {
        if (activity == null) {
            send(receiver, method, false, "activity null");
            return;
        }

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    UserMessagingPlatform.showPrivacyOptionsForm(activity, new ConsentForm.OnConsentFormDismissedListener() {
                        @Override
                        public void onConsentFormDismissed(FormError error) {
                            send(receiver, method, safeCanRequestAds(activity), error == null ? "" : describe(error));
                        }
                    });
                } catch (Throwable t) {
                    send(receiver, method, safeCanRequestAds(activity), "exception: " + t);
                }
            }
        });
    }

    /** Đọc trạng thái đã cache (SharedPreferences) — rẻ, gọi được từ thread Unity. */
    public static boolean canRequestAds(Activity activity) {
        return safeCanRequestAds(activity);
    }

    public static boolean isPrivacyOptionsRequired(Activity activity) {
        if (activity == null) return false;
        try {
            return UserMessagingPlatform.getConsentInformation(activity).getPrivacyOptionsRequirementStatus()
                    == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        } catch (Throwable t) {
            Log.w(TAG, "isPrivacyOptionsRequired failed", t);
            return false;
        }
    }

    public static void reset(Activity activity) {
        if (activity == null) return;
        try {
            UserMessagingPlatform.getConsentInformation(activity).reset();
        } catch (Throwable t) {
            Log.w(TAG, "reset failed", t);
        }
    }

    private static void showFormIfRequired(final Activity activity, final ConsentInformation info,
                                           final String receiver, final String method) {
        if (activity.isFinishing() || activity.isDestroyed()) {
            send(receiver, method, info.canRequestAds(), "activity finishing");
            return;
        }

        try {
            UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity, new ConsentForm.OnConsentFormDismissedListener() {
                @Override
                public void onConsentFormDismissed(FormError error) {
                    send(receiver, method, info.canRequestAds(), error == null ? "" : "form: " + describe(error));
                }
            });
        } catch (Throwable t) {
            send(receiver, method, info.canRequestAds(), "exception: " + t);
        }
    }

    private static ConsentRequestParameters buildParams(Activity activity, boolean debugEea, String testDeviceIdsCsv) {
        ConsentRequestParameters.Builder builder = new ConsentRequestParameters.Builder();
        if (!debugEea) return builder.build();

        ConsentDebugSettings.Builder debug = new ConsentDebugSettings.Builder(activity)
                .setDebugGeography(ConsentDebugSettings.DebugGeography.DEBUG_GEOGRAPHY_EEA);
        if (testDeviceIdsCsv != null) {
            for (String id : testDeviceIdsCsv.split(",")) {
                String trimmed = id.trim();
                if (!trimmed.isEmpty()) debug.addTestDeviceHashedId(trimmed);
            }
        }
        return builder.setConsentDebugSettings(debug.build()).build();
    }

    private static boolean safeCanRequestAds(Activity activity) {
        if (activity == null) return false;
        try {
            return UserMessagingPlatform.getConsentInformation(activity).canRequestAds();
        } catch (Throwable t) {
            Log.w(TAG, "canRequestAds failed", t);
            return false;
        }
    }

    private static String describe(FormError error) {
        return error == null ? "unknown" : error.getErrorCode() + " " + error.getMessage();
    }

    private static void send(String receiver, String method, boolean canRequestAds, String error) {
        String payload = (canRequestAds ? "1|" : "0|") + (error == null ? "" : error);
        try {
            UnityPlayer.UnitySendMessage(receiver, method, payload);
        } catch (Throwable t) {
            Log.e(TAG, "UnitySendMessage failed: " + payload, t);
        }
    }
}
