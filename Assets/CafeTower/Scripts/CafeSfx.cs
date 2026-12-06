using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CafeTowerDefense
{
    /// <summary>켬/끔과 10단계 음량을 가진 소리 설정 (배경 음악·효과음 공통, 옵션 창에서 사용)</summary>
    public interface ISoundSetting
    {
        bool On { get; }
        int VolumeStep { get; }
        void Toggle();
        void SetVolumeStep(int step);
    }

    /// <summary>
    /// 효과음: 터치 · 공격 · 음료 배치 · 적 처치. 파일 없이 시작할 때 코드로 합성함.
    /// 배경 음악(F장조, 피치카토 현·글로켄슈필·플루트, 홀 잔향)과 어울리도록
    /// 모든 음을 F장조 5음 음계(F G A C D)에서 고르고, 같은 악기 질감(피치카토·글로켄슈필·나무 마림바)과 가벼운 잔향을 씀.
    /// 배속이 빨라도 시끄럽지 않도록 종류마다 실제 시간 기준으로 재생 간격을 제한함.
    /// </summary>
    public class CafeSfx : ISoundSetting
    {
        const string PrefKey = "sfx_on";
        const string VolumeKey = "sfx_volume";
        const float Volume = 0.8f; // 음량 100%일 때의 실제 볼륨
        const int Rate = 44100;
        const int Voices = 14;

        // F장조 음 높이 (Hz)
        const float F3 = 174.61f, C5 = 523.25f, D5 = 587.33f, F5 = 698.46f, G5 = 783.99f, A5 = 880f,
            C6 = 1046.5f, D6 = 1174.66f, F6 = 1396.91f, G6 = 1567.98f, A6 = 1760f, C7 = 2093f, D7 = 2349.32f, A4 = 440f;

        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly float[] voiceStart = new float[Voices];
        readonly AudioClip touch, deny, bossKill;
        readonly AudioClip[] attack, kill, crit;
        float lastCrit = -1f;
        int critIdx;
        // 배치·조합 소리는 종류가 많아 시작할 때 백그라운드에서 합성해 두고, 처음 쓸 때 클립으로 만듦
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly ConcurrentDictionary<string, float[]> pending = new ConcurrentDictionary<string, float[]>();
        readonly System.Random rng = new System.Random();
        float lastTouch = -1f, lastAttack = -1f, lastKill = -1f, lastPlace = -1f;
        int killIdx;

        public bool On { get; private set; }
        public int VolumeStep { get; private set; }
        /// <summary>스토어 스크린샷 촬영처럼 잠시 소리를 끌 때 (저장하지 않음)</summary>
        public bool Muted { get; set; }
        float Master => On && !Muted ? Volume * VolumeStep / CafeMusic.MaxVolumeStep : 0f;

        public CafeSfx(GameObject host)
        {
            for (int i = 0; i < Voices; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.ignoreListenerPause = true;
                voices[i] = s;
                voiceStart[i] = -10f;
            }
            On = PlayerPrefs.GetInt(PrefKey, 1) == 1;
            VolumeStep = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 7), 1, CafeMusic.MaxVolumeStep);

            touch = ToClip("sfx_touch", MakeTouch());
            deny = ToClip("sfx_deny", MakeDeny());
            bossKill = ToClip("sfx_boss_kill", MakeBossKill());
            // 맛마다 음 하나 (Strawberry, Ice, Matcha, Lemon, Blueberry, Milk)
            var notes = new[] { A5, C6, F5, G5, D6, C5 };
            attack = new AudioClip[notes.Length];
            for (int i = 0; i < notes.Length; i++) attack[i] = ToClip("sfx_attack" + i, MakeAttack(notes[i], i));
            var sparkle = new[] { F6, G6, A6, C7, D7 };
            kill = new AudioClip[sparkle.Length];
            for (int i = 0; i < sparkle.Length; i++) kill[i] = ToClip("sfx_kill" + i, MakeKill(sparkle[i], i));
            var critTop = new[] { C7, D7, F6 * 2f };
            crit = new AudioClip[critTop.Length];
            for (int i = 0; i < critTop.Length; i++) crit[i] = ToClip("sfx_crit" + i, MakeCrit(critTop[i], i));

            Task.Run(() =>
            {
                try
                {
                    foreach (var key in AllSoundKeys()) pending.TryAdd(key, Synth(key));
                }
                catch (Exception) { } // 실패하면 처음 쓸 때 메인 스레드에서 다시 합성
            });
        }

        // ------------------------------------------------------------------ 배치·조합 소리 목록

        /// <summary>오븐에서 굽는 빵·케이크 메뉴: 오븐 완료 소리</summary>
        public static bool IsBaked(SignatureMenu m) =>
            m == SignatureMenu.HoneyBread || m == SignatureMenu.RedVelvetCake || m == SignatureMenu.MacaronCannon || m == SignatureMenu.RainbowCake;

        /// <summary>
        /// 조합 메뉴마다 다른 끝 멜로디 (F장조 5음 음계의 단계: 0=F5 1=G5 2=A5 3=C6 4=D6 5=F6 …).
        /// 하급 2음, 중급 3음, 상급 4음, 세트 3~4음(+저음), 코스 5음 이상(+화음). SignatureMenu 순서.
        /// </summary>
        static readonly int[][] Motifs =
        {
            new[] { 5, 7 },          // 아이스 프라페
            new[] { 2, 4 },          // 말차 라떼
            new[] { 0, 3 },          // 핫초코 폭탄
            new[] { 4, 2 },          // 에스프레소 샷
            new[] { 6, 8 },          // 탄산 레모네이드
            new[] { 3, 5 },          // 허니 브레드 (오븐)
            new[] { 1, 3 },          // 탱글 푸딩
            new[] { 5, 3, 5 },       // 레드벨벳 케이크 (오븐)
            new[] { 3, 6 },          // 레몬 아이스티
            new[] { 2, 5, 7 },       // 마카롱 대포 (오븐)
            new[] { 4, 6, 8 },       // 말차 빙수
            new[] { 3, 1, 4 },       // 아포가토
            new[] { 0, 2, 4, 7 },    // 시그니처 파르페
            new[] { 0, 2, 4, 5, 7 }, // 레인보우 케이크 (오븐)
            new[] { 8, 6, 4, 7 },    // 오로라 플로트
            new[] { 1, 4, 6, 5 },    // 말차 티라미수
            new[] { 0, 3, 5 },       // 허니 브런치 세트
            new[] { 1, 4, 6 },       // 푸딩 아이스 세트
            new[] { 2, 5, 4 },       // 레드벨벳 티타임 세트
            new[] { 3, 5, 8 },       // 마카롱 파티 세트
            new[] { 4, 2, 6 },       // 말차 디저트 세트
            new[] { 5, 7, 9, 7 },    // 파르페 스페셜 세트
            new[] { 0, 4, 7, 9 },    // 레인보우 파티 세트
            new[] { 0, 2, 4, 5, 7, 9 }, // 인스타 감성 티 (전설, 놓을 때)
            new[] { 0, 2, 3, 5, 7 },    // 브런치 코스
            new[] { 1, 3, 4, 6, 8 },    // 티타임 코스
            new[] { 2, 4, 5, 7, 9 },    // 디저트 코스
            new[] { 0, 2, 4, 5, 7, 9, 10 }, // 시그니처 풀코스
        };

        static float Degree(int d)
        {
            float[] p = { F5, G5, A5, C6, D6 };
            return p[d % 5] * (1 << (d / 5));
        }

        static IEnumerable<string> AllSoundKeys()
        {
            yield return "ice";
            foreach (Flavor f in Enum.GetValues(typeof(Flavor)))
                if (f != Flavor.Ice) yield return "drink" + (int)f;
            yield return "blend";
            foreach (SignatureMenu m in Enum.GetValues(typeof(SignatureMenu))) yield return "menu" + (int)m;
        }

        static float[] Synth(string key)
        {
            if (key == "ice") return MakeIce();
            if (key == "blend") return MakeBlender(0.42f, 104f, new[] { 0, 5 }, 0, 3);
            if (key.StartsWith("drink")) return MakeDrink((Flavor)int.Parse(key.Substring(5)));
            var m = (SignatureMenu)int.Parse(key.Substring(4));
            int i = (int)m;
            var motif = Motifs[i % Motifs.Length];
            if (m == SignatureMenu.InstaTea) return MakeInstaTea(motif);
            if (IsBaked(m)) return MakeOven(motif, i);
            int tier = m <= SignatureMenu.LemonIcedTea ? 0 : m <= SignatureMenu.Affogato ? 1 : m <= SignatureMenu.MatchaTiramisu ? 2
                : m <= SignatureMenu.RainbowPartySet ? 3 : 4; // 3=세트, 4=코스
            float dur = 0.5f + (i * 13 % 7) * 0.05f + tier * 0.06f;
            float motor = 78f + (i * 37 % 11) * 7f; // 메뉴마다 모터 소리 높이도 조금씩 다르게
            return MakeBlender(dur, motor, motif, tier, 50 + i);
        }

        AudioClip Clip(string key)
        {
            if (clips.TryGetValue(key, out var c)) return c;
            if (!pending.TryRemove(key, out var data)) data = Synth(key);
            c = ToClip("sfx_" + key, data);
            clips[key] = c;
            return c;
        }

        public void Toggle()
        {
            On = !On;
            PlayerPrefs.SetInt(PrefKey, On ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetVolumeStep(int step)
        {
            VolumeStep = Mathf.Clamp(step, 1, CafeMusic.MaxVolumeStep);
            PlayerPrefs.SetInt(VolumeKey, VolumeStep);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ 재생

        static float Now => Time.unscaledTime;

        /// <summary>버튼·게임판 터치</summary>
        public void Touch()
        {
            if (Now - lastTouch < 0.04f || Now - lastPlace < 0.05f) return; // 배치음과 겹치면 생략
            lastTouch = Now;
            Play(touch, 0.5f, true);
        }

        /// <summary>놓을 수 없는 칸을 눌렀을 때</summary>
        public void Deny()
        {
            lastTouch = Now;
            Play(deny, 0.55f, true);
        }

        /// <summary>음료를 놓을 때: 얼음은 얼음 소리, 나머지는 음료 따르는 소리, 전설 메뉴는 특별한 소리</summary>
        public void Place(MenuTower t)
        {
            if (Now - lastPlace < 0.05f) return;
            lastPlace = Now;
            string key = t.Signature == SignatureMenu.InstaTea ? "menu" + (int)SignatureMenu.InstaTea
                : t.Flavor == Flavor.Ice ? "ice" : "drink" + (int)t.Flavor;
            Play(Clip(key), 0.75f, true);
        }

        /// <summary>조합으로 메뉴가 완성됐을 때 (시그니처·세트·코스·블렌딩): 빵은 오븐 소리, 나머지는 믹서기 소리</summary>
        public void MenuMade(MenuTower t)
        {
            lastPlace = Now;
            Play(Clip(t.Signature.HasValue ? "menu" + (int)t.Signature.Value : "blend"), 0.8f, true);
        }

        public void Attack(MenuTower t)
        {
            if (Now - lastAttack < 0.085f) return;
            lastAttack = Now;
            Play(attack[(int)t.Flavor % attack.Length], 0.24f * Vary(), false);
        }

        /// <summary>치명타가 맞았을 때: 묵직하게 "탁" 때리고 높은 화음이 "챙" 번쩍임</summary>
        public void Crit()
        {
            if (Now - lastCrit < 0.11f) return;
            lastCrit = Now;
            critIdx = (critIdx + 1) % crit.Length;
            Play(crit[critIdx], 0.42f * Vary(), false);
        }

        public void Kill(Pest e)
        {
            if (e.Boss)
            {
                lastKill = Now;
                Play(bossKill, 0.9f, true);
                return;
            }
            if (Now - lastKill < 0.07f) return;
            lastKill = Now;
            killIdx = (killIdx + 1 + rng.Next(2)) % kill.Length; // 조금씩 다른 음으로 반짝이게
            Play(kill[killIdx], 0.4f * Vary(), false);
        }

        float Vary() => 0.82f + (float)rng.NextDouble() * 0.18f;

        /// <summary>빈 목소리에 재생. 모두 쓰는 중이면 중요한 소리만 가장 오래된 목소리를 빼앗음.</summary>
        void Play(AudioClip clip, float gain, bool important)
        {
            float vol = Master * gain;
            if (vol <= 0f || clip == null) return;
            int pick = -1, oldest = 0;
            for (int i = 0; i < Voices; i++)
            {
                if (!voices[i].isPlaying)
                {
                    pick = i;
                    break;
                }
                if (voiceStart[i] < voiceStart[oldest]) oldest = i;
            }
            if (pick < 0)
            {
                if (!important) return;
                pick = oldest;
            }
            var s = voices[pick];
            s.clip = clip;
            s.volume = vol;
            s.Play();
            voiceStart[pick] = Now;
        }

        // ------------------------------------------------------------------ 합성

        /// <summary>나무 마림바 같은 짧고 부드러운 "톡" (C6)</summary>
        static float[] MakeTouch()
        {
            var b = Buf(0.35f);
            Wood(b, 0f, C6, 1f, 28f);
            Wood(b, 0f, F6 * 2f, 0.12f, 90f); // 또렷한 머리 소리
            return Finish(b, 0.12f, 0.55f);
        }

        /// <summary>낮게 내려가는 두 음 (C5 → A4), 거절 느낌이지만 거슬리지 않게</summary>
        static float[] MakeDeny()
        {
            var b = Buf(0.5f);
            Wood(b, 0f, C5, 1f, 16f);
            Wood(b, 0.09f, A4, 1f, 14f);
            return Finish(b, 0.12f, 0.55f);
        }

        /// <summary>치명타: 강한 타격음(딸깍 + 아래로 떨어지는 "퍽") 뒤에 꾸밈음과 높은 F장조 화음이 번쩍</summary>
        static float[] MakeCrit(float top, int seed)
        {
            var b = Buf(0.9f);
            Tick(b, 0f, 0.9f, 1800f, 300 + seed);
            Bloop(b, 0f, 520f, 140f, 0.05f, 0.9f);
            Pluck(b, 0f, F3 * 2f, 0.5f, 0.990f, 310 + seed);
            Glock(b, 0.03f, A6, 0.45f, 9f);          // 꾸밈음
            Glock(b, 0.07f, top, 0.8f, 5f);          // 번쩍이는 화음
            Glock(b, 0.07f, top * 0.75f, 0.5f, 5f);  // 완전4도 아래 (F장조 안)
            Clink(b, 0.07f, 0.25f);
            return Finish(b, 0.18f, 0.6f);
        }

        /// <summary>얼음: 각얼음이 유리잔에 하나씩 떨어져 부딪히는 소리 + 잔이 울리는 여운 + 작은 반짝임</summary>
        static float[] MakeIce()
        {
            var b = Buf(1.1f);
            var r = new System.Random(31);
            float[] times = { 0f, 0.05f, 0.085f, 0.14f, 0.2f, 0.27f };
            for (int k = 0; k < times.Length; k++)
            {
                float amp = k == 0 ? 1f : 0.75f - k * 0.08f;
                Tick(b, times[k], amp * 0.5f, 3000f, r.Next()); // 딱딱한 충돌
                for (int p = 0; p < 3; p++)
                    Partial(b, times[k], 1900f + (float)r.NextDouble() * 3200f, amp * (0.5f - p * 0.12f), 45f + (float)r.NextDouble() * 40f, 0.0004f);
            }
            Partial(b, 0f, 2350f, 0.18f, 5f, 0.001f); // 유리잔 울림
            Partial(b, 0f, 3720f, 0.08f, 7f, 0.001f);
            Glock(b, 0.06f, A6, 0.22f, 6f);
            Glock(b, 0.16f, C7, 0.18f, 6f);
            return Finish(b, 0.22f, 0.7f);
        }

        /// <summary>음료: 잔에 쪼르르 따르는 물소리 + 꼴깍 거품 + 맛별 공격음과 같은 높이의 글로켄슈필</summary>
        static float[] MakeDrink(Flavor f)
        {
            var b = Buf(1.1f);
            int seed = 70 + (int)f;
            var r = new System.Random(seed);
            Pour(b, 0f, 0.4f, 0.35f, seed);
            float t = 0.03f;
            for (int k = 0; k < 4; k++)
            {
                float f0 = 260f + (float)r.NextDouble() * 160f;
                Bloop(b, t, f0, f0 * (2f + (float)r.NextDouble() * 0.6f), 0.03f + (float)r.NextDouble() * 0.015f, 0.45f - k * 0.06f);
                t += 0.07f + (float)r.NextDouble() * 0.04f;
            }
            float note = new[] { A5, C6, F5, G5, D6, C5 }[(int)f % 6];
            Glock(b, 0.3f, note, 0.4f, 5f);
            return Finish(b, 0.2f, 0.7f);
        }

        /// <summary>전설 메뉴 등장: 따르는 소리 위로 길게 반짝이는 아르페지오</summary>
        static float[] MakeInstaTea(int[] motif)
        {
            var b = Buf(0.1f + motif.Length * 0.065f + 1.8f);
            Pour(b, 0f, 0.35f, 0.25f, 99);
            Pluck(b, 0f, F3, 0.6f, 0.997f, 5);
            Pluck(b, 0f, F3 * 1.5f, 0.4f, 0.997f, 6);
            for (int j = 0; j < motif.Length; j++)
            {
                float t = 0.05f + j * 0.065f;
                Glock(b, t, Degree(motif[j]), 0.7f, 3f);
                Glock(b, t + 0.02f, Degree(motif[j]) * 2f, 0.18f, 5f);
            }
            return Finish(b, 0.3f, 0.85f);
        }

        /// <summary>
        /// 믹서기: 모터가 윙 돌다가 멈추고(얼음·과일이 갈리며 툭툭 튐), 메뉴마다 다른 멜로디로 완성을 알림.
        /// tier 0~2 시그니처(높을수록 현 피치카토가 겹침), 3 세트(낮은 현 추가), 4 코스(마지막에 화음).
        /// </summary>
        static float[] MakeBlender(float dur, float motor, int[] motif, int tier, int seed)
        {
            float gap = tier >= 4 ? 0.075f : 0.09f;
            float start = dur + 0.03f;
            var b = Buf(start + motif.Length * gap + 1.3f);
            Motor(b, 0f, dur, motor, 0.55f, seed);
            for (int j = 0; j < motif.Length; j++)
            {
                float t = start + j * gap;
                bool last = j == motif.Length - 1;
                Glock(b, t, Degree(motif[j]), last ? 0.9f : 0.6f, last ? 3f : 5f);
                if (tier >= 1) Pluck(b, t, Degree(motif[j]), 0.25f, 0.992f, seed * 7 + j);
            }
            if (tier >= 3) Pluck(b, start, F3, 0.55f, 0.996f, seed + 1);
            if (tier >= 4)
            {
                float te = start + (motif.Length - 1) * gap;
                Pluck(b, te, F3 * 2f, 0.35f, 0.996f, seed + 2);
                Pluck(b, te, A4, 0.3f, 0.996f, seed + 3);
                Pluck(b, te, C5, 0.3f, 0.996f, seed + 4);
            }
            return Finish(b, 0.2f, 0.8f);
        }

        /// <summary>오븐 완료: 태엽 타이머가 드르륵 풀리다가 "땡" 종이 울림 (빵마다 다른 종 멜로디)</summary>
        static float[] MakeOven(int[] motif, int seed)
        {
            float gap = motif.Length >= 5 ? 0.11f : 0.2f;
            float start = 0.34f;
            var b = Buf(start + motif.Length * gap + 1.8f);
            var r = new System.Random(seed);
            float t = 0f, step = 0.026f;
            while (t < start - 0.05f)
            {
                Tick(b, t, 0.5f, 2500f, r.Next());
                t += step;
                step *= 1.1f; // 점점 느려지는 딸깍
            }
            for (int j = 0; j < motif.Length; j++)
                Bell(b, start + j * gap, Degree(motif[j]), j == motif.Length - 1 ? 1f : 0.7f);
            return Finish(b, 0.22f, 0.8f);
        }

        /// <summary>주방 타이머 종: 비배음 성분 + 살짝 어긋난 음으로 맥놀이</summary>
        static void Bell(float[] b, float t0, float f, float amp)
        {
            Tick(b, t0, amp * 0.25f, 4000f, (int)f);
            Partial(b, t0, f, amp, 2.2f, 0.001f);
            Partial(b, t0, f * 1.003f, amp * 0.3f, 2.2f, 0.001f);
            Partial(b, t0, f * 2.32f, amp * 0.45f, 4f, 0.0008f);
            Partial(b, t0, f * 4.25f, amp * 0.22f, 7f, 0.0005f);
            Partial(b, t0, f * 6.63f, amp * 0.1f, 11f, 0.0005f);
        }

        /// <summary>아주 짧은 딸깍(고역 잡음)</summary>
        static void Tick(float[] b, float t0, float amp, float hp, int seed)
        {
            var r = new System.Random(seed);
            int s = At(t0), n = At(0.008f);
            float k = 1f - MathF.Exp(-2f * MathF.PI * hp / Rate), lp = 0f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float x = (float)(r.NextDouble() * 2.0 - 1.0);
                lp += (x - lp) * k;
                b[s + i] += amp * (x - lp) * MathF.Exp(-i / (Rate * 0.0015f));
            }
        }

        /// <summary>따르는 물줄기: 흔들리는 대역 잡음</summary>
        static void Pour(float[] b, float t0, float dur, float amp, int seed)
        {
            var r = new System.Random(seed);
            int s = At(t0), n = At(dur);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float t = (float)i / Rate, k = t / dur;
                float x = (float)(r.NextDouble() * 2.0 - 1.0);
                float cut = 0.2f + 0.08f * MathF.Sin(2f * MathF.PI * 9f * t + seed);
                lp1 += (x - lp1) * cut;
                lp2 += (lp1 - lp2) * 0.03f;
                float env = MathF.Min(1f, t / 0.03f) * (1f - k) * (1f - k);
                b[s + i] += amp * 2f * (lp1 - lp2) * env;
            }
        }

        /// <summary>믹서기 모터: 회전이 올라가며 윙윙(배음), 칼날 잡음, 가끔 툭 튀는 덩어리, 끝에 회전이 내려감</summary>
        static void Motor(float[] b, float t0, float dur, float f0, float amp, int seed)
        {
            var r = new System.Random(seed);
            int s = At(t0), n = At(dur);
            double ph = 0;
            float nlp = 0f, outLp = 0f, crunch = 0f;
            const float down = 0.14f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float spin = 1f - MathF.Exp(-t / 0.07f);
                float rel = t > dur - down ? (dur - t) / down : 1f;
                float wob = 1f + 0.045f * MathF.Sin(2f * MathF.PI * 6.3f * t) + 0.025f * MathF.Sin(2f * MathF.PI * 13.7f * t + 1f);
                float f = f0 * (0.35f + 0.65f * spin) * wob * (0.6f + 0.4f * rel);
                ph += 2.0 * Math.PI * f / Rate;
                float v = 0f;
                for (int h = 1; h <= 9; h++) v += (float)Math.Sin(ph * h) / h * ((h & 1) == 0 ? 0.7f : 1f);
                float x = (float)(r.NextDouble() * 2.0 - 1.0);
                nlp += (x - nlp) * 0.3f;
                if (r.NextDouble() < 0.0025) crunch = 1f;
                crunch *= 0.996f;
                float sig = v * 0.45f + nlp * 0.5f + x * crunch * 0.35f;
                outLp += (sig - outLp) * 0.3f;
                float env = MathF.Min(1f, t / 0.05f) * rel * (0.85f + 0.15f * MathF.Sin(2f * MathF.PI * 4.1f * t));
                b[s + i] += amp * outLp * env;
            }
        }

        /// <summary>피치카토 한 음 + 물방울 "퐁" (맛마다 다른 음)</summary>
        static float[] MakeAttack(float freq, int seed)
        {
            var b = Buf(0.45f);
            Pluck(b, 0f, freq, 1f, 0.990f, 100 + seed);
            Bloop(b, 0f, freq * 0.5f, freq, 0.035f, 0.35f);
            return Finish(b, 0.14f, 0.5f);
        }

        /// <summary>거품이 터지는 "뽁" + 높은 글로켄슈필 반짝임</summary>
        static float[] MakeKill(float freq, int seed)
        {
            var b = Buf(0.8f);
            Bloop(b, 0f, 380f, 1150f, 0.045f, 0.7f);
            Glock(b, 0.02f, freq, 0.75f, 7f);
            return Finish(b, 0.18f, 0.55f);
        }

        /// <summary>대장 생쥐 처치: 낮은 피치카토 위로 F장조 아르페지오</summary>
        static float[] MakeBossKill()
        {
            var b = Buf(2.4f);
            Pluck(b, 0f, F3, 0.9f, 0.997f, 7);
            Pluck(b, 0f, F3 * 1.5f, 0.5f, 0.997f, 8);
            var arp = new[] { F5, A5, C6, F6, A6, C7 };
            for (int i = 0; i < arp.Length; i++) Glock(b, 0.02f + i * 0.075f, arp[i], i == arp.Length - 1 ? 1f : 0.75f, 2.6f);
            Bloop(b, 0f, 300f, 900f, 0.06f, 0.6f);
            return Finish(b, 0.25f, 0.85f);
        }

        static float[] Buf(float sec) => new float[(int)(sec * Rate)];

        static int At(float t) => (int)(t * Rate);
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Lerp(float a, float b, float k) => a + (b - a) * k;

        /// <summary>글로켄슈필: 비배음 성분(2.76·5.4배)이 빨리 사라지는 금속 막대 소리</summary>
        static void Glock(float[] b, float t0, float f, float amp, float decay)
        {
            Partial(b, t0, f, amp, decay, 0.002f);
            Partial(b, t0, f * 2.76f, amp * 0.3f, decay * 3f, 0.001f);
            Partial(b, t0, f * 5.40f, amp * 0.12f, decay * 6f, 0.001f);
        }

        /// <summary>나무 마림바: 기본음 + 4배·10배 성분</summary>
        static void Wood(float[] b, float t0, float f, float amp, float decay)
        {
            Partial(b, t0, f, amp, decay, 0.0015f);
            Partial(b, t0, f * 3.93f, amp * 0.22f, decay * 2.5f, 0.0008f);
            Partial(b, t0, f * 9.8f, amp * 0.05f, decay * 5f, 0.0005f);
        }

        /// <summary>도자기 찻잔이 부딪히는 짧고 높은 소리</summary>
        static void Clink(float[] b, float t0, float amp)
        {
            Partial(b, t0, 2480f, amp, 38f, 0.0005f);
            Partial(b, t0, 3910f, amp * 0.6f, 52f, 0.0005f);
            Partial(b, t0, 5630f, amp * 0.35f, 70f, 0.0005f);
        }

        static void Partial(float[] b, float t0, float f, float amp, float decay, float attack)
        {
            int s = At(t0);
            double w = 2.0 * Math.PI * f / Rate;
            for (int i = 0; s + i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float env = MathF.Exp(-decay * t) * Math.Min(1f, t / attack);
                if (env < 0.0005f && t > attack) break;
                b[s + i] += amp * env * (float)Math.Sin(w * i);
            }
        }

        /// <summary>물방울·거품: 음 높이가 빠르게 올라가는 사인파</summary>
        static void Bloop(float[] b, float t0, float f0, float f1, float dur, float amp)
        {
            int s = At(t0), n = At(dur * 2.5f);
            double phase = 0;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float t = (float)i / Rate;
                float k = Clamp01(t / dur);
                float f = Lerp(f0, f1, 1f - (1f - k) * (1f - k));
                phase += 2.0 * Math.PI * f / Rate;
                float env = Math.Min(1f, t / 0.003f) * MathF.Exp(-t / dur * 2.2f);
                b[s + i] += amp * env * (float)Math.Sin(phase);
            }
        }

        /// <summary>피치카토 현: Karplus-Strong (부드러운 잡음으로 튕김, 감쇠 계수로 울림 길이 조절)</summary>
        static void Pluck(float[] b, float t0, float f, float amp, float damp, int seed)
        {
            var r = new System.Random(seed);
            int period = Math.Max(2, (int)Math.Round(Rate / f));
            var ring = new float[period];
            float prev = 0f;
            for (int i = 0; i < period; i++)
            {
                float n = (float)(r.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.55f + n * 0.45f; // 잡음을 미리 부드럽게 해서 손가락으로 튕긴 느낌
                ring[i] = prev;
            }
            int s = At(t0), idx = 0;
            for (int i = 0; s + i < b.Length; i++)
            {
                int next = (idx + 1) % period;
                float v = ring[idx];
                ring[idx] = (v + ring[next]) * 0.5f * damp;
                float attack = Math.Min(1f, i / (Rate * 0.002f));
                b[s + i] += amp * v * attack;
                idx = next;
            }
        }

        /// <summary>가벼운 홀 잔향(빗살·전역 통과 필터)을 섞고 정규화해 클립으로 만듦. 끝은 부드럽게 줄임.</summary>
        static float[] Finish(float[] dry, float wet, float peak)
        {
            var o = new float[dry.Length];
            int[] combs = { 1557, 1617, 1491, 1422 };
            int[] alls = { 556, 441 };
            var wetBuf = new float[dry.Length];
            foreach (int len in combs)
            {
                var d = new float[len];
                int p = 0;
                float lp = 0f;
                for (int i = 0; i < dry.Length; i++)
                {
                    float y = d[p];
                    lp = y * 0.6f + lp * 0.4f; // 높은 음이 먼저 사라지게
                    d[p] = dry[i] + lp * 0.78f;
                    wetBuf[i] += y * 0.25f;
                    p = (p + 1) % len;
                }
            }
            foreach (int len in alls)
            {
                var d = new float[len];
                int p = 0;
                for (int i = 0; i < dry.Length; i++)
                {
                    float bufOut = d[p];
                    float x = wetBuf[i];
                    d[p] = x + bufOut * 0.5f;
                    wetBuf[i] = bufOut - x;
                    p = (p + 1) % len;
                }
            }
            float max = 1e-6f;
            for (int i = 0; i < o.Length; i++)
            {
                o[i] = dry[i] + wetBuf[i] * wet;
                max = Math.Max(max, Math.Abs(o[i]));
            }
            int fade = Math.Min(o.Length, At(0.08f));
            float g = peak / max;
            for (int i = 0; i < o.Length; i++)
            {
                float k = i >= o.Length - fade ? (float)(o.Length - i) / fade : 1f;
                o[i] *= g * k;
            }
            return o;
        }

        static AudioClip ToClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
