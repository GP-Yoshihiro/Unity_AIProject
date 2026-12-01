using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using MemoryMatch.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MemoryMatch
{
    /// <summary>実行時に合成した効果音と BGM を鳴らす。音量は PlayerPrefs に保存する。</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        public const int SampleRate = 22050;
        private const string BgmKey = "MemoryMatch.BgmVolume";
        private const string SeKey = "MemoryMatch.SeVolume";
        private const float DuckedBgm = 0.4f;

        private readonly Dictionary<(SoundId, int), AudioClip> _clips = new Dictionary<(SoundId, int), AudioClip>();
        private readonly Dictionary<SoundId, int> _counts = new Dictionary<SoundId, int>();
        private AudioSource _bgm;
        private AudioSource _se;
        private VolumeSettings _volume;
        private bool _ducked;

        public bool BgmPlaying => _bgm != null && _bgm.isPlaying;
        public long BuildMilliseconds { get; private set; }

        /// <summary>鳴らした回数。音量0で鳴らさなかったものは数えない。</summary>
        public string Counts => string.Join(" ", _counts.OrderBy(c => c.Key).Select(c => $"{c.Key}={c.Value}"));

        public static VolumeSettings LoadVolume() =>
            new VolumeSettings(PlayerPrefs.GetInt(BgmKey, VolumeSettings.DefaultBgm), PlayerPrefs.GetInt(SeKey, VolumeSettings.DefaultSe));

        public void Build(VolumeSettings volume)
        {
            _volume = volume;
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                var host = Camera.main != null ? Camera.main.gameObject : gameObject;
                host.AddComponent<AudioListener>();
            }

            var watch = Stopwatch.StartNew();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                int levels = id == SoundId.Match ? EffectLevel.Max : 1;
                for (int level = 1; level <= levels; level++) _clips[(id, level)] = Clip($"{id}{level}", Synth.Render(id, level, SampleRate));
            }
            var loop = Clip("JazzLoop", JazzLoop.Render(SampleRate));
            watch.Stop();
            BuildMilliseconds = watch.ElapsedMilliseconds;
            Debug.Log($"[SoundPlayer] synthesized {_clips.Count} effects and BGM in {BuildMilliseconds} ms");

            _se = gameObject.AddComponent<AudioSource>();
            _se.playOnAwake = false;
            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.playOnAwake = false;
            _bgm.loop = true;
            _bgm.clip = loop;
            ApplyVolume();
        }

        private static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>音量を反映して保存する。BGM が0なら止め、0より大きければ流す。</summary>
        public void ApplyVolume()
        {
            PlayerPrefs.SetInt(BgmKey, _volume.Bgm);
            PlayerPrefs.SetInt(SeKey, _volume.Se);
            PlayerPrefs.Save();
            _bgm.volume = VolumeSettings.Gain(_volume.Bgm) * (_ducked ? DuckedBgm : 1f);
            if (_volume.Bgm == 0) _bgm.Stop();
            else if (!_bgm.isPlaying) _bgm.Play();
        }

        /// <summary>リザルト中は BGM を小さくする。</summary>
        public void Duck(bool on)
        {
            if (_ducked == on) return;
            _ducked = on;
            _bgm.volume = VolumeSettings.Gain(_volume.Bgm) * (_ducked ? DuckedBgm : 1f);
        }

        public void Play(SoundId id, int level = 1)
        {
            if (_volume.Se == 0) return;
            if (!_clips.TryGetValue((id, Mathf.Clamp(level, 1, id == SoundId.Match ? EffectLevel.Max : 1)), out var clip)) return;
            _se.PlayOneShot(clip, VolumeSettings.Gain(_volume.Se));
            _counts[id] = _counts.TryGetValue(id, out int n) ? n + 1 : 1;
        }

        /// <summary>鳴っている効果音を止める（BGM は続ける）。</summary>
        public void StopEffects() => _se.Stop();
    }
}
