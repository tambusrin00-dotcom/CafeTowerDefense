using UnityEngine;

namespace CafeTowerDefense
{
    /// <summary>
    /// 배경 음악: Resources/Audio/CafeBgm (관현악 카페 음악, 이음새 없이 반복).
    /// 켬/끔 상태는 PlayerPrefs에 저장. 게임 배속·정지와 무관하게 계속 흐름.
    /// </summary>
    public class CafeMusic : ISoundSetting
    {
        const string PrefKey = "music_on";
        const string VolumeKey = "music_volume";
        const float Volume = 0.45f; // 음량 100%일 때의 실제 볼륨
        const float FadeTime = 1.2f;
        public const int MaxVolumeStep = 10;

        readonly AudioSource src;
        float target;

        public bool On { get; private set; }
        /// <summary>음량 단계 1~10 (10% 단위)</summary>
        public int VolumeStep { get; private set; }
        float TargetVolume => On ? Volume * VolumeStep / MaxVolumeStep : 0f;

        public void SetVolumeStep(int step)
        {
            VolumeStep = Mathf.Clamp(step, 1, MaxVolumeStep);
            PlayerPrefs.SetInt(VolumeKey, VolumeStep);
            PlayerPrefs.Save();
            target = TargetVolume;
        }

        public CafeMusic(GameObject host)
        {
            if (Object.FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
            src = host.AddComponent<AudioSource>();
            src.clip = Resources.Load<AudioClip>("Audio/CafeBgm");
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.volume = 0f;
            On = PlayerPrefs.GetInt(PrefKey, 1) == 1;
            VolumeStep = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, MaxVolumeStep), 1, MaxVolumeStep);
            target = TargetVolume;
            if (src.clip != null && On) src.Play();
        }

        public void Toggle()
        {
            On = !On;
            PlayerPrefs.SetInt(PrefKey, On ? 1 : 0);
            PlayerPrefs.Save();
            target = TargetVolume;
            if (On && src.clip != null && !src.isPlaying) src.Play();
        }

        /// <summary>CafeApp.Update에서 호출 (실제 시간 기준 페이드)</summary>
        public void Update()
        {
            if (src.clip == null) return;
            src.volume = Mathf.MoveTowards(src.volume, target, Volume / FadeTime * Time.unscaledDeltaTime);
            if (!On && src.volume <= 0f && src.isPlaying) src.Pause();
        }
    }
}
