using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GameUp.SDK.Tests
{
    /// <summary>
    /// Lệnh hẹn giờ của ads (rải preload, backoff load lại) phải sống qua lúc đổi scene: game nào cũng
    /// rời scene loading ngay sau khi ads init, mất lệnh ở đó là format đó không có ad cả phiên.
    /// </summary>
    public class TimerHelperSceneChangeTests
    {
        // Static chứ không phải biến cục bộ: closure của iterator không sống qua domain reload khi vào Play.
        private static bool _invoked;

        [UnityTest]
        public IEnumerator Schedule_SceneUnloadedWhilePending_StillInvokesCallback()
        {
            yield return new EnterPlayMode();

            _invoked = false;
            Scene oldScene = SceneManager.GetActiveScene();
            TimerHelper.Schedule(0.5f, MarkInvoked);

            SceneManager.SetActiveScene(SceneManager.CreateScene("TimerHelperNextScene"));
            yield return SceneManager.UnloadSceneAsync(oldScene);

            float deadline = Time.realtimeSinceStartup + 3f;
            while (!_invoked && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsFalse(oldScene.isLoaded, "Scene cũ phải được unload thì test mới có nghĩa.");
            Assert.IsTrue(_invoked, "Đổi scene làm mất lệnh hẹn giờ của ads.");

            yield return new ExitPlayMode();
        }

        private static void MarkInvoked() => _invoked = true;
    }
}
