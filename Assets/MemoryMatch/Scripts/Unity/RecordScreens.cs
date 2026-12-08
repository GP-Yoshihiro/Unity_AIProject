using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>ランキング画面・実績一覧（全画面）と、リザルトに重ねるイニシャル入力。文字を受け取って描くだけ。</summary>
    public sealed class RecordScreens : MonoBehaviour
    {
        private Image _screen;
        private Text _title;
        private Text _body;
        private Text _help;
        private Image _initials;
        private Text _initialsText;

        public void Build(RectTransform canvas)
        {
            _screen = UiBuilder.AddImage("RecordScreen", canvas, ArtKind.Panel, new Color(0.05f, 0.12f, 0.08f, 0.96f));
            var rect = _screen.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(70f, 40f);
            rect.offsetMax = new Vector2(-70f, -40f);
            _screen.gameObject.AddComponent<Outline>().effectColor = new Color(0.86f, 0.7f, 0.34f, 0.9f);

            _title = UiBuilder.AddText("RecordTitle", _screen.transform, TextAnchor.MiddleCenter);
            UiBuilder.Put(_title, 0f, 270f, 1000f, 60f);
            _title.fontSize = 42;
            _title.color = new Color(1f, 0.85f, 0.4f);

            _body = UiBuilder.AddText("RecordBody", _screen.transform, TextAnchor.UpperLeft, false);
            UiBuilder.Put(_body, 0f, -10f, 1000f, 480f);
            _body.fontSize = 26;
            _body.lineSpacing = 1.1f;
            _body.color = Color.white;
            _body.supportRichText = true;

            _help = UiBuilder.AddText("RecordHelp", _screen.transform, TextAnchor.MiddleCenter, false);
            UiBuilder.Put(_help, 0f, -275f, 1000f, 36f);
            _help.fontSize = 22;
            _help.color = new Color(0.85f, 0.85f, 0.8f);

            _initials = UiBuilder.AddImage("InitialsPanel", canvas, ArtKind.Panel, new Color(0.08f, 0.05f, 0.02f, 0.94f));
            UiBuilder.Put(_initials, 0f, 40f, 520f, 250f);
            _initials.gameObject.AddComponent<Outline>().effectColor = new Color(0.86f, 0.7f, 0.34f, 0.9f);
            _initialsText = UiBuilder.AddText("InitialsText", _initials.transform, TextAnchor.MiddleCenter);
            UiBuilder.Put(_initialsText, 0f, 0f, 500f, 240f);
            _initialsText.fontSize = 30;
            _initialsText.color = Color.white;
            _initialsText.supportRichText = true;
            HideAll();
        }

        public void ShowScreen(string title, string body, string help)
        {
            _screen.gameObject.SetActive(true);
            _screen.transform.SetAsLastSibling();
            _title.text = title;
            _body.text = body;
            _help.text = help;
        }

        /// <summary>選んでいる位置の文字を金色にし、上下に▲▼を付ける。</summary>
        public void ShowInitials(string who, string letters, int position)
        {
            _initials.gameObject.SetActive(true);
            string Mark(string s, int i) => i == position ? $"<color=#FFD84D>{s}</color>" : $"<color=#00000000>{s}</color>";
            string row(string s) => string.Join("   ", new[] { Mark(s, 0), Mark(s, 1), Mark(s, 2) });
            string chars = string.Join("   ", new[] { 0, 1, 2 }.Select(i => i == position ? $"<color=#FFD84D>{letters[i]}</color>" : letters[i].ToString()));
            _initialsText.text = $"<size=30>RANK IN!  {who}</size>\n{row("▲")}\n<size=64>{chars}</size>\n{row("▼")}\n<size=20>←→: Position   ↑↓: Letter   Space: OK</size>";
        }

        public void HideInitials() => _initials.gameObject.SetActive(false);

        public void HideAll()
        {
            _screen.gameObject.SetActive(false);
            _initials.gameObject.SetActive(false);
        }
    }
}
