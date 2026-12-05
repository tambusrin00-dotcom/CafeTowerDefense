using System;
using UnityEngine;

namespace CafeTowerDefense
{
    /// <summary>기록을 다운로드 링크와 함께 공유. Android는 시스템 공유창, 그 외에는 클립보드 복사.</summary>
    public static class ScoreShare
    {
        public const string StoreUrl = "https://play.google.com/store/apps/details?id=com.tambusrin.cafetowerdefense";

        public static string BuildText(RunRecord r)
        {
            string dmg = RunRecords.FormatNumber(r.BossDamage), coins = RunRecords.FormatNumber(r.Coins);
            string bt = RunRecords.FormatTime(r.BossTime), tt = RunRecords.FormatTime(r.TotalTime);
            switch (L.Current)
            {
                case Lang.En:
                    return "☕ My best record in Cafe Tower Defense\n\n" +
                           $"🏆 {(r.Victory ? "Final boss defeated!" : $"Reached wave {r.Wave}")}\n" +
                           $"⚔️ Boss damage {dmg}\n" +
                           $"⏱️ Boss time {bt} · Total time {tt}\n" +
                           $"🍰 Desserts left {r.Desserts} · 🪙 Coins {coins}\n\n" +
                           "Can you beat this record?\n" +
                           $"👉 {StoreUrl}";
                case Lang.Zh:
                    return "☕ 我在咖啡塔防中的最佳记录\n\n" +
                           $"🏆 {(r.Victory ? "击败最终BOSS！" : $"到达第{r.Wave}波")}\n" +
                           $"⚔️ BOSS伤害 {dmg}\n" +
                           $"⏱️ BOSS用时 {bt} · 总用时 {tt}\n" +
                           $"🍰 剩余甜点 {r.Desserts} · 🪙 金币 {coins}\n\n" +
                           "你能打破这个记录吗？\n" +
                           $"👉 {StoreUrl}";
                case Lang.Ja:
                    return "☕ カフェタワーディフェンス 自己ベスト\n\n" +
                           $"🏆 {(r.Victory ? "ラスボス撃破！" : $"ウェーブ {r.Wave} 到達")}\n" +
                           $"⚔️ ボスダメージ {dmg}\n" +
                           $"⏱️ ボス時間 {bt} · 総時間 {tt}\n" +
                           $"🍰 残りのデザート {r.Desserts} · 🪙 コイン {coins}\n\n" +
                           "この記録、超えられる？\n" +
                           $"👉 {StoreUrl}";
                default:
                    return "☕ 카페 타워 디펜스 내 1등 기록\n\n" +
                           $"🏆 {(r.Victory ? "최종 보스 격파!" : $"{r.Wave} 웨이브 도달")}\n" +
                           $"⚔️ 보스 피해 {dmg}\n" +
                           $"⏱️ 보스 시간 {bt} · 총 시간 {tt}\n" +
                           $"🍰 남은 디저트 {r.Desserts} · 🪙 코인 {coins}\n\n" +
                           "이 기록, 깰 수 있어요?\n" +
                           $"👉 {StoreUrl}";
            }
        }

        /// <returns>공유창을 열었으면 true, 대신 클립보드에 복사했으면 false</returns>
        public static bool Share(RunRecord r)
        {
            string text = BuildText(r);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                OpenAndroidShare(text);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ScoreShare] 공유창을 열지 못했어요: " + e.Message);
            }
#endif
            GUIUtility.systemCopyBuffer = text;
            return false;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void OpenAndroidShare(string text)
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            {
                intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND")).Dispose();
                intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_SUBJECT"),
                    L.T("카페 타워 디펜스 1등 기록", "My best Cafe Tower Defense record", "咖啡塔防最佳记录", "カフェタワーディフェンス 自己ベスト")).Dispose();
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text).Dispose();
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, L.T("1등 기록 공유하기", "Share your best record", "分享最佳记录", "ベスト記録をシェア")))
                    UnityEngine.Android.AndroidApplication.currentActivity.Call("startActivity", chooser);
            }
        }
#endif
    }
}
