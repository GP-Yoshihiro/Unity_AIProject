using System;
using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    /// <summary>
    /// 待ち演出（002 FR-011）の並び。待ち演出の間は通常の操作を受け付けない。
    /// Space（Skip）で並んでいるものをすべて最後まで終わらせ、R/Esc（Clear）では終わりの処理をせず捨てる。
    /// </summary>
    public sealed class WaitQueue
    {
        sealed class Item
        {
            public string Name;
            public float Duration;
            public Action Done;
        }

        readonly Queue<Item> items = new Queue<Item>();
        float elapsed;

        public bool Busy => items.Count > 0;
        public string Current => Busy ? items.Peek().Name : "";
        public float Elapsed => elapsed;
        public float Progress => Busy ? Math.Min(1f, elapsed / Math.Max(1e-4f, items.Peek().Duration)) : 1f;

        public void Add(string name, float duration, Action done = null)
        {
            if (items.Count == 0) elapsed = 0f;
            items.Enqueue(new Item { Name = name, Duration = duration, Done = done });
        }

        public void Update(float dt)
        {
            if (!Busy) return;
            elapsed += dt;
            if (elapsed < items.Peek().Duration) return;
            var item = items.Dequeue();
            elapsed = 0f;
            item.Done?.Invoke();
        }

        /// <summary>並んでいる待ち演出をすべて終わらせる。何もなければ false（その Space は他の操作に使える）。</summary>
        public bool Skip()
        {
            if (!Busy) return false;
            while (items.Count > 0)
            {
                var item = items.Dequeue();
                item.Done?.Invoke();
            }
            elapsed = 0f;
            return true;
        }

        public void Clear()
        {
            items.Clear();
            elapsed = 0f;
        }
    }
}
