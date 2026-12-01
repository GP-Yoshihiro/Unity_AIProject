using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemoryMatch
{
    /// <summary>カードの移動の演出: 山から配る動きと、取ったペアの写しが得点枠へ飛ぶ動き。</summary>
    public sealed class CardFlight : MonoBehaviour
    {
        public const float DealTravel = 0.3f;
        private const float CollectSeconds = 0.45f;

        /// <summary>配る演出の長さ（秒）。最大の盤面でも 2.6 秒。</summary>
        public static float DealSeconds(int count) => Mathf.Min(2.6f, count * 0.05f + DealTravel);

        private sealed class Copy
        {
            public CardView Source;
            public RectTransform Rect;
            public Vector3 From;
            public Transform To;
            public float Age;
            public Action Arrive;
        }

        private readonly List<Copy> _copies = new List<Copy>();
        private Transform _layer;

        public int ActiveCopies => _copies.Count;

        public void Build(Transform layer) => _layer = layer;

        /// <summary>左上から行優先で1枚ずつ配る。返り値は動き始めた枚数（音を鳴らす用）。</summary>
        public static int Deal(CardView[] cards, int count, float progress, Vector2 deck)
        {
            float total = DealSeconds(count);
            float interval = count > 1 ? (total - DealTravel) / (count - 1) : 0f;
            float t = progress * total;
            int started = 0;
            for (int i = 0; i < count; i++)
            {
                float k = progress >= 1f ? 1f : Mathf.Clamp01((t - i * interval) / DealTravel);
                if (t >= i * interval) started++;
                cards[i].ShowDealt(k, deck);
            }
            return progress >= 1f ? count : started;
        }

        /// <summary>
        /// 表のカードの写しを作り、得点枠へ飛ばして縮めて消す。着いたら arrive を呼ぶ。
        /// めくりの回転中なら、表が描かれてから写す。
        /// </summary>
        public void Collect(CardView card, Transform target, Action arrive)
        {
            _copies.Add(new Copy { Source = card, To = target, Arrive = arrive });
        }

        private static void Launch(Copy c, Transform layer)
        {
            var clone = Instantiate(c.Source.gameObject, layer, true);
            Destroy(clone.GetComponent<CardView>());
            c.Rect = (RectTransform)clone.transform;
            c.Rect.localScale = Vector3.one;
            c.Rect.localRotation = Quaternion.identity;
            c.From = c.Source.transform.position;
        }

        /// <summary>写しをすべて消す（R や画面の切り替え用）。</summary>
        public void StopAll()
        {
            foreach (var c in _copies) if (c.Rect != null) Destroy(c.Rect.gameObject);
            _copies.Clear();
        }

        private void Update()
        {
            for (int i = _copies.Count - 1; i >= 0; i--)
            {
                var c = _copies[i];
                if (c.Rect == null)
                {
                    if (c.Source.IsFlipping) continue;
                    Launch(c, _layer);
                }
                c.Age += Time.deltaTime;
                float k = Mathf.Clamp01(c.Age / CollectSeconds);
                float e = k * k * (3f - 2f * k);
                var lift = Vector3.up * (Mathf.Sin(Mathf.PI * k) * 60f * c.Rect.lossyScale.y);
                c.Rect.position = Vector3.Lerp(c.From, c.To.position, e) + lift;
                c.Rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, e);
                if (k < 1f) continue;
                c.Arrive?.Invoke();
                Destroy(c.Rect.gameObject);
                _copies.RemoveAt(i);
            }
        }
    }
}
