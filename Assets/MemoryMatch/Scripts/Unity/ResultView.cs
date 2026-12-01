using System;
using System.Globalization;
using System.Linq;
using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>
    /// リザルトを1項目ずつ出す。ソロは盤面の下の帯に左から右へ（最後の2枚を隠さない）、
    /// 対戦は中央に順位を下位から出し、1位を大きくする。
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        public const float RevealSeconds = 0.6f;

        private GameObject _panel;
        private Text _text;

        public void Build(GameObject panel, Text text)
        {
            _panel = panel;
            _text = text;
            _text.supportRichText = true;
        }

        public void Hide() => _panel.SetActive(false);

        /// <summary>shown 項目を出す。最後の項目が出ている途中なら progress でスコアを数え上げる。</summary>
        public void Show(ResultScript script, int shown, float progress, Func<int, string> nameOf, Func<int, int> scoreOf)
        {
            _panel.SetActive(shown > 0);
            if (shown == 0) return;
            var panel = (RectTransform)_panel.transform;
            bool versus = script.Groups.Count > 0;
            panel.anchoredPosition = versus ? Vector2.zero : new Vector2(0f, -321f);
            panel.sizeDelta = versus ? new Vector2(620f, 330f) : new Vector2(1100f, 44f);
            _text.fontSize = versus ? 44 : 26;
            _text.horizontalOverflow = versus ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            _text.text = versus ? DescribeVersus(script, shown, nameOf, scoreOf) : DescribeSolo(script, shown, progress);
        }

        private static string DescribeSolo(ResultScript script, int shown, float progress)
        {
            var lines = script.Lines.Take(shown).ToList();
            bool countingScore = shown == script.Count && progress < 1f;
            if (countingScore) lines[lines.Count - 1] = "SCORE  " + ((int)(script.Score * progress)).ToString("#,0", CultureInfo.InvariantCulture);
            string text = string.Join("    ", lines);
            return shown == script.Count && !countingScore ? text + "    (R: Restart)" : text;
        }

        /// <summary>1位が上の順位表。まだ発表していない行は空けておき、下から埋まっていく。</summary>
        private static string DescribeVersus(ResultScript script, int shown, Func<int, string> nameOf, Func<int, int> scoreOf)
        {
            var revealed = script.Groups.Take(shown).SelectMany(g => g.Players).ToHashSet();
            var rows = script.Groups.Reverse().SelectMany(g => g.Players.Select(p => (g.Rank, Player: p)));
            return string.Join("\n", rows.Select(r =>
            {
                if (!revealed.Contains(r.Player)) return " ";
                string line = $"{r.Rank}. {nameOf(r.Player)}   {scoreOf(r.Player):#,0}";
                return r.Rank == 1 ? $"<size=60><color=#FFD84D>{line}</color></size>" : line;
            }));
        }
    }
}
