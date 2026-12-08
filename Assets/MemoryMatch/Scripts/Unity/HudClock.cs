using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>得点枠の左右の空きに、BEST・ステージ（左）と時間（右）を出す。加算・回復の量は時間の下に短く出す。</summary>
    public sealed class HudClock : MonoBehaviour
    {
        private const float PopSeconds = 0.8f;
        private const float Y = 276f;

        private Text _left;
        private Text _right;
        private Text _pop;
        private float _popAge = float.MaxValue;

        public void Build(RectTransform canvas)
        {
            _left = Add("HudLeft", canvas, -566f, TextAnchor.MiddleCenter);
            _right = Add("HudRight", canvas, 566f, TextAnchor.MiddleCenter);
            _pop = Add("HudPop", canvas, 566f, TextAnchor.MiddleCenter);
            _pop.rectTransform.anchoredPosition = new Vector2(566f, Y - 62f);
            _pop.fontSize = 26;
            Hide();
        }

        private static Text Add(string name, Transform parent, float x, TextAnchor anchor)
        {
            var text = UiBuilder.AddText(name, parent, anchor);
            UiBuilder.Put(text, x, Y, 140f, 96f);
            text.fontSize = 24;
            text.lineSpacing = 1.05f;
            text.color = new Color(1f, 0.93f, 0.72f);
            text.supportRichText = true;
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            return text;
        }

        /// <summary>left / right は「見出し\n値」。空なら出さない。</summary>
        public void Show(string left, string right)
        {
            _left.text = left;
            _right.text = right;
            _left.gameObject.SetActive(left != "");
            _right.gameObject.SetActive(right != "");
        }

        /// <summary>「+5.0」などを時間の下に出す。</summary>
        public void Pop(string text, Color color)
        {
            _pop.text = text;
            _pop.color = color;
            _popAge = 0f;
            _pop.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _left.gameObject.SetActive(false);
            _right.gameObject.SetActive(false);
            _pop.gameObject.SetActive(false);
            _popAge = float.MaxValue;
        }

        private void Update()
        {
            if (_popAge >= PopSeconds) return;
            _popAge += Time.deltaTime;
            float k = Mathf.Clamp01(_popAge / PopSeconds);
            _pop.rectTransform.anchoredPosition = new Vector2(566f, Y - 62f - k * 14f);
            var c = _pop.color;
            _pop.color = new Color(c.r, c.g, c.b, 1f - k * k);
            if (_popAge >= PopSeconds) _pop.gameObject.SetActive(false);
        }
    }
}
