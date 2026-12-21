using GameUp.SDK.Editor.Setup;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GameUp.SDK.Editor
{
    /// <summary>In kết quả <see cref="GameUpProjectHealthCheck"/> trước khi build. Chỉ cảnh báo, không chặn build.</summary>
    public class GameUpHealthBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            if (target != BuildTarget.Android && target != BuildTarget.iOS) return;

            foreach (var issue in GameUpProjectHealthCheck.Collect(target == BuildTarget.iOS))
            {
                if (issue.Severity == ConfigIssueSeverity.Info) continue;
                Debug.LogWarning($"[GameUpSDK] {issue.Title}: {issue.Message}\n→ {issue.Fix}", issue.Target);
            }
        }
    }
}
