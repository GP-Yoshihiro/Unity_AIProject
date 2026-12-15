using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>縁のある カードテーブル（001 V4）。色は選んだテーブル色（003 L4）。</summary>
    public sealed class TableArt
    {
        readonly Image felt;
        readonly Image inner;

        public TableArt(Transform parent)
        {
            var root = Ui.Rect(parent, "Table").Stretch();
            Ui.Image(root, "Floor", null, Ui.Hex("#120c08")).rectTransform.Stretch();
            var rail = Ui.Image(root, "Rail", Ui.Round, Ui.Hex("#5a3518"));
            rail.rectTransform.Stretch(8);
            Ui.Image(rail.transform, "RailShine", Ui.Ring, Ui.Hex("#8a5a2e")).rectTransform.Stretch(4);
            felt = Ui.Image(rail.transform, "Felt", Ui.Felt, Color.white);
            felt.type = Image.Type.Simple;
            felt.rectTransform.Stretch(30);
            var mask = Ui.Image(rail.transform, "FeltEdge", Ui.Ring, new Color(0, 0, 0, 0.45f));
            mask.rectTransform.Stretch(28);
            inner = Ui.Image(felt.transform, "Line", Ui.Ring, Ui.Hex("#e8c44a").WithAlpha(0.35f));
            inner.rectTransform.Stretch(22);
        }

        public RectTransform Felt => felt.rectTransform;

        public void SetColor(TableColor color) => felt.color = CardArt.TableFelt(color);
    }
}
