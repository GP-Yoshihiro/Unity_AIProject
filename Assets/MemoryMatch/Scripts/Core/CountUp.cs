using System;

namespace MemoryMatch.Core
{
    /// <summary>得点の数え上げ（減るときは数え下げ）。差の大きさによらず一定時間で追いつく。</summary>
    public sealed class CountUp
    {
        public const float Seconds = 0.5f;

        private float _position;
        private float _rate;

        public CountUp(int initial = 0)
        {
            Shown = Target = initial;
            _position = initial;
        }

        public int Shown { get; private set; }
        public int Target { get; private set; }
        public bool Rising { get; private set; }
        public bool IsCounting => Shown != Target;

        public void SetTarget(int value)
        {
            if (value == Target) return;
            Rising = value > Shown;
            Target = value;
            _position = Shown;
            _rate = Math.Abs(Target - Shown) / Seconds;
        }

        public void Advance(float dt)
        {
            if (!IsCounting) return;
            float step = _rate * Math.Max(0f, dt);
            _position = Target > _position ? Math.Min(Target, _position + step) : Math.Max(Target, _position - step);
            Shown = Math.Abs(Target - _position) < 1e-3f ? Target : (int)_position;
        }

        public void Snap()
        {
            Shown = Target;
            _position = Target;
        }
    }
}
