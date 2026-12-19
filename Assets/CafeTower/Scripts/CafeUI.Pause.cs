using UnityEngine;
using UnityEngine.UI;

namespace CafeTowerDefense
{
    /// <summary>
    /// 정지 버튼으로 여는 일시정지 팝업(재개·랭킹·새 영업·설정)과, 배속 버튼으로 여는 배속 선택 메뉴.
    /// 일시정지 팝업은 따로 상태를 두지 않고 배속 0(정지)이면 늘 보임.
    /// </summary>
    public partial class CafeUI
    {
        // ------------------------------------------------------------------ 일시정지 팝업

        GameObject pauseRoot;
        CanvasGroup pauseGroup;
        RectTransform pauseCard;
        float pauseAge;

        public bool ShowPause => app.Speed == 0 && !ShowTitle;

        void BuildPause(Transform canvasRoot)
        {
            var root = Ui.RT("Pause", canvasRoot);
            Ui.Stretch(root);
            pauseRoot = root.gameObject;
            pauseGroup = pauseRoot.AddComponent<CanvasGroup>();

            // 배경은 뒤쪽 입력만 막음 (실수로 건드려 게임이 다시 흐르지 않게 눌러도 닫히지 않음)
            var backdrop = Ui.Img(root, new Color(0f, 0f, 0f, 0.6f), null, "Backdrop");
            Ui.Stretch(backdrop.rectTransform);

            var card = Ui.Img(root, Theme.Panel, Ui.Round, "Card");
            pauseCard = card.rectTransform;
            Ui.Center(pauseCard, new Vector2(460, 0));
            Ui.V(card.gameObject, Ui.Pad(36, 36, 30, 32), 14, TextAnchor.UpperCenter);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var edge = card.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Alpha(Theme.Gold, 0.35f);
            edge.effectDistance = new Vector2(2f, -2f);

            var title = Ui.Txt(card.transform, L.T("일시정지", "Paused", "已暂停", "一時停止"), 36, Theme.Gold, true, TextAnchor.MiddleCenter);
            Ui.Shadowed(title, 0.5f, 2f);
            Ui.Divider(card.transform);
            Ui.Gap(card.transform, 2);

            Ui.Button(card.transform, L.T("재개", "Resume", "继续", "再開"), Theme.BtnGreen, app.Resume, null, 26, 72);
            Ui.Button(card.transform, L.T("랭킹", "Ranking", "排行", "ランキング"), Theme.BtnGold, () => ShowRanking = true, null, 26, 72);
            Ui.Button(card.transform, NewGameText, Theme.BtnNeutral, AskNewGame, null, 26, 72);
            Ui.Button(card.transform, OptionsText, Theme.BtnNeutral, OpenOptions, null, 26, 72);
            pauseRoot.SetActive(false);
        }

        static string NewGameText => L.T("새 영업", "New Game", "重新营业", "新規営業");

        void AskNewGame()
        {
            if (G.IsOver)
            {
                StartNewGame(); // 이미 끝난 판은 잃을 것이 없음
                return;
            }
            AskConfirm(L.T("새 영업을 시작할까요?", "Start a new game?", "要重新开始营业吗？", "新しく営業を始めますか？"),
                L.T($"지금 영업(웨이브 {G.Wave})은 기록에 남지 않고\n처음부터 다시 시작해요.",
                    $"This game (wave {G.Wave}) won't be recorded\nand you'll start over.",
                    $"本次营业（第{G.Wave}波）不会留下记录，\n将从头开始。",
                    $"今回の営業（ウェーブ {G.Wave}）は記録に残らず、\n最初から始まります。"),
                L.T("새로 시작", "Start Over", "重新开始", "最初から"), StartNewGame);
        }

        void UpdatePause(float dt)
        {
            bool show = ShowPause;
            if (pauseRoot.activeSelf != show)
            {
                pauseRoot.SetActive(show);
                pauseAge = 0f;
            }
            if (!show) return;
            // 위에 다른 창이 열려 있는 동안 카드는 숨겨 두고, 그 창을 닫으면 다시 보임
            bool card = !ShowRanking && !ShowOptions && !ShowConfirm;
            if (pauseCard.gameObject.activeSelf != card) pauseCard.gameObject.SetActive(card);
            pauseAge += dt;
            float k = Ui.EaseOut(pauseAge / 0.18f);
            pauseGroup.alpha = k;
            pauseCard.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, k);
        }

        // ------------------------------------------------------------------ 배속 선택 메뉴

        RectTransform speedMenuRoot, speedMenuCard;

        public bool ShowSpeedMenu => speedMenuRoot != null && speedMenuRoot.gameObject.activeSelf;

        void BuildSpeedMenu(Transform canvasRoot)
        {
            speedMenuRoot = Ui.RT("SpeedMenu", canvasRoot);
            Ui.Stretch(speedMenuRoot);

            // 바깥(투명)을 누르면 닫힘
            var backdrop = Ui.Img(speedMenuRoot, Color.clear, null, "Backdrop");
            Ui.Stretch(backdrop.rectTransform);
            var close = backdrop.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(CloseSpeedMenu);

            const float w = 92f, h = 62f, gap = 8f;
            const int pad = 12;
            int n = CafeApp.SpeedLevels.Length;
            var card = Ui.Img(speedMenuRoot, Theme.CardHi, Ui.Round, "Card");
            speedMenuCard = card.rectTransform;
            Ui.Center(speedMenuCard, new Vector2(w * n + gap * (n - 1) + pad * 2, h + pad * 2));
            Ui.H(card.gameObject, Ui.Pad(pad), gap, TextAnchor.MiddleCenter, true);
            var edge = card.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.Alpha(Theme.Gold, 0.35f);
            edge.effectDistance = new Vector2(2f, -2f);

            foreach (int level in CafeApp.SpeedLevels)
            {
                int sp = level;
                var b = Ui.Button(card.transform, $"{sp}x", Theme.BtnNeutral, () =>
                {
                    app.SetSpeed(sp);
                    CloseSpeedMenu();
                }, null, 24, h);
                b.DynColor = () => app.PlaySpeed == sp ? Theme.BtnBlue : Theme.BtnNeutral;
            }
            speedMenuRoot.gameObject.SetActive(false);
        }

        /// <summary>누른 배속 버튼 옆에 메뉴를 띄움: 패널에서는 버튼 위, 간략 버튼 열에서는 버튼 왼쪽.</summary>
        void OpenSpeedMenu(RectTransform button, bool compact)
        {
            var r = button.rect;
            var edge = compact ? new Vector2(r.xMin - 14f, r.center.y) : new Vector2(r.center.x, r.yMax + 10f);
            speedMenuCard.pivot = compact ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 0f);
            speedMenuCard.anchoredPosition = speedMenuRoot.InverseTransformPoint(button.TransformPoint(edge));
            speedMenuRoot.gameObject.SetActive(true);
        }

        public void CloseSpeedMenu()
        {
            if (speedMenuRoot != null) speedMenuRoot.gameObject.SetActive(false);
        }
    }
}
