using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CafeTowerDefense
{
    public enum Flavor { Strawberry, Ice, Matcha, Lemon, Blueberry, Milk }

    public enum Grade { Light, Regular, Strong, Premium, Masterpiece }

    public enum SignatureMenu
    {
        // 하급
        IceFrappe, MatchaLatte, HotChocoBomb, EspressoShot, SparklingLemonade, HoneyBread, JellyPudding, RedVelvetCake, LemonIcedTea,
        // 중급
        MacaronCannon, MatchaBingsu, Affogato,
        // 상급
        SignatureParfait, RainbowCake, AuroraFloat, MatchaTiramisu,
        // 세트 메뉴 (시그니처 디저트 + 음료)
        HoneyBrunchSet, PuddingIceSet, RedVelvetTeaSet, MacaronPartySet, MatchaDessertSet, ParfaitSpecialSet, RainbowPartySet,
        // 전설 메뉴 (레시피 없음, 음료를 놓을 때 극히 낮은 확률로 등장)
        InstaTea,
        // 코스 메뉴 (매장에 남긴 시그니처 메뉴 2~3개를 한 쟁반에 합침)
        BrunchCourse, TeaTimeCourse, DessertCourse, FullCourse,
    }

    public static class MenuInfo
    {
        /// <summary>피해 숫자 줄여 쓰기: 999 · 1.2k · 45.6k · 789k · 1.23m · 12.3m · 1.2b</summary>
        public static string Num(double v)
        {
            double a = System.Math.Abs(v);
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            if (a < 999.5) return v.ToString("0", ic);
            string[] units = { "k", "m", "b", "t" };
            int u = -1;
            while (a >= 999.5 && u < units.Length - 1)
            {
                a /= 1000;
                v /= 1000;
                u++;
            }
            string f = a < 10 ? "0.##" : a < 100 ? "0.#" : "0";
            return v.ToString(f, ic) + units[u];
        }

        public static Color32 Argb(uint argb) =>
            new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

        // 이름 표: [언어(ko, en, zh, ja)][항목]
        static readonly string[][] TypeLabels =
        {
            new[] { "딸기", "얼음", "말차", "레몬", "블루베리", "우유" },
            new[] { "Strawberry", "Ice", "Matcha", "Lemon", "Blueberry", "Milk" },
            new[] { "草莓", "冰", "抹茶", "柠檬", "蓝莓", "牛奶" },
            new[] { "イチゴ", "氷", "抹茶", "レモン", "ブルーベリー", "ミルク" },
        };
        static readonly uint[] TypeColors = { 0xFFFF4D6D, 0xFF7FD6FF, 0xFF7CC46A, 0xFFFFE04D, 0xFF8E6BFF, 0xFFFFF6E8 };
        static readonly string[][] QualityLabels =
        {
            new[] { "연한", "보통", "진한", "특제", "명품" },
            new[] { "Weak", "Regular", "Strong", "Special", "Premium" },
            new[] { "淡", "普通", "浓", "特制", "精品" },
            new[] { "薄い", "普通", "濃い", "特製", "極上" },
        };
        static readonly float[] QualityDamage = { 8f, 18f, 40f, 90f, 200f };
        static readonly string[][] SpecialLabels =
        {
            new[]
            {
                "아이스 프라페", "말차 라떼", "핫초코 폭탄", "에스프레소 샷", "탄산 레모네이드", "허니 브레드", "탱글 푸딩", "레드벨벳 케이크", "레몬 아이스티",
                "마카롱 대포", "말차 빙수", "아포가토", "시그니처 파르페", "레인보우 케이크", "오로라 플로트", "말차 티라미수",
                "허니 브런치 세트", "푸딩 아이스 세트", "레드벨벳 티타임 세트", "마카롱 파티 세트", "말차 디저트 세트",
                "파르페 스페셜 세트", "레인보우 파티 세트", "인스타 감성 티",
                "브런치 코스", "티타임 코스", "디저트 코스", "시그니처 풀코스",
            },
            new[]
            {
                "Iced Frappé", "Matcha Latte", "Hot Cocoa Bomb", "Espresso Shot", "Sparkling Lemonade", "Honey Bread", "Jiggly Pudding", "Red Velvet Cake", "Lemon Iced Tea",
                "Macaron Cannon", "Matcha Bingsu", "Affogato", "Signature Parfait", "Rainbow Cake", "Aurora Float", "Matcha Tiramisu",
                "Honey Brunch Set", "Pudding Ice Set", "Red Velvet Tea Set", "Macaron Party Set", "Matcha Dessert Set",
                "Parfait Special Set", "Rainbow Party Set", "Insta-Vibe Tea",
                "Brunch Course", "Tea Time Course", "Dessert Course", "Signature Full Course",
            },
            new[]
            {
                "冰沙", "抹茶拿铁", "热可可炸弹", "浓缩咖啡", "气泡柠檬水", "蜂蜜吐司", "弹弹布丁", "红丝绒蛋糕", "柠檬冰茶",
                "马卡龙大炮", "抹茶刨冰", "阿芙佳朵", "招牌芭菲", "彩虹蛋糕", "极光漂浮", "抹茶提拉米苏",
                "蜂蜜早午餐套餐", "布丁冰品套餐", "红丝绒下午茶套餐", "马卡龙派对套餐", "抹茶甜点套餐",
                "芭菲特别套餐", "彩虹派对套餐", "网红氛围茶",
                "早午餐全餐", "下午茶全餐", "甜点全餐", "招牌全餐",
            },
            new[]
            {
                "アイスフラッペ", "抹茶ラテ", "ホットチョコボム", "エスプレッソショット", "スパークリングレモネード", "ハニーブレッド", "ぷるぷるプリン", "レッドベルベットケーキ", "レモンアイスティー",
                "マカロン砲", "抹茶かき氷", "アフォガート", "シグネチャーパフェ", "レインボーケーキ", "オーロラフロート", "抹茶ティラミス",
                "ハニーブランチセット", "プリンアイスセット", "レッドベルベットティーセット", "マカロンパーティーセット", "抹茶デザートセット",
                "パフェスペシャルセット", "レインボーパーティーセット", "映えティー",
                "ブランチコース", "ティータイムコース", "デザートコース", "シグネチャーフルコース",
            },
        };

        public static string Label(this Flavor t) => L.Pick(TypeLabels)[(int)t];
        public static Color32 Color(this Flavor t) => Argb(TypeColors[(int)t]);
        public static string Label(this Grade q) => L.Pick(QualityLabels)[(int)q];
        public static float BaseDamage(this Grade q) => QualityDamage[(int)q];
        public static string Label(this SignatureMenu k) => L.Pick(SpecialLabels)[(int)k];

        /// <summary>음료 이름: "진한 딸기" · "Strong Strawberry" · "浓草莓" · "濃いイチゴ"</summary>
        public static string DrinkName(Flavor t, Grade q)
        {
            switch (L.Current)
            {
                case Lang.Zh: return q.Label() + t.Label();
                case Lang.Ja: return (q == Grade.Regular ? "普通の" : q.Label()) + t.Label();
                default: return $"{q.Label()} {t.Label()}";
            }
        }

        /// <summary>시그니처 메뉴 설명</summary>
        public static string Desc(this SignatureMenu k) => L.Pick(SignatureDescs[(int)k]);

        // [메뉴][언어(ko, en, zh, ja)] — SignatureMenu 순서와 같음
        static readonly string[][] SignatureDescs =
        {
            new[] { "주변 벌레를 얼려 크게 둔화시켜요.", "Freezes nearby pests and slows them a lot.", "冻住周围的虫子，使其大幅减速。", "周りの虫を凍らせて大きく減速させます。" },
            new[] { "여러 벌레에게 진한 말차를 끼얹어 계속 피해를 줘요.", "Splashes rich matcha on several pests for damage over time.", "向多只虫子泼洒浓抹茶，造成持续伤害。", "複数の虫に濃い抹茶を浴びせ、継続ダメージを与えます。" },
            new[] { "뜨거운 초콜릿이 넓게 터져요.", "Hot chocolate bursts over a wide area.", "滚烫的巧克力大范围爆开。", "熱いチョコが広範囲に弾けます。" },
            new[] { "멀리 있는 벌레를 강하게 저격해요.", "Snipes distant pests with heavy hits.", "强力狙击远处的虫子。", "遠くの虫を強力に狙撃します。" },
            new[] { "톡 쏘는 탄산이 주변 벌레에게 4번 튕겨요.", "Fizzy bubbles bounce between nearby pests 4 times.", "刺激的气泡在周围虫子间弹跳4次。", "シュワっと炭酸が周りの虫に4回跳ね返ります。" },
            new[] { "이 메뉴로 잡은 벌레는 코인을 2 더 줘요.", "Pests defeated by this menu give 2 extra coins.", "用此菜单消灭的虫子额外给2金币。", "このメニューで倒した虫はコインを2枚多くくれます。" },
            new[] { "벌레를 푸딩에 가둬 기절시켜요.", "Traps pests in pudding and stuns them.", "把虫子困在布丁里使其眩晕。", "虫をプリンに閉じ込めて気絶させます。" },
            new[] { "빈사 상태의 벌레를 즉시 처치해요.", "Instantly finishes off nearly-dead pests.", "立即消灭濒死的虫子。", "瀕死の虫を即座に倒します。" },
            new[] { "얼음 동동 레몬 아이스티. 세 마리를 시원하게 식혀 느리게 해요.", "Lemon iced tea on the rocks. Chills three pests and slows them.", "加冰柠檬冰茶。让三只虫子冷静下来并减速。", "氷たっぷりのレモンアイスティー。3匹を冷やして遅くします。" },
            new[] { "먼 거리를 마카롱으로 광역 포격해요. 파리에 강해요.", "Long-range macaron barrage with splash. Strong against flies.", "用马卡龙远程范围轰炸。克制苍蝇。", "遠くまでマカロンで範囲砲撃。ハエに強いです。" },
            new[] { "네 마리에게 아주 진한 말차를 퍼뜨려요.", "Spreads extra-rich matcha over four pests.", "向四只虫子撒播超浓抹茶。", "4匹にとても濃い抹茶を広げます。" },
            new[] { "튀는 에스프레소로 여러 벌레를 기절시켜요.", "Splashing espresso stuns several pests.", "飞溅的浓缩咖啡使多只虫子眩晕。", "跳ねるエスプレッソで複数の虫を気絶させます。" },
            new[] { "카페 최고의 메뉴. 모든 벌레를 녹여버려요.", "The café's finest menu. Melts every pest away.", "咖啡馆的顶级菜单。融化所有虫子。", "カフェ最高のメニュー。すべての虫を溶かします。" },
            new[] { "무지개 크림이 6번 튕기며 계속 피해를 줘요. 파리에게 10배 피해!", "Rainbow cream bounces 6 times with damage over time. 10x damage to flies!", "彩虹奶油弹跳6次并造成持续伤害。对苍蝇10倍伤害！", "虹色クリームが6回跳ねて継続ダメージ。ハエに10倍ダメージ！" },
            new[] { "오로라빛 얼음이 넓게 퍼져 벌레를 얼려 붙잡아요.", "Aurora-colored ice spreads wide and freezes pests in place.", "极光色的冰大范围扩散，冻住虫子。", "オーロラ色の氷が広がり、虫を凍らせて足止めします。" },
            new[] { "다섯 마리에게 쌉쌀한 말차 가루를 뿌려 계속 피해를 줘요.", "Dusts five pests with bitter matcha powder for damage over time.", "向五只虫子撒下微苦的抹茶粉，造成持续伤害。", "5匹にほろ苦い抹茶パウダーをかけて継続ダメージ。" },
            new[] { "꿀과 우유의 브런치. 잡은 벌레마다 코인을 5 더 줘요.", "A honey-and-milk brunch. Each pest defeated gives 5 extra coins.", "蜂蜜与牛奶的早午餐。每消灭一只虫子额外给5金币。", "ハチミツとミルクのブランチ。倒した虫ごとにコイン+5。" },
            new[] { "차가운 푸딩에 갇힌 벌레가 꼼짝 못 해요.", "Pests trapped in cold pudding can't move.", "被困在冰凉布丁里的虫子动弹不得。", "冷たいプリンに閉じ込められた虫は身動きできません。" },
            new[] { "빈사 상태의 벌레를 넓은 범위에서 처치해요.", "Finishes off nearly-dead pests over a wide area.", "大范围消灭濒死的虫子。", "広範囲の瀕死の虫を倒します。" },
            new[] { "하늘까지 닿는 마카롱 폭격. 파리에 아주 강해요.", "A sky-high macaron bombardment. Very strong against flies.", "直冲云霄的马卡龙轰炸。极其克制苍蝇。", "空まで届くマカロン爆撃。ハエにとても強いです。" },
            new[] { "다섯 마리에게 아주 진한 말차를 퍼부어요.", "Pours extra-rich matcha over five pests.", "向五只虫子倾泻超浓抹茶。", "5匹にとても濃い抹茶を浴びせます。" },
            new[] { "상큼한 레몬 파르페. 두 마리를 동시에 녹여버려요.", "A zesty lemon parfait. Melts two pests at once.", "清爽柠檬芭菲。同时融化两只虫子。", "爽やかなレモンパフェ。2匹を同時に溶かします。" },
            new[] { "무지개 크림이 8번 튕기며 모두를 물들여요. 파리에게 10배 피해!", "Rainbow cream bounces 8 times, coloring everything. 10x damage to flies!", "彩虹奶油弹跳8次，染遍一切。对苍蝇10倍伤害！", "虹色クリームが8回跳ねて全てを染めます。ハエに10倍ダメージ！" },
            new[] { "함께 나온 5잔과 매장의 모든 메뉴 공격력을 합쳐 공격해요.", "Attacks with the combined power of its 5 round drinks and every menu in the café.", "合并同批5杯和店内所有菜单的攻击力进行攻击。", "一緒に出た5杯と店内全メニューの攻撃力を合わせて攻撃します。" },
            new[] { "꿀빵과 프라페 한 쟁반. 벌레를 얼리고 잡을 때마다 코인을 4 더 줘요.", "Honey bread and frappé on one tray. Freezes pests and gives 4 extra coins per defeat.", "蜂蜜吐司配冰沙一盘。冻住虫子，每消灭一只额外给4金币。", "ハニーブレッドとフラッペのトレー。虫を凍らせ、倒すたびコイン+4。" },
            new[] { "말차, 케이크, 푸딩의 티타임. 지속 피해, 기절, 즉시 처치를 모두 써요.", "Matcha, cake and pudding tea time. Uses damage over time, stun and instant finish.", "抹茶、蛋糕与布丁的下午茶。持续伤害、眩晕、立即消灭全都会。", "抹茶・ケーキ・プリンのティータイム。継続ダメージ、気絶、即死を全て使います。" },
            new[] { "마카롱 포격에 에스프레소가 튀어요. 넓게 터지고 4번 튕겨요.", "Macaron barrage with splashing espresso. Wide bursts that bounce 4 times.", "马卡龙轰炸伴随浓缩咖啡飞溅。大范围爆开并弹跳4次。", "マカロン砲撃にエスプレッソが跳ねます。広く弾けて4回跳ね返ります。" },
            new[] { "카페 최고의 마스터 메뉴 셋을 한 쟁반에. 모든 능력을 다 가졌어요.", "The café's three best master menus on one tray. Has every ability.", "咖啡馆三大大师菜单集于一盘。拥有所有能力。", "カフェ最高のマスターメニュー3品をひとつのトレーに。全ての能力を持っています。" },
        };
    }

    public class MenuStats
    {
        public string Name;
        public Color32 Color;
        public float Damage;
        public float Range = 3f;
        public float Cooldown = 1f;
        public float SplashRadius;
        public float SplashPct;
        public float SlowPct;
        public float SlowDur;
        public float PoisonDps;
        public float PoisonDur;
        public int Targets = 1;
        public float CritChance;
        public float CritMult = 1f;
        public float AirMult = 1f;
        /// <summary>연쇄 번개: 맞은 적에서 가까운 적에게 튕기는 횟수</summary>
        public int ChainCount;
        public float ChainRange;
        /// <summary>튕길 때마다 피해 배율</summary>
        public float ChainPct;
        public float StunChance;
        public float StunDur;
        /// <summary>이 음료이 처치한 적이 주는 추가 코인</summary>
        public int BountyBonus;
        /// <summary>체력이 이 비율 이하로 떨어진 적을 즉시 처치 (보스 제외)</summary>
        public float ExecutePct;
        public string Desc = "";

        public MenuStats Clone() => (MenuStats)MemberwiseClone();
    }

    public readonly struct DrinkKey : IEquatable<DrinkKey>
    {
        public readonly Flavor Flavor;
        public readonly Grade Grade;

        public DrinkKey(Flavor t, Grade q)
        {
            Flavor = t;
            Grade = q;
        }

        public bool Equals(DrinkKey o) => Flavor == o.Flavor && Grade == o.Grade;
        public override bool Equals(object obj) => obj is DrinkKey k && Equals(k);
        public override int GetHashCode() => (int)Flavor * 16 + (int)Grade;
        public override string ToString() => MenuInfo.DrinkName(Flavor, Grade);
    }

    public class Recipe
    {
        public readonly SignatureMenu Result;
        public readonly DrinkKey[] Parts;

        public Recipe(SignatureMenu result, params DrinkKey[] parts)
        {
            Result = result;
            Parts = parts;
        }

        /// <summary>0 = 하급, 1 = 중급, 2 = 상급 (가장 높은 재료 등급 기준)</summary>
        public int Tier
        {
            get
            {
                var max = Parts.Max(p => p.Grade);
                return max == Grade.Masterpiece ? 2 : max == Grade.Premium ? 1 : 0;
            }
        }
    }

    /// <summary>
    /// 세트 메뉴 레시피: 매장에 있는 시그니처 디저트(Dessert) + 이번 라운드 음료(Drink) 1잔.
    /// 디저트 자리가 세트 메뉴로 바뀌고 음료는 디저트에 곁들여져 사라짐.
    /// </summary>
    public class SetRecipe
    {
        public readonly SignatureMenu Result;
        public readonly SignatureMenu Dessert;
        public readonly DrinkKey Drink;

        public SetRecipe(SignatureMenu result, SignatureMenu dessert, DrinkKey drink)
        {
            Result = result;
            Dessert = dessert;
            Drink = drink;
        }
    }

    /// <summary>
    /// 코스 메뉴 레시피: 매장에 남겨 둔 시그니처 메뉴(Parts) 2~3개. 고른 메뉴 자리가 코스로 바뀌고
    /// 나머지 재료는 빈 컵이 됨. 강화 단계는 재료 중 가장 높은 단계를 이어받음.
    /// </summary>
    public class CourseRecipe
    {
        public readonly SignatureMenu Result;
        public readonly SignatureMenu[] Parts;

        public CourseRecipe(SignatureMenu result, params SignatureMenu[] parts)
        {
            Result = result;
            Parts = parts;
        }
    }

    /// <summary>음료 수치 / 확률표 / 조합법. 밸런스 조절은 여기서.</summary>
    public static class MenuDB
    {
        // [레벨][깨진, 흠있는, 일반, 무결점, 완벽한] (%)
        static readonly int[][] ChanceTable =
        {
            new[] { 100, 0, 0, 0, 0 },
            new[] { 70, 30, 0, 0, 0 },
            new[] { 60, 30, 10, 0, 0 },
            new[] { 50, 30, 20, 0, 0 },
            new[] { 40, 30, 20, 10, 0 },
            new[] { 30, 30, 30, 10, 0 },
            new[] { 20, 30, 30, 20, 0 },
            new[] { 10, 30, 30, 30, 0 },
            new[] { 5, 25, 30, 30, 10 },
        };

        public static int MaxBaristaLevel => ChanceTable.Length - 1;

        /// <summary>해당 품질 레벨의 [깨진..완벽한] 확률(%) 복사본</summary>
        public static int[] Chances(int level) => (int[])ChanceTable[Mathf.Clamp(level, 0, MaxBaristaLevel)].Clone();
        public static int BaristaLevelCost(int level) => 20 + 20 * level;

        public const int MaxSignatureLevel = 5;
        public static int SignatureUpgradeCost(int level) => 60 + 60 * level;

        public static string[] TierNames => L.Pick(TierNameTable);
        static readonly string[][] TierNameTable =
        {
            new[] { "기본", "스페셜", "마스터", "세트", "전설", "코스" },
            new[] { "Basic", "Special", "Master", "Set", "Legend", "Course" },
            new[] { "基础", "特别", "大师", "套餐", "传说", "全餐" },
            new[] { "ベーシック", "スペシャル", "マスター", "セット", "伝説", "コース" },
        };
        public const int SetTier = 3;
        public const int LegendTier = 4;
        public const int CourseTier = 5;

        /// <summary>음료 한 잔을 놓을 때 인스타 감성 티가 나올 확률 (0.00001%)</summary>
        public const double InstaTeaChance = 0.0000001;

        /// <summary>인스타 감성 티는 공격력이 매장 합계로 정해지므로 강화할 수 없음</summary>
        public static bool CanUpgrade(SignatureMenu k) => k != SignatureMenu.InstaTea;

        static DrinkKey K(Flavor t, Grade q) => new DrinkKey(t, q);
        const Grade C = Grade.Light;
        const Grade F = Grade.Regular;
        const Grade N = Grade.Strong;
        const Grade FL = Grade.Premium;
        const Grade P = Grade.Masterpiece;

        public static readonly List<Recipe> Recipes = new List<Recipe>
        {
            // ---- 하급: 일반 + 흠있는/깨진 ----
            new Recipe(SignatureMenu.IceFrappe, K(Flavor.Ice, N), K(Flavor.Milk, F), K(Flavor.Blueberry, C)),
            new Recipe(SignatureMenu.MatchaLatte, K(Flavor.Matcha, N), K(Flavor.Strawberry, F), K(Flavor.Lemon, C)),
            new Recipe(SignatureMenu.HotChocoBomb, K(Flavor.Strawberry, N), K(Flavor.Lemon, F), K(Flavor.Milk, C)),
            new Recipe(SignatureMenu.EspressoShot, K(Flavor.Blueberry, N), K(Flavor.Ice, F), K(Flavor.Matcha, F)),
            new Recipe(SignatureMenu.SparklingLemonade, K(Flavor.Lemon, N), K(Flavor.Ice, F), K(Flavor.Strawberry, C)),
            new Recipe(SignatureMenu.HoneyBread, K(Flavor.Milk, N), K(Flavor.Lemon, C), K(Flavor.Matcha, C)),
            new Recipe(SignatureMenu.JellyPudding, K(Flavor.Ice, N), K(Flavor.Blueberry, F), K(Flavor.Lemon, F)),
            new Recipe(SignatureMenu.RedVelvetCake, K(Flavor.Strawberry, N), K(Flavor.Matcha, F), K(Flavor.Blueberry, C)),
            new Recipe(SignatureMenu.LemonIcedTea, K(Flavor.Lemon, N), K(Flavor.Strawberry, F), K(Flavor.Ice, C)),
            // ---- 중급: 무결점 + 일반 ----
            new Recipe(SignatureMenu.MacaronCannon, K(Flavor.Blueberry, FL), K(Flavor.Milk, N), K(Flavor.Ice, N)),
            new Recipe(SignatureMenu.MatchaBingsu, K(Flavor.Matcha, FL), K(Flavor.Lemon, N), K(Flavor.Strawberry, N)),
            new Recipe(SignatureMenu.Affogato, K(Flavor.Milk, FL), K(Flavor.Lemon, N), K(Flavor.Ice, N)),
            // ---- 상급: 완벽한 + 무결점 ----
            new Recipe(SignatureMenu.SignatureParfait, K(Flavor.Milk, P), K(Flavor.Strawberry, FL), K(Flavor.Ice, FL)),
            new Recipe(SignatureMenu.RainbowCake, K(Flavor.Blueberry, P), K(Flavor.Matcha, FL), K(Flavor.Lemon, FL)),
            new Recipe(SignatureMenu.AuroraFloat, K(Flavor.Ice, P), K(Flavor.Lemon, FL), K(Flavor.Milk, FL)),
            new Recipe(SignatureMenu.MatchaTiramisu, K(Flavor.Matcha, P), K(Flavor.Strawberry, FL), K(Flavor.Blueberry, FL)),
        };

        public static Recipe RecipeFor(SignatureMenu k) => Recipes.First(r => r.Result == k);

        /// <summary>이 음료가 재료로 들어가는 조합법</summary>
        public static List<Recipe> RecipesUsing(DrinkKey key) => Recipes.Where(r => r.Parts.Contains(key)).ToList();

        // ---- 세트 메뉴: 디저트 단계에 맞춰 진한(기본) → 특제(스페셜) → 명품(마스터) 음료가 필요
        public static readonly List<SetRecipe> SetRecipes = new List<SetRecipe>
        {
            new SetRecipe(SignatureMenu.HoneyBrunchSet, SignatureMenu.HoneyBread, K(Flavor.Milk, N)),
            new SetRecipe(SignatureMenu.PuddingIceSet, SignatureMenu.JellyPudding, K(Flavor.Ice, N)),
            new SetRecipe(SignatureMenu.RedVelvetTeaSet, SignatureMenu.RedVelvetCake, K(Flavor.Strawberry, N)),
            new SetRecipe(SignatureMenu.MacaronPartySet, SignatureMenu.MacaronCannon, K(Flavor.Blueberry, FL)),
            new SetRecipe(SignatureMenu.MatchaDessertSet, SignatureMenu.MatchaBingsu, K(Flavor.Matcha, FL)),
            new SetRecipe(SignatureMenu.ParfaitSpecialSet, SignatureMenu.SignatureParfait, K(Flavor.Lemon, P)),
            new SetRecipe(SignatureMenu.RainbowPartySet, SignatureMenu.RainbowCake, K(Flavor.Strawberry, P)),
        };

        public static bool IsSet(SignatureMenu k) => k >= SignatureMenu.HoneyBrunchSet && k <= SignatureMenu.RainbowPartySet;
        public static SetRecipe SetFor(SignatureMenu k) => SetRecipes.First(r => r.Result == k);

        /// <summary>이 음료가 곁들여지는 세트 메뉴</summary>
        public static List<SetRecipe> SetsUsingDrink(DrinkKey key) => SetRecipes.Where(r => r.Drink.Equals(key)).ToList();

        /// <summary>이 디저트로 만들 수 있는 세트 메뉴 (없으면 null)</summary>
        public static SetRecipe SetUsingDessert(SignatureMenu dessert) => SetRecipes.FirstOrDefault(r => r.Dessert == dessert);

        // ---- 코스 메뉴: 시그니처 메뉴끼리 합침 (세트 메뉴는 재료가 될 수 없음)
        public static readonly List<CourseRecipe> CourseRecipes = new List<CourseRecipe>
        {
            new CourseRecipe(SignatureMenu.BrunchCourse, SignatureMenu.HoneyBread, SignatureMenu.IceFrappe),
            new CourseRecipe(SignatureMenu.TeaTimeCourse, SignatureMenu.MatchaLatte, SignatureMenu.RedVelvetCake, SignatureMenu.JellyPudding),
            new CourseRecipe(SignatureMenu.DessertCourse, SignatureMenu.MacaronCannon, SignatureMenu.Affogato),
            new CourseRecipe(SignatureMenu.FullCourse, SignatureMenu.SignatureParfait, SignatureMenu.RainbowCake, SignatureMenu.MatchaTiramisu),
        };

        public static bool IsCourse(SignatureMenu k) => k >= SignatureMenu.BrunchCourse && k <= SignatureMenu.FullCourse;
        public static CourseRecipe CourseFor(SignatureMenu k) => CourseRecipes.First(r => r.Result == k);

        /// <summary>이 시그니처 메뉴가 재료로 들어가는 코스 메뉴</summary>
        public static List<CourseRecipe> CoursesUsing(SignatureMenu k) => CourseRecipes.Where(r => r.Parts.Contains(k)).ToList();

        /// <summary>0 기본 · 1 스페셜 · 2 마스터 · 3 세트 · 4 전설 · 5 코스</summary>
        public static int TierOf(SignatureMenu k) =>
            k == SignatureMenu.InstaTea ? LegendTier : IsCourse(k) ? CourseTier : IsSet(k) ? SetTier : RecipeFor(k).Tier;

        public static Grade RollQuality(int level, System.Random rng)
        {
            var row = ChanceTable[Mathf.Clamp(level, 0, MaxBaristaLevel)];
            int r = rng.Next(100);
            int acc = 0;
            for (int i = 0; i < row.Length; i++)
            {
                acc += row[i];
                if (r < acc) return (Grade)i;
            }
            return Grade.Light;
        }

        public static string ChanceText(int level)
        {
            var row = ChanceTable[Mathf.Clamp(level, 0, MaxBaristaLevel)];
            return string.Join("  ", Enumerable.Range(0, row.Length).Where(i => row[i] > 0)
                .Select(i => $"{((Grade)i).Label()} {row[i]}%"));
        }

        public static MenuStats FlavorStats(Flavor t, Grade q)
        {
            int qi = (int)q;
            float bd = q.BaseDamage();
            var s = new MenuStats { Name = MenuInfo.DrinkName(t, q), Color = t.Color(), Damage = bd };
            switch (t)
            {
                case Flavor.Strawberry:
                    s.SplashRadius = 1.2f + 0.1f * qi; s.SplashPct = 0.5f;
                    break;
                case Flavor.Ice:
                    s.Damage = bd * 0.7f; s.Range = 3.2f; s.SlowPct = 0.2f + 0.06f * qi; s.SlowDur = 2f;
                    break;
                case Flavor.Matcha:
                    s.Damage = bd * 0.6f; s.Cooldown = 0.9f; s.PoisonDps = bd * 0.5f; s.PoisonDur = 4f;
                    break;
                case Flavor.Lemon:
                    s.Damage = bd * 0.55f; s.Range = 3.2f; s.Targets = 2 + qi / 2;
                    break;
                case Flavor.Blueberry:
                    s.Damage = bd * 0.9f; s.Range = 4.5f + 0.1f * qi; s.Cooldown = 1.3f; s.AirMult = 2f;
                    break;
                case Flavor.Milk:
                    s.Damage = bd * 1.3f; s.Cooldown = 0.85f; s.CritChance = 0.2f + 0.04f * qi; s.CritMult = 2.5f;
                    break;
            }
            return s;
        }

        public static MenuStats SignatureStats(SignatureMenu k, int level = 0)
        {
            string n = k.Label();
            MenuStats b;
            switch (k)
            {
                case SignatureMenu.IceFrappe:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF99EBFF), Damage = 70f, Range = 4f, Cooldown = 0.8f,
                        SlowPct = 0.5f, SlowDur = 2.5f, SplashRadius = 1.5f, SplashPct = 0.4f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MatchaLatte:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF9BE07A), Damage = 45f, Range = 3.8f, Cooldown = 0.7f,
                        PoisonDps = 60f, PoisonDur = 4f, Targets = 3,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.HotChocoBomb:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFD9824A), Damage = 150f, Range = 3.5f, Cooldown = 1.1f,
                        SplashRadius = 2f, SplashPct = 0.7f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.EspressoShot:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFC08552), Damage = 260f, Range = 5.5f, Cooldown = 1.4f,
                        AirMult = 2.5f, CritChance = 0.2f, CritMult = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.SparklingLemonade:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFF07A), Damage = 55f, Range = 3.8f, Cooldown = 0.9f,
                        ChainCount = 4, ChainRange = 2.2f, ChainPct = 0.8f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.HoneyBread:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFB31A), Damage = 40f, Range = 3.5f, Cooldown = 0.8f,
                        Targets = 2, BountyBonus = 2,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.JellyPudding:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFD27F), Damage = 60f, Range = 3.5f, Cooldown = 1f,
                        StunChance = 0.25f, StunDur = 1f, SlowPct = 0.3f, SlowDur = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.RedVelvetCake:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFC4163A), Damage = 90f, Range = 3.2f, Cooldown = 0.9f,
                        SplashRadius = 1.3f, SplashPct = 0.5f, ExecutePct = 0.15f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.LemonIcedTea:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFE0A040), Damage = 60f, Range = 3.8f, Cooldown = 0.85f,
                        Targets = 3, SlowPct = 0.35f, SlowDur = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MacaronCannon:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFF9EC7), Damage = 380f, Range = 6f, Cooldown = 1.3f,
                        SplashRadius = 1.8f, SplashPct = 0.6f, AirMult = 2.5f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MatchaBingsu:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF5FBF6A), Damage = 160f, Range = 4.2f, Cooldown = 0.8f,
                        PoisonDps = 200f, PoisonDur = 4f, Targets = 4, SlowPct = 0.2f, SlowDur = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.Affogato:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFE8D2B0), Damage = 420f, Range = 4f, Cooldown = 1.2f,
                        ChainCount = 3, ChainRange = 2.5f, ChainPct = 0.75f, StunChance = 0.35f, StunDur = 1.2f,
                        CritChance = 0.25f, CritMult = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.SignatureParfait:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFF2B3), Damage = 1500f, Range = 5f, Cooldown = 1f,
                        SplashRadius = 2.2f, SplashPct = 0.6f, CritChance = 0.3f, CritMult = 3f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.RainbowCake:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFE040FB), Damage = 900f, Range = 5.5f, Cooldown = 0.7f,
                        ChainCount = 6, ChainRange = 3f, ChainPct = 0.85f, PoisonDps = 400f, PoisonDur = 4f, AirMult = 10f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.AuroraFloat:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF8FE9FF), Damage = 1100f, Range = 5.5f, Cooldown = 0.9f,
                        SplashRadius = 2.4f, SplashPct = 0.55f, SlowPct = 0.6f, SlowDur = 2.5f, StunChance = 0.3f, StunDur = 1f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MatchaTiramisu:
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF4FA866), Damage = 800f, Range = 5f, Cooldown = 0.75f,
                        PoisonDps = 900f, PoisonDur = 4f, Targets = 5, SlowPct = 0.25f, SlowDur = 2f,
                        Desc = k.Desc() };
                    break;

                // ---- 세트 메뉴: 디저트 능력을 크게 키우고 곁들인 음료의 특징을 더함
                case SignatureMenu.HoneyBrunchSet: // 허니 브레드 + 진한 우유(치명타)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFC14D), Damage = 220f, Range = 4f, Cooldown = 0.7f,
                        Targets = 3, BountyBonus = 5, CritChance = 0.25f, CritMult = 2.5f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.PuddingIceSet: // 탱글 푸딩 + 진한 얼음(둔화)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFBDE8FF), Damage = 260f, Range = 4.2f, Cooldown = 0.9f,
                        StunChance = 0.35f, StunDur = 1.3f, SlowPct = 0.45f, SlowDur = 2.5f, SplashRadius = 1.6f, SplashPct = 0.5f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.RedVelvetTeaSet: // 레드벨벳 케이크 + 진한 딸기(범위)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFE0465E), Damage = 480f, Range = 3.8f, Cooldown = 0.85f,
                        SplashRadius = 1.8f, SplashPct = 0.6f, ExecutePct = 0.25f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MacaronPartySet: // 마카롱 대포 + 특제 블루베리(파리)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFB3DA), Damage = 900f, Range = 6.8f, Cooldown = 1.2f,
                        SplashRadius = 2.2f, SplashPct = 0.65f, AirMult = 3f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.MatchaDessertSet: // 말차 빙수 + 특제 말차(지속 피해)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFF6FCF7A), Damage = 380f, Range = 4.6f, Cooldown = 0.75f,
                        PoisonDps = 650f, PoisonDur = 4f, Targets = 5, SlowPct = 0.25f, SlowDur = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.ParfaitSpecialSet: // 시그니처 파르페 + 명품 레몬(동시 공격)
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFF0B8), Damage = 4200f, Range = 5.5f, Cooldown = 0.95f,
                        SplashRadius = 2.5f, SplashPct = 0.65f, CritChance = 0.35f, CritMult = 3f, Targets = 2,
                        Desc = k.Desc() };
                    break;

                // ---- 코스 메뉴: 재료 메뉴들의 능력을 모두 합친 것보다 강하게
                case SignatureMenu.BrunchCourse: // 허니 브레드 + 아이스 프라페
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFD27A), Damage = 320f, Range = 4.4f, Cooldown = 0.75f,
                        Targets = 2, BountyBonus = 4, SlowPct = 0.4f, SlowDur = 2.5f, SplashRadius = 1.6f, SplashPct = 0.5f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.TeaTimeCourse: // 말차 라떼 + 레드벨벳 케이크 + 탱글 푸딩
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFE86A8A), Damage = 560f, Range = 4.4f, Cooldown = 0.8f,
                        Targets = 3, PoisonDps = 300f, PoisonDur = 4f, ExecutePct = 0.2f, StunChance = 0.3f, StunDur = 1.2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.DessertCourse: // 마카롱 대포 + 아포가토
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFB38A), Damage = 1700f, Range = 6.2f, Cooldown = 1.1f,
                        SplashRadius = 2.2f, SplashPct = 0.6f, ChainCount = 4, ChainRange = 2.8f, ChainPct = 0.8f,
                        StunChance = 0.35f, StunDur = 1.2f, AirMult = 3f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.FullCourse: // 시그니처 파르페 + 레인보우 케이크 + 말차 티라미수
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFFE9A8), Damage = 7000f, Range = 6.5f, Cooldown = 0.8f,
                        Targets = 2, SplashRadius = 2.6f, SplashPct = 0.65f, CritChance = 0.35f, CritMult = 3f,
                        ChainCount = 6, ChainRange = 3.2f, ChainPct = 0.85f, PoisonDps = 1500f, PoisonDur = 4f, AirMult = 2f,
                        Desc = k.Desc() };
                    break;
                case SignatureMenu.InstaTea: // 공격력은 Cafe.RefreshInstaTea가 매장 합계로 채움
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFFF6FB5), Damage = 0f, Range = 5f, Cooldown = 1f,
                        Desc = k.Desc() };
                    break;
                default: // RainbowPartySet: 레인보우 케이크 + 명품 딸기
                    b = new MenuStats { Name = n, Color = MenuInfo.Argb(0xFFF07AFF), Damage = 2600f, Range = 6f, Cooldown = 0.65f,
                        ChainCount = 8, ChainRange = 3.2f, ChainPct = 0.88f, PoisonDps = 1100f, PoisonDur = 4f, AirMult = 10f,
                        Desc = k.Desc() };
                    break;
            }
            if (level <= 0) return b;
            float m = Mathf.Pow(1.7f, level);
            var s = b.Clone();
            s.Name = $"{b.Name} +{level}";
            s.Damage = b.Damage * m;
            s.PoisonDps = b.PoisonDps * m;
            s.Range = b.Range + 0.2f * level;
            return s;
        }

        public static string RecipeText(Recipe r) => $"{r.Result.Label()} = " + string.Join(" + ", r.Parts);
    }
}
