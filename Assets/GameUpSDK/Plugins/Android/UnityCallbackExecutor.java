package com.gameup.ads;

import android.util.Log;

import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Một thread nền DUY NHẤT để gọi callback AndroidJavaProxy (C#) từ các bridge native ad.
 *
 * Vì sao: gọi proxy C# là chui vào IL2CPP. Nếu gọi ngay trên UI thread, UI thread phải chờ IL2CPP
 * (GC stop-the-world, lock nội bộ khi UnityMain đang load scene...) → đơ input → ANR. Nếu mỗi
 * callback một new Thread như plugin GMA, mỗi thread phải attach vào IL2CPP lần đầu và nhiều thread
 * attach cùng lúc chính là pattern "nativeProxyInvoke" trên Play Console.
 *
 * Một thread cố định: attach IL2CPP đúng một lần rồi giữ nguyên, callback giữ đúng thứ tự,
 * UI thread chỉ xếp việc rồi đi tiếp. Phía C# vốn đã đẩy mọi thứ qua MainThreadDispatcher nên
 * không cần chạy callback trên UI thread.
 */
public final class UnityCallbackExecutor {
    private static final String TAG = "GameUpCallback";

    private static final ExecutorService EXECUTOR = Executors.newSingleThreadExecutor(r -> {
        Thread t = new Thread(r, "GameUp-UnityCallback");
        t.setDaemon(true);
        return t;
    });

    private UnityCallbackExecutor() { }

    public static void post(final Runnable callback) {
        EXECUTOR.execute(() -> {
            try {
                callback.run();
            } catch (Throwable t) {
                // Không để exception phía C# giết thread chung (mọi callback sau sẽ chết theo).
                Log.e(TAG, "Unity callback failed", t);
            }
        });
    }
}
