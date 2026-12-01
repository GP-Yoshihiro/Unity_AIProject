using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>祭り演出: 紙吹雪と、盤面に残ったカードが左上から順に1回ずつ光る。コンボ最大段階より大きく長い。</summary>
    public sealed class Celebration : MonoBehaviour
    {
        private const int PieceCount = 200;
        private const float Seconds = 3.2f;
        private const float GlowStep = 0.06f;

        private sealed class Piece
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Sway;
            public float Spin;
            public float Delay;
            public float Age;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private float _age = float.MaxValue;
        private float _glowEnd;
        private RectTransform _layer;

        public bool IsPlaying => _age < Mathf.Max(Seconds, _glowEnd);

        public void Build(RectTransform layer)
        {
            _layer = layer;
            for (int i = 0; i < PieceCount; i++)
            {
                var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(layer, false);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                go.SetActive(false);
                _pieces.Add(new Piece { Rect = (RectTransform)go.transform, Image = image });
            }
        }

        public void Play(IEnumerable<CardView> cards)
        {
            _age = 0f;
            var half = _layer.rect.size / 2f;
            foreach (var p in _pieces)
            {
                p.Delay = Random.Range(0f, 0.8f);
                p.Age = 0f;
                p.Rect.anchoredPosition = new Vector2(Random.Range(-half.x, half.x), half.y + Random.Range(10f, 80f));
                p.Rect.sizeDelta = new Vector2(Random.Range(8f, 14f), Random.Range(14f, 22f));
                p.Velocity = new Vector2(Random.Range(-60f, 60f), -Random.Range(180f, 320f));
                p.Sway = Random.Range(0f, Mathf.PI * 2f);
                p.Spin = Random.Range(-400f, 400f);
                p.Image.color = Color.HSVToRGB(Random.value, 0.65f, 1f);
                p.Rect.gameObject.SetActive(false);
            }
            var list = cards.ToList();
            for (int i = 0; i < list.Count; i++) list[i].Glow(0.3f + i * GlowStep);
            _glowEnd = 0.3f + list.Count * GlowStep + 0.5f;
        }

        public void StopAll()
        {
            _age = float.MaxValue;
            foreach (var p in _pieces) p.Rect.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            float dt = Time.deltaTime;
            _age += dt;
            foreach (var p in _pieces)
            {
                p.Age += dt;
                bool alive = p.Age >= p.Delay && _age < Seconds;
                p.Rect.gameObject.SetActive(alive);
                if (!alive) continue;
                p.Rect.anchoredPosition += (p.Velocity + Vector2.right * (Mathf.Sin(p.Age * 3f + p.Sway) * 80f)) * dt;
                p.Rect.Rotate(0f, 0f, p.Spin * dt);
                var c = p.Image.color;
                c.a = Mathf.Clamp01((Seconds - _age) / 0.6f);
                p.Image.color = c;
            }
            if (!IsPlaying) StopAll();
        }
    }
}
