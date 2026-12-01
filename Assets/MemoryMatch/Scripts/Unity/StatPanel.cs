using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>得点枠。見出し・大きな値・補足を1つの枠に収める。</summary>
    public sealed class StatPanel : MonoBehaviour
    {
        private static readonly Color Idle = new Color(0.45f, 0.38f, 0.2f);
        private static readonly Color Active = new Color(1f, 0.85f, 0.3f);
        private static readonly Color Body = new Color(0.04f, 0.1f, 0.08f, 1f);

        private Image _frame;
        private Image _body;
        private Image _header;
        private Text _title;
        private Text _tag;
        private Text _value;
        private Text _detail;

        private const float BounceSeconds = 0.3f;
        private readonly CountUp _count = new CountUp();
        private bool _counting;
        private float _bounceAge = float.MaxValue;
        private float _tickTimer;

        /// <summary>数え上げで表示中の値。</summary>
        public int ShownValue => _count.Shown;

        /// <summary>数え上げの1段ごとに呼ばれる（音を鳴らす用）。</summary>
        public event System.Action Ticked;

        /// <summary>数値を数え上げで表示する。増えたときだけ枠を弾ませる。</summary>
        public void ShowNumber(string title, int value, string detail, Color color, bool active)
        {
            _counting = true;
            if (value != _count.Target)
            {
                _count.SetTarget(value);
                if (_count.Rising) Bounce();
            }
            Draw(title, Format(_count.Shown), detail, color, active);
        }

        public void Snap()
        {
            _count.Snap();
            if (_value != null && _counting) _value.text = Format(_count.Shown);
        }

        /// <summary>着地や加点で枠を少し大きくして戻す。</summary>
        public void Bounce() => _bounceAge = 0f;

        private static string Format(int value) => value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        private void Update()
        {
            if (_counting && _count.IsCounting)
            {
                _count.Advance(Time.deltaTime);
                _value.text = Format(_count.Shown);
                _tickTimer -= Time.deltaTime;
                if (_tickTimer <= 0f)
                {
                    _tickTimer = 0.06f;
                    Ticked?.Invoke();
                }
            }
            if (_bounceAge < BounceSeconds)
            {
                _bounceAge += Time.deltaTime;
                float s = 1f + 0.08f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_bounceAge / BounceSeconds));
                transform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void Ensure()
        {
            if (_frame != null) return;
            _frame = UiBuilder.AddImage(name + "_Frame", transform, ArtKind.Panel, Idle);
            _body = UiBuilder.AddImage(name + "_Body", transform, ArtKind.Panel, Body);
            _header = UiBuilder.AddImage(name + "_Header", transform, ArtKind.Panel, Color.gray);
            _title = UiBuilder.AddText(name + "_Title", transform, TextAnchor.MiddleLeft);
            _tag = UiBuilder.AddText(name + "_Tag", transform, TextAnchor.MiddleRight);
            _value = UiBuilder.AddText(name + "_Value", transform, TextAnchor.MiddleCenter);
            _detail = UiBuilder.AddText(name + "_Detail", transform, TextAnchor.MiddleLeft);
        }

        public void Place(Vector2 position, Vector2 size)
        {
            Ensure();
            ((RectTransform)transform).anchoredPosition = position;
            float w = size.x, h = size.y;
            UiBuilder.Put(_frame, 0f, 0f, w, h);
            UiBuilder.Put(_body, 0f, 0f, w - 8f, h - 8f);
            UiBuilder.Put(_header, 0f, h / 2f - 20f, w - 14f, 30f);
            UiBuilder.Put(_title, 0f, h / 2f - 20f, w - 38f, 30f);
            UiBuilder.Put(_tag, 0f, h / 2f - 20f, w - 38f, 30f);
            _title.fontSize = 22;
            _tag.fontSize = 19;
        }

        public void Show(string title, string value, string detail, Color color, bool active)
        {
            _counting = false;
            Draw(title, value, detail, color, active);
        }

        private void Draw(string title, string value, string detail, Color color, bool active)
        {
            Ensure();
            bool hasDetail = detail.Length > 0;
            float w = _frame.rectTransform.sizeDelta.x;
            UiBuilder.Put(_value, hasDetail ? -w * 0.18f : 0f, -16f, hasDetail ? w * 0.56f : w - 20f, 46f);
            UiBuilder.Put(_detail, w * 0.29f, -16f, w * 0.34f, 46f);
            _value.fontSize = 48;
            _detail.fontSize = 20;
            _title.text = title;
            _tag.text = active ? "TURN" : "";
            _value.text = value;
            _detail.text = detail;
            _header.color = color;
            _frame.color = active ? Active : Idle;
            _tag.color = Color.white;
            _value.color = active ? Active : Color.white;
            _detail.color = new Color(0.9f, 0.92f, 0.88f);
            _title.color = Color.white;
        }
    }
}
