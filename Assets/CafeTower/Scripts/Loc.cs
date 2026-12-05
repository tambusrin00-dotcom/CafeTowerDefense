using System;
using UnityEngine;

namespace CafeTowerDefense
{
    public enum Lang { Ko, En, Zh, Ja }

    /// <summary>
    /// 화면 언어 (한국어 · English · 简体中文 · 日本語).
    /// 처음 실행할 때: Android는 휴대폰 언어 설정을 따르고(지원하지 않는 언어면 영어), 그 외(에디터·PC)는 한국어.
    /// 시작 화면에서 고른 언어는 저장되어 다음 실행부터 그 언어로 시작함.
    /// </summary>
    public static class L
    {
        const string PrefKey = "language";

        public static readonly Lang[] All = { Lang.Ko, Lang.En, Lang.Zh, Lang.Ja };
        /// <summary>언어 선택 버튼에 쓰는 이름 (각 언어로 표기)</summary>
        public static readonly string[] NativeNames = { "한국어", "English", "中文", "日本語" };

        static bool loaded;
        static Lang current;

        public static Lang Current
        {
            get
            {
                if (!loaded) Load();
                return current;
            }
        }

        static void Load()
        {
            loaded = true;
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            current = saved >= 0 && saved < All.Length ? (Lang)saved : DefaultLanguage();
        }

        /// <summary>저장된 선택이 없을 때의 언어</summary>
        public static Lang DefaultLanguage()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Korean: return Lang.Ko;
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return Lang.Zh;
                case SystemLanguage.Japanese: return Lang.Ja;
                default: return Lang.En;
            }
#else
            return Lang.Ko;
#endif
        }

        public static void Set(Lang lang)
        {
            loaded = true;
            current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
        }

        /// <summary>현재 언어에 맞는 문장을 고름</summary>
        public static string T(string ko, string en, string zh, string ja)
        {
            switch (Current)
            {
                case Lang.En: return en;
                case Lang.Zh: return zh;
                case Lang.Ja: return ja;
                default: return ko;
            }
        }

        /// <summary>언어별 배열 [ko, en, zh, ja] 중 현재 언어 것</summary>
        public static T Pick<T>(T[] perLang) => perLang[(int)Current];

        /// <summary>목록 구분자 (한·영 ", " / 중·일 "、")</summary>
        public static string ListSep => Current == Lang.Zh || Current == Lang.Ja ? "、" : ", ";
    }
}
