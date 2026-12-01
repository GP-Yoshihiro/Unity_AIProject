using System;
using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>待ち演出の1手順。名前と長さ（秒）。</summary>
    public readonly struct TimelineStep
    {
        public TimelineStep(string name, float seconds)
        {
            Name = name;
            Seconds = Math.Max(0f, seconds);
        }

        public string Name { get; }
        public float Seconds { get; }
    }

    /// <summary>
    /// 待ち演出の手順を順に進める。表示側は ProgressOf を読んで描くだけにする。
    /// 予定にない手順は「終わった」（1）と読めるので、飛ばした後や Clear の後は最終状態が描かれる。
    /// </summary>
    public sealed class Timeline
    {
        private readonly List<TimelineStep> _steps = new List<TimelineStep>();
        private int _index;
        private float _elapsed;

        public bool IsRunning => _index < _steps.Count;
        public string Current => IsRunning ? _steps[_index].Name : "";

        public void Play(params TimelineStep[] steps)
        {
            Clear();
            _steps.AddRange(steps);
            Advance(0f);
        }

        /// <summary>進行中の手順の後ろに足す。何も進んでいなければすぐ始める。</summary>
        public void Append(params TimelineStep[] steps)
        {
            if (!IsRunning) Clear();
            _steps.AddRange(steps);
            Advance(0f);
        }

        public void Advance(float dt)
        {
            _elapsed += Math.Max(0f, dt);
            while (IsRunning && _elapsed >= _steps[_index].Seconds)
            {
                _elapsed -= _steps[_index].Seconds;
                _index++;
            }
            if (!IsRunning) _elapsed = 0f;
        }

        public void Skip()
        {
            _index = _steps.Count;
            _elapsed = 0f;
        }

        public void Clear()
        {
            _steps.Clear();
            _index = 0;
            _elapsed = 0f;
        }

        /// <summary>予定されて未開始なら0、進行中なら0〜1、終わったか予定にないなら1。同名が複数あれば最初の未完了のもの。</summary>
        public float ProgressOf(string name)
        {
            for (int i = _index; i < _steps.Count; i++)
            {
                if (_steps[i].Name != name) continue;
                if (i > _index) return 0f;
                return _steps[i].Seconds <= 0f ? 1f : Math.Min(1f, _elapsed / _steps[i].Seconds);
            }
            return 1f;
        }

        /// <summary>その名前の手順がいくつ終わったか。</summary>
        public int Completed(string name)
        {
            int count = 0;
            for (int i = 0; i < _index && i < _steps.Count; i++) if (_steps[i].Name == name) count++;
            return count;
        }
    }
}
