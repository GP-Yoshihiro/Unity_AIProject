using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>実績解除・解放・新記録の通知を画面上部に1件ずつ出す。待ち演出ではなく、操作を妨げない。</summary>
    public sealed class Toast : MonoBehaviour
    {
        public const float ShowSeconds = 1.6f;
        private const float FadeSeconds = 0.25f;

        private readonly Queue<string> _queue = new Queue<string>();
        private Image _panel;
        private Text _text;
        private float _age = float.MaxValue;

        public bool IsShowing => _panel.gameObject.activeSelf;

        /// <summary>出し始めたときに呼ぶ（効果音用）。</summary>
        public event System.Action Shown;

        public void Build(RectTransform canvas)
        {
            _panel = UiBuilder.AddImage("Toast", canvas, ArtKind.Panel, new Color(0.08f, 0.05f, 0.02f, 0.88f));
            UiBuilder.Put(_panel, 0f, 214f, 680f, 58f);
            _panel.gameObject.AddComponent<Outline>().effectColor = new Color(0.86f, 0.7f, 0.34f, 0.9f);
            _text = UiBuilder.AddText("ToastText", _panel.transform, TextAnchor.MiddleCenter);
            UiBuilder.Put(_text, 0f, 0f, 660f, 50f);
            _text.fontSize = 28;
            _text.color = new Color(1f, 0.9f, 0.55f);
            StopAll();
        }

        public void Enqueue(string message) => _queue.Enqueue(message);

        public void StopAll()
        {
            _queue.Clear();
            _age = float.MaxValue;
            _panel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_age >= ShowSeconds)
            {
                if (_queue.Count == 0)
                {
                    _panel.gameObject.SetActive(false);
                    return;
                }
                _text.text = _queue.Dequeue();
                _age = 0f;
                _panel.gameObject.SetActive(true);
                Shown?.Invoke();
            }
            _age += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(Mathf.Min(_age, ShowSeconds - _age) / FadeSeconds);
            var c = _panel.color;
            _panel.color = new Color(c.r, c.g, c.b, 0.88f * alpha);
            var t = _text.color;
            _text.color = new Color(t.r, t.g, t.b, alpha);
        }
    }
}
