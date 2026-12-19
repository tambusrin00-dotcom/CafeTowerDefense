using UnityEngine;
using UnityEngine.UI;

namespace CafeTowerDefense
{
    /// <summary>시작 화면의 톱니바퀴나 일시정지 팝업에서 여는 설정(옵션) 창: 소리(배경 음악 켬/끔·음량)와 언어. 열려 있는 동안 게임은 멈춤.</summary>
    public partial class CafeUI
    {
        GameObject optionsRoot;
        CanvasGroup optionsGroup;
        RectTransform optionsCard;
        float optionsAge;

        public bool ShowOptions => optionsRoot != null && optionsRoot.activeSelf;

        static string OptionsText => L.T("설정", "Options", "设置", "オプション");

        void BuildOptions(Transform canvasRoot)
        {
            var root = Ui.RT("Options", canvasRoot);
            Ui.Stretch(root);
            optionsRoot = root.gameObject;
            optionsGroup = optionsRoot.AddComponent<CanvasGroup>();

            // 바깥(어두운 배경)을 누르면 닫힘
            var backdrop = Ui.Img(root, new Color(0f, 0f, 0f, 0.6f), null, "Backdrop");
            Ui.Stretch(backdrop.rectTransform);
            var close = backdrop.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(CloseOptions);

            var card = Ui.Img(root, Theme.Panel, Ui.Round, "Card");
            optionsCard = card.rectTransform;
            Ui.Center(optionsCard, new Vector2(640, 0));
            Ui.V(card.gameObject, Ui.Pad(36, 36, 30, 30), 14, TextAnchor.UpperCenter);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var edge = card.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Alpha(Theme.Gold, 0.35f);
            edge.effectDistance = new Vector2(2f, -2f);

            // 제목
            var head = Ui.Row(card.transform, 12, 50);
            Ui.Icon(head, Ui.Gear, Theme.Gold, 38);
            var title = Ui.Txt(head, OptionsText, 34, Theme.Gold, true, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.LE(title, flexW: 1);
            Ui.Shadowed(title, 0.5f, 2f);
            Ui.Divider(card.transform);

            // 소리
            SectionTitle(card.transform, L.T("소리", "Sound", "声音", "サウンド"));
            SoundRow(card.transform, L.T("배경 음악", "Music", "背景音乐", "BGM"), app.Music, null);
            SoundRow(card.transform, L.T("효과음", "Sound FX", "音效", "効果音"), app.Sfx, () => app.Sfx.Touch());

            // 언어 (어느 언어로 되어 있든 찾을 수 있게 영어 이름을 함께 표시)
            Ui.Gap(card.transform, 4);
            SectionTitle(card.transform, L.Current == Lang.En ? "Language" : L.T("언어", "Language", "语言", "言語") + " · Language");
            var langRow = Ui.Row(card.transform, 10, 58, true);
            foreach (var lang in L.All)
            {
                var l = lang;
                var b = Ui.Button(langRow, L.NativeNames[(int)l], Theme.BtnNeutral, () => app.SetLanguage(l), null, 22, 58);
                b.DynColor = () => L.Current == l ? Theme.BtnTeal : Theme.BtnNeutral;
            }

            Ui.Gap(card.transform, 8);
            Ui.Button(card.transform, CloseText, Theme.BtnNeutral, CloseOptions, null, 24, 62);
            optionsRoot.SetActive(false);
        }

        /// <summary>한 줄: 이름 · 음량 [-] 70% [+] · [켬/끔]. preview는 음량을 바꾼 뒤 들려줄 소리.</summary>
        static void SoundRow(Transform parent, string label, ISoundSetting s, System.Action preview)
        {
            var row = Ui.Row(parent, 10, 58);
            RowLabel(row, label);
            var minus = Ui.Button(row, "-", Theme.BtnNeutral, () =>
            {
                s.SetVolumeStep(s.VolumeStep - 1);
                preview?.Invoke();
            }, () => s.On && s.VolumeStep > 1, 28, 58);
            Ui.LE(minus, prefW: 60, minW: 60);
            var vol = Ui.Txt(row, "", 24, Theme.Text, true, TextAnchor.MiddleCenter);
            vol.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.LE(vol, prefW: 78, minW: 78);
            UiTicker.Attach(vol, () =>
            {
                vol.text = $"{s.VolumeStep * 100 / CafeMusic.MaxVolumeStep}%";
                vol.color = s.On ? Theme.Text : Theme.Hint;
            });
            var plus = Ui.Button(row, "+", Theme.BtnNeutral, () =>
            {
                s.SetVolumeStep(s.VolumeStep + 1);
                preview?.Invoke();
            }, () => s.On && s.VolumeStep < CafeMusic.MaxVolumeStep, 28, 58);
            Ui.LE(plus, prefW: 60, minW: 60);

            string on = L.T("켬", "On", "开", "ON"), off = L.T("끔", "Off", "关", "OFF");
            var toggle = Ui.Button(row, on, Theme.BtnPurple, () =>
            {
                s.Toggle();
                if (s.On) preview?.Invoke();
            }, null, 24, 58);
            Ui.LE(toggle, prefW: 104, minW: 104);
            toggle.DynLabel = () => s.On ? on : off;
            toggle.DynColor = () => s.On ? Theme.BtnPurple : Theme.BtnNeutral;
        }

        static void SectionTitle(Transform parent, string text)
        {
            var t = Ui.Txt(parent, text, 21, Theme.Dim, true, TextAnchor.MiddleLeft);
            Ui.LE(t, prefH: 30, minH: 30);
        }

        static void RowLabel(Transform row, string text)
        {
            var t = Ui.Txt(row, text, 24, Theme.Text, false, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.LE(t, flexW: 1);
        }

        /// <summary>톱니바퀴 아이콘만 있는 옵션 버튼</summary>
        ButtonFx GearButton(Transform parent, float height, float iconSize)
        {
            var b = Ui.Button(parent, "", Theme.BtnNeutral, OpenOptions, null, 20, height);
            var face = b.transform.Find("Face");
            var icon = Ui.Img(face, Color.white, Ui.Gear, "Gear");
            icon.raycastTarget = false;
            Ui.Center(icon.rectTransform, Vector2.one * iconSize);
            Ui.Shadowed(icon, 0.35f, 1.5f);
            b.DynColor = () => ShowOptions ? Theme.BtnTeal : Theme.BtnNeutral;
            return b;
        }

        /// <summary>시작 화면 왼쪽 위(차양 아래)의 옵션 버튼</summary>
        void BuildTitleGear()
        {
            var b = GearButton(titleRoot.transform, 0, 44);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(76, 76);
            rt.anchoredPosition = new Vector2(24, -(AwningHeight + 18));
        }

        public void OpenOptions()
        {
            optionsAge = 0f;
            optionsGroup.alpha = 0f;
            optionsRoot.SetActive(true);
            optionsRoot.transform.SetAsLastSibling();
        }

        public void CloseOptions()
        {
            if (optionsRoot != null) optionsRoot.SetActive(false);
        }

        void UpdateOptions(float dt)
        {
            if (!ShowOptions) return;
            optionsAge += dt;
            float k = Ui.EaseOut(optionsAge / 0.18f);
            optionsGroup.alpha = k;
            optionsCard.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, k);
        }

        /// <summary>
        /// 언어를 바꿔 UI를 새로 만든 직후 호출: 게임 중이었으면 시작 화면을 닫고,
        /// 패널 상태를 그대로 두고, 옵션 창을 다시 열어 둠 (애니메이션 없이 바로).
        /// </summary>
        public void RestoreAfterLanguageChange(bool inGame, bool panelVisible)
        {
            if (inGame) titleRoot.SetActive(false);
            PanelVisible = panelVisible;
            panelT = panelVisible ? 1f : 0f;
            OpenOptions();
            optionsAge = 1f;
            optionsGroup.alpha = 1f;
        }
    }
}
