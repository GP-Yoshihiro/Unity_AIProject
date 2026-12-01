using System.Collections.Generic;
using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>カード1枚の表示。裏の間は絵柄の情報を持たない。</summary>
    public sealed class CardView : MonoBehaviour
    {
        private static readonly Color MatchedColor = new Color(0.86f, 0.84f, 0.74f);

        private static readonly string[] Symbols = { "●", "▲", "■", "◆", "★", "♥", "♠", "♣", "▼", "＋", "×", "♪" };
        private static readonly Color[] SymbolColors =
        {
            new Color(0.85f, 0.15f, 0.15f), new Color(0.1f, 0.5f, 0.15f), new Color(0.1f, 0.3f, 0.85f),
            new Color(0.55f, 0.15f, 0.7f), new Color(0.75f, 0.45f, 0f), new Color(0.85f, 0.2f, 0.5f),
            new Color(0.1f, 0.1f, 0.1f), new Color(0f, 0.45f, 0.45f), new Color(0.45f, 0.3f, 0.1f), new Color(0.35f, 0.35f, 0.85f), new Color(0.7f, 0.1f, 0.1f), new Color(0.2f, 0.4f, 0.2f),
        };

        private static readonly Color RedSuit = new Color(0.8f, 0.06f, 0.1f);
        private static readonly Color BlackSuit = new Color(0.08f, 0.08f, 0.1f);

        /// <summary>めくりの回転の長さ。半分で幅が0になり、そこで面を差し替える。</summary>
        public const float FlipSeconds = 0.24f;
        private const float MotionSeconds = 0.45f;
        private const float GlowSeconds = 0.5f;
        private static readonly Color GlowColor = new Color(1f, 0.9f, 0.45f, 0.75f);

        [SerializeField] private Image background;
        [SerializeField] private Text symbol;
        [SerializeField] private Text owner;

        private readonly List<Text> _pips = new List<Text>();
        private Image _court;
        private Image _chip;
        private Text _topIndex;
        private Text _bottomIndex;
        private Image _glow;
        private Vector2 _size;
        private float _bounceAge = float.MaxValue;
        private float _wiggleAge = float.MaxValue;
        private float _flipAge = float.MaxValue;
        private float _glowAge = float.MaxValue;
        private bool _shownUp;
        private bool _flipToUp;
        private System.Action _pendingDraw;

        /// <summary>並べたときの定位置。配る動きの行き先。</summary>
        public Vector2 Home { get; private set; }
        public bool IsFlipping => _flipAge < FlipSeconds;

        private void Ensure()
        {
            if (_court != null) return;
            var shadow = background.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(3f, -4f);

            _court = UiBuilder.AddImage("Court", transform, ArtKind.CourtFrame, Color.white);
            symbol.transform.SetAsLastSibling();
            symbol.fontStyle = FontStyle.Bold;
            symbol.raycastTarget = false;
            _topIndex = UiBuilder.AddText("TopIndex", transform, TextAnchor.UpperCenter);
            _bottomIndex = UiBuilder.AddText("BottomIndex", transform, TextAnchor.UpperCenter);
            _bottomIndex.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            _topIndex.lineSpacing = _bottomIndex.lineSpacing = 0.8f;
            _chip = UiBuilder.AddImage("OwnerChip", transform, ArtKind.Chip, Color.white);
            owner.transform.SetParent(_chip.transform, false);
            owner.color = Color.white;
            owner.horizontalOverflow = HorizontalWrapMode.Overflow;
            owner.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = owner.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            _glow = UiBuilder.AddImage("Glow", transform, ArtKind.CardFront, Color.clear);
            _glow.gameObject.SetActive(false);
        }

        /// <summary>
        /// 表裏を描く。animate なら横回転し、幅が0になった時点で draw を呼ぶ（それまでは前の面のまま）。
        /// 回転中に再び呼ばれたら、差し替える面だけを新しくする。
        /// </summary>
        public void Present(bool faceUp, System.Action draw, bool animate)
        {
            Ensure();
            if (_flipAge < FlipSeconds / 2f)
            {
                _pendingDraw = draw;
                _flipToUp = faceUp;
                return;
            }
            if (animate && faceUp != _shownUp)
            {
                _pendingDraw = draw;
                _flipToUp = faceUp;
                _flipAge = 0f;
                _bounceAge = float.MaxValue;
                return;
            }
            _shownUp = faceUp;
            draw();
        }

        /// <summary>回転を飛ばして最終の面にする。</summary>
        public void Finish()
        {
            if (_flipAge < FlipSeconds) EndFlip();
            ApplyDraw();
            transform.localScale = Vector3.one;
        }

        /// <summary>配る動き。k=0 は山の位置で見えず、k=1 で定位置。</summary>
        public void ShowDealt(float k, Vector2 deck)
        {
            var rect = (RectTransform)transform;
            if (k >= 1f)
            {
                rect.anchoredPosition = Home;
                if (!IsFlipping && _bounceAge >= MotionSeconds) transform.localScale = Vector3.one;
                if (_wiggleAge >= MotionSeconds) transform.localRotation = Quaternion.identity;
                return;
            }
            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            rect.anchoredPosition = Vector2.LerpUnclamped(deck, Home, e);
            transform.localScale = k <= 0f ? Vector3.zero : Vector3.one;
            transform.localRotation = Quaternion.Euler(0f, 0f, (1f - e) * 25f);
        }

        /// <summary>祭り演出で1回だけ光る。</summary>
        public void Glow(float delay) => _glowAge = -delay;

        private void ApplyDraw()
        {
            if (_pendingDraw == null) return;
            _shownUp = _flipToUp;
            var draw = _pendingDraw;
            _pendingDraw = null;
            draw();
        }

        private void EndFlip()
        {
            _flipAge = float.MaxValue;
            if (_flipToUp) _bounceAge = 0f;
        }

        public void ShowBack()
        {
            Ensure();
            ArtImage.Apply(background, ArtKind.CardBack);
            background.color = Color.white;
            ClearFace();
        }

        private void ClearFace()
        {
            symbol.text = _topIndex.text = _bottomIndex.text = owner.text = "";
            _court.gameObject.SetActive(false);
            _chip.gameObject.SetActive(false);
            foreach (var pip in _pips)
            {
                pip.text = "";
                pip.gameObject.SetActive(false);
            }
        }

        public void ShowFront(int card, bool trump, bool matched, string ownerLabel, Color ownerColor)
        {
            Ensure();
            ClearFace();
            ArtImage.Apply(background, ArtKind.CardFront);
            background.color = matched ? MatchedColor : Color.white;

            if (trump) ShowTrump(new TrumpFace(card));
            else
            {
                symbol.text = Symbols[card];
                symbol.fontSize = Mathf.RoundToInt(_size.x * 0.8f);
                SetIndex(Symbols[card], SymbolColors[card], 0.18f);
            }

            if (ownerLabel.Length > 0)
            {
                _chip.gameObject.SetActive(true);
                _chip.transform.SetAsLastSibling();
                _chip.color = ownerColor;
                owner.text = ownerLabel;
            }
        }

        private void ShowTrump(TrumpFace face)
        {
            var color = face.IsRed ? RedSuit : BlackSuit;
            SetIndex(face.Rank + "\n" + face.Suit, color, 0.25f);
            if (face.IsCourt)
            {
                _court.gameObject.SetActive(true);
                symbol.text = face.Rank + "\n" + face.Suit;
                symbol.fontSize = Mathf.RoundToInt(_size.x * 0.34f);
                return;
            }

            var pips = face.Pips;
            float scale = pips.Count == 1 ? 0.55f : 0.23f;
            while (_pips.Count < pips.Count) _pips.Add(UiBuilder.AddText("Pip", transform, TextAnchor.MiddleCenter, false));
            for (int i = 0; i < pips.Count; i++)
            {
                var pip = _pips[i];
                pip.gameObject.SetActive(true);
                pip.text = face.Suit;
                pip.color = color;
                pip.fontSize = Mathf.RoundToInt(_size.x * scale);
                UiBuilder.Put(pip, pips[i].x * _size.x * 0.16f, pips[i].y * _size.y * 0.33f, _size.x * 0.3f, _size.x * 0.3f);
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, pips[i].y < -0.01f ? 180f : 0f);
            }
        }

        private void SetIndex(string text, Color color, float scale)
        {
            symbol.color = color;
            foreach (var index in new[] { _topIndex, _bottomIndex })
            {
                index.text = text;
                index.color = color;
                index.fontSize = Mathf.RoundToInt(_size.x * scale);
            }
        }

        /// <summary>ミスしたときに左右へ揺れる。</summary>
        public void Wiggle() => _wiggleAge = 0f;

        public void ResetMotion()
        {
            ApplyDraw();
            _bounceAge = _wiggleAge = _flipAge = _glowAge = float.MaxValue;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            ((RectTransform)transform).anchoredPosition = Home;
            if (_glow != null) _glow.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_flipAge < FlipSeconds)
            {
                float half = FlipSeconds / 2f;
                bool firstHalf = _flipAge < half;
                _flipAge += Time.deltaTime;
                if (firstHalf && _flipAge >= half) ApplyDraw();
                float width = _flipAge < half ? 1f - _flipAge / half : Mathf.Clamp01((_flipAge - half) / half);
                transform.localScale = new Vector3(width, 1f, 1f);
                if (_flipAge >= FlipSeconds)
                {
                    ApplyDraw();
                    transform.localScale = Vector3.one;
                    EndFlip();
                }
            }
            else if (_bounceAge < MotionSeconds)
            {
                _bounceAge += Time.deltaTime;
                float k = Mathf.Clamp01(1f - _bounceAge / MotionSeconds);
                float bounce = 1f + 0.08f * k * Mathf.Cos(_bounceAge * 22f);
                transform.localScale = new Vector3(bounce, bounce, 1f);
                if (_bounceAge >= MotionSeconds) transform.localScale = Vector3.one;
            }
            if (_glowAge < GlowSeconds)
            {
                _glowAge += Time.deltaTime;
                bool on = _glowAge >= 0f && _glowAge < GlowSeconds;
                if (on && !_glow.gameObject.activeSelf) _glow.transform.SetAsLastSibling();
                _glow.gameObject.SetActive(on);
                var c = GlowColor;
                c.a *= Mathf.Sin(Mathf.PI * Mathf.Clamp01(_glowAge / GlowSeconds));
                _glow.color = c;
            }
            if (_wiggleAge < MotionSeconds)
            {
                _wiggleAge += Time.deltaTime;
                float k = Mathf.Clamp01(1f - _wiggleAge / MotionSeconds);
                transform.localRotation = Quaternion.Euler(0f, 0f, 9f * k * Mathf.Sin(_wiggleAge * 40f));
                if (_wiggleAge >= MotionSeconds) transform.localRotation = Quaternion.identity;
            }
        }

        public void Place(Vector2 position, Vector2 size)
        {
            Ensure();
            _size = size;
            Home = position;
            float w = size.x, h = size.y;
            UiBuilder.Put(background, position.x, position.y, w, h);
            UiBuilder.Put(_glow, 0f, 0f, w + 10f, h + 10f);
            UiBuilder.Put(symbol, 0f, 0f, w, h);
            symbol.alignment = TextAnchor.MiddleCenter;
            symbol.lineSpacing = 0.85f;
            UiBuilder.Put(_court, 0f, 0f, w * 0.52f, h * 0.76f);
            UiBuilder.Put(_topIndex, -w * 0.36f, 0f, w * 0.26f, h * 0.94f);
            UiBuilder.Put(_bottomIndex, w * 0.36f, 0f, w * 0.26f, h * 0.94f);
            float chip = Mathf.Min(34f, w * 0.38f);
            UiBuilder.Put(_chip, -w * 0.35f, -h * 0.4f, chip, chip);
            UiBuilder.Put(owner, 0f, 0f, chip, chip);
            owner.alignment = TextAnchor.MiddleCenter;
            owner.fontStyle = FontStyle.Bold;
            owner.fontSize = 12;
        }
    }
}
