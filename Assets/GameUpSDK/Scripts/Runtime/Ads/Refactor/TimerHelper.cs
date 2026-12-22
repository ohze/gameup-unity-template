using System;
using System.Collections;
using GameUp.Core;
using UnityEngine;

namespace GameUp.SDK
{
    public class TimerHelper : MonoSingleton<TimerHelper>
    {
        // Phải sống xuyên scene: Destroy theo scene loading là mất hết coroutine đang chờ — lệnh preload rải
        // chậm, backoff load lại, chờ reward tới muộn — và format đó không có ad.
        protected override bool IsPersistent => true;

        public static void Schedule(float time, Action callback)
        {
            Instance.StartCoroutine(Instance.IESchedule(time, callback));
        }

        private IEnumerator IESchedule(float time, Action callback)
        {
            // Realtime, KHÔNG theo Time.timeScale: retry load ads phải chạy cả khi game đang
            // pause (timeScale = 0), nếu không thì ad sẽ không bao giờ được nạp lại.
            yield return new WaitForSecondsRealtime(time);
            callback?.Invoke();
        }
    }
}