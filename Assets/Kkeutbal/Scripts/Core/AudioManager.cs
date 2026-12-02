using System.Collections.Generic;
using UnityEngine;

namespace Kkeutbal
{
    /// <summary>효과음·배경음 재생. 소리 이름(Key)으로 AudioClip(Value)을 찾습니다.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource sfx;
        private AudioSource bgm;
        public bool Muted { get; private set; }

        private void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            bgm = gameObject.AddComponent<AudioSource>();
            bgm.playOnAwake = false;
            bgm.loop = true;
            bgm.volume = 0.35f;
        }

        private AudioClip Get(string name)
        {
            if (clips.TryGetValue(name, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            clips[name] = clip;     // 없으면 null도 기억해서 다시 찾지 않습니다.
            return clip;
        }

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (Muted) return;
            AudioClip clip = Get(name);
            if (clip == null) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, volume);
        }

        public void PlayMusic()
        {
            AudioClip clip = Get("bgm");
            if (clip == null || bgm.isPlaying) return;
            bgm.clip = clip;
            if (!Muted) bgm.Play();
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            if (Muted) bgm.Pause();
            else if (bgm.clip != null) bgm.Play();
        }
    }
}
