using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>色の決まりと、カードの面・背・テーブルの描き方（001 V3/V4, 003 L4）。</summary>
    public static class CardArt
    {
        public static readonly Color[] SeatColors =
        {
            Ui.Hex("#3d8bff"), Ui.Hex("#e8434f"), Ui.Hex("#ff9a1f"), Ui.Hex("#a95ee8"),
        };

        // 1人用の絵柄: 色が見分けられなくても記号で区別できる（001 SC-003）
        static readonly string[] Symbols = { "★", "●", "▲", "■", "◆", "▼", "♥", "♠", "♣", "♦", "◎", "♪" };
        static readonly Color[] SymbolColors =
        {
            Ui.Hex("#e0a400"), Ui.Hex("#d6303e"), Ui.Hex("#2a8a3e"), Ui.Hex("#2b5fc4"), Ui.Hex("#8e3fc4"), Ui.Hex("#e0701a"),
            Ui.Hex("#c2185b"), Ui.Hex("#263238"), Ui.Hex("#00796b"), Ui.Hex("#d84315"), Ui.Hex("#1565c0"), Ui.Hex("#6d4c41"),
        };

        static readonly Color Paper = Ui.Hex("#fbf8f0");
        static readonly Color Ink = Ui.Hex("#1e1e24");
        static readonly Color RedInk = Ui.Hex("#c8102e");

        public static Color BackColor(CardBack b) => b switch
        {
            CardBack.Blue => Ui.Hex("#1f4e9a"),
            CardBack.Gold => Ui.Hex("#b08a2e"),
            CardBack.Black => Ui.Hex("#24242a"),
            _ => Ui.Hex("#9e1b2f"),
        };

        public static Color TableFelt(TableColor t) => t switch
        {
            TableColor.Red => Ui.Hex("#8a2630"),
            TableColor.Blue => Ui.Hex("#1f4f86"),
            TableColor.Purple => Ui.Hex("#56307a"),
            _ => Ui.Hex("#1d7a43"),
        };

        public static string BackName(CardBack b) => b switch
        {
            CardBack.Blue => "青", CardBack.Gold => "金", CardBack.Black => "黒", _ => "赤",
        };

        public static string TableName(TableColor t) => t switch
        {
            TableColor.Red => "赤", TableColor.Blue => "青", TableColor.Purple => "紫", _ => "緑",
        };

        /// <summary>カードの背: 地色・模様・白い縁・中央の飾り。</summary>
        public static void BuildBack(RectTransform root, Vector2 size, CardBack back)
        {
            var color = BackColor(back);
            Ui.Image(root, "Edge", Ui.Round, Color.white).rectTransform.Stretch();
            Ui.Image(root, "Field", Ui.Round, color).rectTransform.Stretch(size.x * 0.06f);
            var pat = Ui.Image(root, "Pattern", Ui.Pattern, Color.white.WithAlpha(0.35f));
            pat.type = Image.Type.Tiled;
            pat.pixelsPerUnitMultiplier = 3f;
            pat.rectTransform.Stretch(size.x * 0.1f);
            Ui.Image(root, "Frame", Ui.Ring, Color.white.WithAlpha(0.7f)).rectTransform.Stretch(size.x * 0.13f);
            var emblem = Ui.Image(root, "Emblem", Ui.Circle, Color.white.WithAlpha(0.9f));
            emblem.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size.x * 0.38f);
            var inner = Ui.Image(emblem.transform, "Dot", Ui.Circle, color);
            inner.rectTransform.Stretch(size.x * 0.04f);
            Ui.Text(inner.transform, "Mark", "♠", (int)(size.x * 0.2f), Color.white).rectTransform.Stretch();
        }

        /// <summary>カードの面。トランプは角の数字とスート、A〜10 は数字と同じ個数のマーク、J/Q/K は絵札。</summary>
        public static void BuildFront(RectTransform root, Vector2 size, Face face)
        {
            Ui.Image(root, "Paper", Ui.Round, Paper).rectTransform.Stretch();
            Ui.Image(root, "Line", Ui.Ring, Ink.WithAlpha(0.15f)).rectTransform.Stretch(2);
            if (face.IsTrump) BuildTrump(root, size, face);
            else BuildSymbol(root, size, face.Rank);
        }

        static void BuildSymbol(RectTransform root, Vector2 size, int index)
        {
            string mark = Symbols[index % Symbols.Length];
            var color = SymbolColors[index % SymbolColors.Length];
            Corner(root, size, mark, "", color, false);
            Corner(root, size, mark, "", color, true);
            var frame = Ui.Image(root, "Frame", Ui.Ring, color.WithAlpha(0.35f));
            frame.rectTransform.Stretch(size.x * 0.2f);
            Ui.Text(root, "Center", mark, (int)(size.x * 0.5f), color).rectTransform.Stretch();
        }

        static void BuildTrump(RectTransform root, Vector2 size, Face face)
        {
            string suit = Face.SuitMarks[face.Suit];
            string rank = Face.RankLabels[face.Rank];
            var color = face.IsRed ? RedInk : Ink;
            Corner(root, size, rank, suit, color, false);
            Corner(root, size, rank, suit, color, true);

            if (face.Rank >= 11)
            {
                var court = Ui.Image(root, "Court", Ui.Round, (face.IsRed ? Ui.Hex("#fde4e4") : Ui.Hex("#e3e8f5")));
                court.rectTransform.Stretch(size.x * 0.2f);
                Ui.Image(court.transform, "Border", Ui.Ring, Ui.Hex("#c9a227")).rectTransform.Stretch();
                string crown = face.Rank == 13 ? "♚" : face.Rank == 12 ? "♛" : "♞";
                var c = Ui.Text(court.transform, "Crown", crown, (int)(size.x * 0.3f), Ui.Hex("#c9a227"));
                c.rectTransform.Place(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(size.x, size.x * 0.32f));
                var r = Ui.Text(court.transform, "Rank", rank, (int)(size.x * 0.36f), color);
                r.fontStyle = FontStyle.Bold;
                r.rectTransform.Place(new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(size.x, size.x * 0.4f));
                Ui.Text(court.transform, "Suit", suit, (int)(size.x * 0.2f), color).rectTransform
                    .Place(new Vector2(0.5f, 0.17f), Vector2.zero, new Vector2(size.x, size.x * 0.22f));
                return;
            }

            if (face.Rank == 1)
            {
                Ui.Text(root, "Ace", suit, (int)(size.x * 0.55f), color).rectTransform.Stretch();
                return;
            }

            int pipSize = (int)(size.x * (face.Rank <= 3 ? 0.24f : 0.19f));
            foreach (var p in Pips(face.Rank))
            {
                var t = Ui.Text(root, "Pip", suit, pipSize, color);
                t.rectTransform.Place(new Vector2(0.5f + p.x * 0.27f, 0.5f + p.y * 0.36f), Vector2.zero, Vector2.one * pipSize * 1.2f);
                if (p.y < -0.01f) t.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            }
        }

        static void Corner(RectTransform root, Vector2 size, string rank, string suit, Color color, bool flipped)
        {
            var box = Ui.Rect(root, flipped ? "CornerBR" : "CornerTL");
            var w = size.x * 0.24f;
            box.Place(flipped ? new Vector2(1, 0) : new Vector2(0, 1), flipped ? new Vector2(-w * 0.55f, w * 0.85f) : new Vector2(w * 0.55f, -w * 0.85f),
                new Vector2(w, w * 1.6f));
            if (flipped) box.localRotation = Quaternion.Euler(0, 0, 180);
            var r = Ui.Text(box, "Rank", rank, (int)(size.x * (rank.Length > 1 ? 0.15f : 0.18f)), color);
            r.fontStyle = FontStyle.Bold;
            r.rectTransform.Place(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(w, w * 0.8f));
            if (suit.Length > 0)
                Ui.Text(box, "Suit", suit, (int)(size.x * 0.14f), color).rectTransform.Place(new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(w, w * 0.7f));
        }

        // A〜10 のマークの並び（x: -1..1, y: -1..1）
        static Vector2[] Pips(int rank)
        {
            switch (rank)
            {
                case 2: return new[] { V(0, 1), V(0, -1) };
                case 3: return new[] { V(0, 1), V(0, 0), V(0, -1) };
                case 4: return new[] { V(-1, 1), V(1, 1), V(-1, -1), V(1, -1) };
                case 5: return new[] { V(-1, 1), V(1, 1), V(0, 0), V(-1, -1), V(1, -1) };
                case 6: return new[] { V(-1, 1), V(1, 1), V(-1, 0), V(1, 0), V(-1, -1), V(1, -1) };
                case 7: return new[] { V(-1, 1), V(1, 1), V(0, 0.5f), V(-1, 0), V(1, 0), V(-1, -1), V(1, -1) };
                case 8: return new[] { V(-1, 1), V(1, 1), V(0, 0.5f), V(-1, 0), V(1, 0), V(0, -0.5f), V(-1, -1), V(1, -1) };
                case 9: return new[] { V(-1, 1), V(1, 1), V(-1, 0.33f), V(1, 0.33f), V(0, 0), V(-1, -0.33f), V(1, -0.33f), V(-1, -1), V(1, -1) };
                default:
                    return new[]
                    {
                        V(-1, 1), V(1, 1), V(0, 0.66f), V(-1, 0.33f), V(1, 0.33f), V(-1, -0.33f), V(1, -0.33f), V(0, -0.66f), V(-1, -1), V(1, -1),
                    };
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
