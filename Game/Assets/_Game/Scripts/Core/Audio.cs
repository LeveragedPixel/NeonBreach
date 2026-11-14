using System.Collections.Generic;
using UnityEngine;

namespace NeonBreach
{
    /// <summary>
    /// Sound effects hook. Like the browser version, every game event already calls Sfx.Play("name"), but no
    /// sounds are assigned yet (the old synth sounds were removed). To add one, drop a clip into
    /// Assets/Resources/Sfx/ named after the event (shoot, hurt, levelup, ...) and it plays automatically.
    /// </summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new();
        static readonly Dictionary<string, float> lastPlay = new();
        static AudioSource src;
        public static float Volume = 0.7f;
        public static bool Muted;

        public static void Init(GameObject host)
        {
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.mute = AutoTest.Active; // hidden test: hard mute on top of AudioListener.volume = 0
            foreach (var c in Resources.LoadAll<AudioClip>("Sfx")) clips[c.name] = c;
        }

        public static void Play(string name, float vol = 0.7f)
        {
            if (src == null || Muted || !clips.TryGetValue(name, out var c)) return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var l) && now - l < 0.05f) return; // no machine-gun stacking
            lastPlay[name] = now;
            src.PlayOneShot(c, vol * Volume);
        }
    }

    /// <summary>
    /// Music: a calm and a boss track per sector with a crossfade (the browser MUSIC object). Tracks live in
    /// Assets/Resources/Audio as levelN_calm / levelN_boss. A missing track just stays silent; there is
    /// no menu track yet (audio/menu.mp3 was never made).
    /// </summary>
    public class Music : MonoBehaviour
    {
        AudioSource calm, boss, menu;
        float calmTarget, bossTarget, menuTarget;
        public float Vol = 0.5f;
        public bool Muted;
        float duck = 1;
        bool bossMode;

        public static Music Create(GameObject host)
        {
            var m = host.AddComponent<Music>();
            m.calm = m.Src(); m.boss = m.Src(); m.menu = m.Src();
            return m;
        }

        AudioSource Src() { var s = gameObject.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.volume = 0; s.mute = AutoTest.Active; return s; } // hidden test: hard mute

        public void StartMenu()
        {
            if (menu.clip == null) menu.clip = Resources.Load<AudioClip>("Audio/menu");
            if (menu.clip != null && !menu.isPlaying) menu.Play();
            menuTarget = 1; calmTarget = 0; bossTarget = 0;
        }

        public void SetLevel(int i)
        {
            menuTarget = 0; bossMode = false; duck = 1;
            calm.clip = Resources.Load<AudioClip>($"Audio/level{i + 1}_calm");
            boss.clip = Resources.Load<AudioClip>($"Audio/level{i + 1}_boss");
            calm.volume = 0; boss.volume = 0;
            if (calm.clip != null) calm.Play();
            if (boss.clip != null) boss.Play();
            calmTarget = 1; bossTarget = 0;
        }

        public void ToBoss() { bossMode = true; calmTarget = 0; bossTarget = 1; }
        public void ToCalm() { bossMode = false; calmTarget = 1; bossTarget = 0; }
        public void Duck(bool on) => duck = on ? 0.25f : 1;
        public void StopRun() { calmTarget = 0; bossTarget = 0; }

        public bool BossMode => bossMode;
        public string NowPlaying => calm.isPlaying && calm.volume > 0.01f ? calm.clip?.name : boss.isPlaying && boss.volume > 0.01f ? boss.clip?.name : menu.isPlaying && menu.volume > 0.01f ? menu.clip?.name : null;

        void Update()
        {
            float v = Muted ? 0 : Vol;
            float step = Time.unscaledDeltaTime / 0.8f; // ~0.8 s crossfade, like the browser's 20 x 40 ms
            calm.volume = Mathf.MoveTowards(calm.volume, calmTarget * v * duck, step);
            boss.volume = Mathf.MoveTowards(boss.volume, bossTarget * v * duck, step);
            menu.volume = Mathf.MoveTowards(menu.volume, menuTarget * v, step);
            if (calmTarget == 0 && bossTarget == 0 && calm.volume <= 0 && boss.volume <= 0) { if (calm.isPlaying) calm.Stop(); if (boss.isPlaying) boss.Stop(); }
            if (menuTarget == 0 && menu.volume <= 0 && menu.isPlaying) menu.Stop();
        }
    }
}
