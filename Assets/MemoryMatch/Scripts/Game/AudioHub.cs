using System.Collections.Generic;
using MemoryMatch.Rules;
using UnityEngine;

namespace MemoryMatch.Game
{
    /// <summary>BGM のループと効果音（002 S1〜S6）。音は起動時に合成し、外部ファイルを使わない。</summary>
    public sealed class AudioHub : MonoBehaviour
    {
        const int Rate = 44100;
        const string BgmKey = "mm.bgm";
        const string SeKey = "mm.se";
        const float DuckGain = 0.4f;

        AudioSource bgm;
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly Dictionary<(Sfx, int), AudioClip> clips = new Dictionary<(Sfx, int), AudioClip>();
        readonly Dictionary<Sfx, int> counts = new Dictionary<Sfx, int>();
        bool ducked;
        int next;

        public int BgmStep { get; private set; }
        public int SeStep { get; private set; }
        public string LastSfx { get; private set; } = "";

        void Awake()
        {
            BgmStep = PlayerPrefs.GetInt(BgmKey, Volume.DefaultBgm);
            SeStep = PlayerPrefs.GetInt(SeKey, Volume.DefaultSe);
            bgm = gameObject.AddComponent<AudioSource>();
            bgm.loop = true;
            bgm.playOnAwake = false;
            var data = BgmScore.Render(Rate);
            var clip = AudioClip.Create("Bgm", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            bgm.clip = clip;
            for (int i = 0; i < 10; i++)
            {
                var v = gameObject.AddComponent<AudioSource>();
                v.playOnAwake = false;
                voices.Add(v);
            }
            ApplyBgm();
            bgm.Play();
        }

        public void SetVolumes(int bgmStep, int seStep)
        {
            BgmStep = bgmStep;
            SeStep = seStep;
            PlayerPrefs.SetInt(BgmKey, bgmStep);
            PlayerPrefs.SetInt(SeKey, seStep);
            PlayerPrefs.Save();
            ApplyBgm();
        }

        /// <summary>リザルト中は BGM を小さくする（002 S3）。</summary>
        public void Duck(bool on)
        {
            ducked = on;
            ApplyBgm();
        }

        public void Play(Sfx id, int tier = 1)
        {
            if (SeStep <= 0) return;
            if (!clips.TryGetValue((id, tier), out var clip))
            {
                var data = SfxBank.Render(id, tier, Rate);
                clip = AudioClip.Create(id + "-" + tier, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                clips[(id, tier)] = clip;
            }
            var v = voices[next];
            next = (next + 1) % voices.Count;
            v.Stop();
            v.clip = clip;
            v.volume = Volume.Gain(SeStep);
            v.Play();
            counts[id] = counts.TryGetValue(id, out var c) ? c + 1 : 1;
            LastSfx = id.ToString();
        }

        /// <summary>R / Esc で効果音をすべて止める。BGM は続ける（002 Edge Cases）。</summary>
        public void StopSfx()
        {
            foreach (var v in voices) v.Stop();
        }

        public string Counts()
        {
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add(kv.Key + ":" + kv.Value);
            return string.Join(",", parts);
        }

        public void ResetCounts() => counts.Clear();

        void ApplyBgm()
        {
            if (bgm == null) return;
            bgm.volume = Volume.Gain(BgmStep) * 0.8f * (ducked ? DuckGain : 1f);
            bgm.mute = BgmStep <= 0;
        }
    }
}
