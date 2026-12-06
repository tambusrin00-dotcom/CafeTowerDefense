using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CafeTowerDefense
{
    /// <summary>
    /// Play 스토어 스크린샷 자동 촬영. PC 빌드를 `-storeshots &lt;폴더&gt;` 로 실행하면
    /// 4개 언어마다 시작 화면 · 웨이브 진행 · 보스 웨이브(패널 숨김) · 레시피 창을 찍어 저장하고 종료함.
    /// 기록·저장 파일은 별도 폴더를 쓰므로 실제 기록은 건드리지 않음. Android 빌드에는 들어가지 않음.
    /// </summary>
    public partial class CafeApp
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        static string StoreShotsDir()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-storeshots")
                    return i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.dataPath, "..", "StoreShots");
            return null;
        }

        static bool StoreShotsRequested => StoreShotsDir() != null;

        void StartStoreShotsIfRequested()
        {
            string dir = StoreShotsDir();
            if (dir != null) StartCoroutine(StoreShots(dir));
        }

        IEnumerator StoreShots(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var log = new List<string>();
            yield return null;
            yield return null;
            log.Add($"screen {Screen.width}x{Screen.height}");
            if (Music.On) Music.Toggle();
            Sfx.Muted = true;
            AddSampleRecords();

            foreach (var lang in L.All)
            {
                string code = new[] { "ko-KR", "en-US", "zh-CN", "ja-JP" }[(int)lang];
                string dir = Path.Combine(outDir, code);
                Directory.CreateDirectory(dir);

                // 1. 시작 화면
                SetSpeed(1);
                Saves.Delete(); // 앞 언어 촬영 중 자동 저장된 판 때문에 이어하기 버튼이 생기지 않게
                SavedGame = null;
                ui.SetTitleForShots(true);
                SetLanguage(lang);
                ui.CloseOptions();
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot(dir, "1-title", log);

                // 2. 웨이브 진행 중 (개미 떼), 시그니처 메뉴 정보 패널
                var focus = StageBoard(77, true);
                ui.SetTitleForShots(false);
                ui.PanelVisible = true;
                ZoomFit();
                SetSpeed(3);
                yield return new WaitForSecondsRealtime(4.5f);
                SetSpeed(1);
                Cafe.ClearMessage();
                Cafe.Selected = focus;
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot(dir, "2-wave", log);

                // 3. 보스 웨이브, 패널을 숨겨 게임판을 넓게
                Cafe.Selected = null;
                StageBoard(80, true);
                ui.SetTitleForShots(false);
                ui.PanelVisible = false;
                ZoomFit();
                SetSpeed(3);
                yield return new WaitForSecondsRealtime(5f);
                SetSpeed(1);
                Cafe.ClearMessage();
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot(dir, "3-boss", log);

                // 4. 준비 단계의 레시피 창
                StageBoard(81, false);
                ui.SetTitleForShots(false);
                ui.PanelVisible = true;
                ZoomFit();
                Cafe.ClearMessage();
                ui.ShowRecipes = true;
                yield return new WaitForSecondsRealtime(1f);
                yield return Shot(dir, "4-recipes", log);
                ui.ShowRecipes = false;
            }

            SetLanguage(Lang.Ko);
            File.WriteAllLines(Path.Combine(outDir, "log.txt"), log);
            Application.Quit();
        }

        IEnumerator Shot(string dir, string name, List<string> log)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string path = Path.Combine(dir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            log.Add($"{path} {tex.width}x{tex.height}");
            Destroy(tex);
        }

        void AddSampleRecords()
        {
            if (Records.Items.Count > 0) return;
            var samples = new[]
            {
                new RunRecord { Wave = 201, Victory = true, BossDamage = 98_400_000_000, BossTime = 151f, TotalTime = 7385f, Desserts = 14, Coins = 4210 },
                new RunRecord { Wave = 201, BossDamage = 61_200_000_000, BossTime = 180f, TotalTime = 7612f, Desserts = 1, Coins = 3880 },
                new RunRecord { Wave = 168, Desserts = 0, Coins = 2950, TotalTime = 6120f },
                new RunRecord { Wave = 132, Desserts = 0, Coins = 2110, TotalTime = 4890f },
                new RunRecord { Wave = 97, Desserts = 0, Coins = 1460, TotalTime = 3510f },
                new RunRecord { Wave = 64, Desserts = 0, Coins = 905, TotalTime = 2280f },
            };
            foreach (var r in samples) Records.Add(r);
        }

        /// <summary>
        /// 같은 씨앗으로 늘 같은 판을 만듦: 빈 컵으로 길을 길게 늘린 미로 + 길가에 시그니처·세트·코스 메뉴와 음료.
        /// 만든 판을 저장 데이터로 바꿔 웨이브/준비 단계로 불러옴. 정보 패널에 띄울 메뉴 칸을 돌려줌.
        /// </summary>
        Cell? StageBoard(int wave, bool startWave)
        {
            var g = Cafe;
            g.NewGame();
            var rng = new System.Random(20261206);

            // 빈 컵 80개: 매번 길 위·옆 후보 40곳에 놓아 보고 길이 가장 많이 늘어나는 곳에 놓음
            // (길이 같은 갈래가 여러 개라 한 칸만 막으면 늘지 않는 경우가 많아서, 늘지 않는 곳도 허용)
            for (int k = 0; k < 80; k++)
            {
                var path = g.GroundPath;
                if (path.Count < 3) break;
                int before = path.Count, bestGain = -1;
                Cell? best = null;
                for (int j = 0; j < 40; j++)
                {
                    var c = path[rng.Next(1, path.Count - 1)];
                    if (rng.Next(3) == 0) c = new Cell(c.X + rng.Next(-1, 2), c.Y + rng.Next(-1, 2));
                    if (!g.StageCup(c)) continue;
                    int gain = g.GroundPath.Count - before + rng.Next(2);
                    g.StageClear(c);
                    if (gain > bestGain)
                    {
                        bestGain = gain;
                        best = c;
                    }
                }
                if (best.HasValue) g.StageCup(best.Value);
            }

            // 길에 많이 닿는 빈 컵부터 메뉴로 바꿈 (서로 너무 붙지 않게)
            var onPath = new HashSet<Cell>(g.GroundPath);
            var spots = new List<(Cell c, int score)>();
            for (int x = 0; x < Cafe.W; x++)
            for (int y = 0; y < Cafe.H; y++)
            {
                var c = new Cell(x, y);
                if (g.CellTypeAt(c) != CellType.EmptyCup) continue;
                int score = 0;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (onPath.Contains(new Cell(x + dx, y + dy))) score++;
                spots.Add((c, score * 100 + rng.Next(100)));
            }
            spots.Sort((a, b) => b.score.CompareTo(a.score));

            var menus = new (Flavor f, Grade q, SignatureMenu? s)[]
            {
                (Flavor.Blueberry, Grade.Masterpiece, SignatureMenu.RainbowCake),
                (Flavor.Strawberry, Grade.Masterpiece, SignatureMenu.MacaronCannon),
                (Flavor.Milk, Grade.Masterpiece, SignatureMenu.SignatureParfait),
                (Flavor.Ice, Grade.Masterpiece, SignatureMenu.AuroraFloat),
                (Flavor.Matcha, Grade.Masterpiece, SignatureMenu.MatchaTiramisu),
                (Flavor.Strawberry, Grade.Premium, SignatureMenu.RainbowPartySet),
                (Flavor.Lemon, Grade.Premium, SignatureMenu.MacaronPartySet),
                (Flavor.Milk, Grade.Premium, SignatureMenu.DessertCourse),
                (Flavor.Ice, Grade.Strong, SignatureMenu.IceFrappe),
                (Flavor.Strawberry, Grade.Strong, SignatureMenu.HotChocoBomb),
                (Flavor.Blueberry, Grade.Strong, SignatureMenu.EspressoShot),
                (Flavor.Lemon, Grade.Strong, SignatureMenu.LemonIcedTea),
                (Flavor.Lemon, Grade.Masterpiece, null),
                (Flavor.Strawberry, Grade.Premium, null),
                (Flavor.Blueberry, Grade.Premium, null),
                (Flavor.Matcha, Grade.Strong, null),
                (Flavor.Milk, Grade.Strong, null),
                (Flavor.Ice, Grade.Regular, null),
            };
            var used = new List<Cell>();
            Cell? focus = null;
            int m = 0;
            foreach (var (c, _) in spots)
            {
                if (m >= menus.Length) break;
                bool near = false;
                foreach (var u in used)
                    if (Mathf.Abs(u.X - c.X) + Mathf.Abs(u.Y - c.Y) < 3) near = true;
                if (near) continue;
                var (f, q, s) = menus[m];
                var t = new MenuTower(c, f, q);
                if (s.HasValue)
                {
                    t.SetMenu(f, q, s.Value);
                    t.SignatureLevel = 1 + m % 3;
                }
                t.Kills = 40 + (menus.Length - m) * 23;
                t.TotalDamage = 2_000_000f / (m + 1);
                g.StageMenu(t);
                if (s == SignatureMenu.RainbowCake) focus = c;
                used.Add(c);
                m++;
            }

            var d = g.SaveData;
            d.State = startWave ? GameState.Wave.ToString() : GameState.BuildPlace.ToString();
            d.Wave = wave;
            d.Desserts = 17;
            d.Coins = 286 + wave * 7;
            d.BaristaLevel = 6;
            d.PassCount = 4;
            d.TotalTime = wave * 41f;
            g.Restore(d);
            g.ClearMessage();
            return focus;
        }
#else
        static bool StoreShotsRequested => false;
        void StartStoreShotsIfRequested() { }
#endif
    }
}
