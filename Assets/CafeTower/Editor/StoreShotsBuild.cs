using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CafeTowerDefense.EditorTools
{
    /// <summary>
    /// Play 스토어 스크린샷 촬영용 PC(Windows) 빌드. 만든 exe를
    /// `CafeShots.exe -storeshots &lt;폴더&gt; -popupwindow -screen-width 1920 -screen-height 1080` 로 실행하면
    /// 4개 언어 스크린샷을 찍고 스스로 종료함 (CafeApp.StoreShots).
    /// 명령줄: Unity.exe -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod CafeTowerDefense.EditorTools.StoreShotsBuild.BuildWindows
    /// </summary>
    public static class StoreShotsBuild
    {
        [MenuItem("Cafe/스토어 스크린샷용 PC 빌드")]
        public static void BuildWindows()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string exe = Path.Combine(root, "Builds", "StoreShots", "CafeShots.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"[StoreShotsBuild] {report.summary.result} → {exe}");
            if (Application.isBatchMode && !ok) EditorApplication.Exit(1);
        }
    }
}
