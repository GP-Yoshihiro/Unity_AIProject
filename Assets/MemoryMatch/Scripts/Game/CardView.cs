using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>盤面のカード 1 枚。めくり・戻しの横回転、弾み、揺れ、配る飛行、光（001 E5, 002 F1〜F3, U7）。</summary>
    public sealed class CardView
    {
        public const float FlipTime = 0.24f;
        public const float BounceTime = 0.15f;
        public const float ShakeTime = 0.35f;
        public const float FlightTime = 0.25f;

        public readonly RectTransform Root;
        public readonly Vector2 Slot;
        public readonly Vector2 Size;
        readonly RectTransform body, front, back;
        readonly Image glow, ownerRing, shadow;
        readonly Text ownerTag;
        readonly Image ownerBadge;

        bool shownUp;
        bool targetUp;
        float flipT = -1f;
        float bounceT = -1f;
        float shakeT = -1f;
        float glowT = -1f;
        float flightDelay, flightT = -1f;
        Vector2 flightFrom;

        public CardView(Transform parent, Vector2 slot, Vector2 size, Face face, CardBack backStyle)
        {
            Slot = slot;
            Size = size;
            Root = Ui.Rect(parent, "Card").Place(new Vector2(0.5f, 0.5f), slot, size);
            shadow = Ui.Image(Root, "Shadow", Ui.Round, new Color(0, 0, 0, 0.35f));
            shadow.rectTransform.Stretch(-3);
            shadow.rectTransform.anchoredPosition = new Vector2(4, -6);
            glow = Ui.Image(Root, "Glow", Ui.Soft, new Color(1f, 0.92f, 0.5f, 0f));
            glow.rectTransform.Stretch(-size.x * 0.35f);
            body = Ui.Rect(Root, "Body").Stretch();
            back = Ui.Rect(body, "Back").Stretch();
            CardArt.BuildBack(back, size, backStyle);
            front = Ui.Rect(body, "Front").Stretch();
            CardArt.BuildFront(front, size, face);
            ownerRing = Ui.Image(body, "OwnerRing", Ui.RingThick, Color.clear);
            ownerRing.rectTransform.Stretch(-2);
            ownerBadge = Ui.Image(Root, "OwnerBadge", Ui.RoundSmall, Color.clear);
            ownerBadge.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 4), new Vector2(size.x * 0.62f, Mathf.Max(22, size.x * 0.24f)));
            ownerTag = Ui.Text(ownerBadge.transform, "Tag", "", (int)Mathf.Max(14, size.x * 0.15f), Color.white);
            ownerTag.fontStyle = FontStyle.Bold;
            ownerTag.rectTransform.Stretch();
            ApplyFace(false);
        }

        public bool FaceUp => targetUp;

        /// <summary>カードの持ち主の印（001 B2, V4）。solo は -1 で金の縁。</summary>
        public void SetOwner(int seat, string label)
        {
            var color = seat >= 0 ? CardArt.SeatColors[seat % 4] : Ui.Hex("#e8c44a");
            ownerRing.color = color;
            if (seat >= 0)
            {
                ownerBadge.color = color;
                ownerTag.text = label;
            }
        }

        public void Flip(bool up)
        {
            if (up == targetUp && flipT < 0) return;
            targetUp = up;
            flipT = 0f;
        }

        public void Snap()
        {
            flipT = -1f;
            flightT = -1f;
            ApplyFace(targetUp);
            body.localScale = Vector3.one;
            Root.anchoredPosition = Slot;
            Root.localScale = Vector3.one;
            Root.gameObject.SetActive(true);
        }

        public void SnapFace(bool up)
        {
            targetUp = up;
            Snap();
        }

        public void Bounce() => bounceT = 0f;
        public void Shake() => shakeT = 0f;
        public void Glow() => glowT = 0f;

        public void FlyFrom(Vector2 from, float delay)
        {
            flightFrom = from;
            flightDelay = delay;
            flightT = 0f;
            Root.anchoredPosition = from;
            Root.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (flightT >= 0)
            {
                flightT += dt;
                float k = (flightT - flightDelay) / FlightTime;
                if (k >= 0) Root.gameObject.SetActive(true);
                k = Mathf.Clamp01(k);
                float e = 1f - (1f - k) * (1f - k);
                Root.anchoredPosition = Vector2.Lerp(flightFrom, Slot, e) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 40f);
                Root.localRotation = Quaternion.Euler(0, 0, (1 - e) * 25f);
                if (k >= 1f)
                {
                    flightT = -1f;
                    Root.localRotation = Quaternion.identity;
                    Root.anchoredPosition = Slot;
                }
            }

            if (flipT >= 0)
            {
                flipT += dt;
                float k = Mathf.Clamp01(flipT / FlipTime);
                if (k >= 0.5f && shownUp != targetUp) ApplyFace(targetUp);
                body.localScale = new Vector3(Mathf.Abs(Mathf.Cos(k * Mathf.PI)), 1f + 0.06f * Mathf.Sin(k * Mathf.PI), 1f);
                if (k >= 1f)
                {
                    flipT = -1f;
                    body.localScale = Vector3.one;
                    if (targetUp) Bounce();
                }
            }

            float scale = 1f;
            if (bounceT >= 0)
            {
                bounceT += dt;
                float k = Mathf.Clamp01(bounceT / BounceTime);
                scale = 1f + 0.08f * Mathf.Sin(k * Mathf.PI);
                if (k >= 1f) bounceT = -1f;
            }
            Root.localScale = Vector3.one * scale;

            if (shakeT >= 0)
            {
                shakeT += dt;
                float k = Mathf.Clamp01(shakeT / ShakeTime);
                float x = Mathf.Sin(k * Mathf.PI * 6f) * 10f * (1f - k);
                if (flightT < 0) Root.anchoredPosition = Slot + new Vector2(x, 0);
                if (k >= 1f)
                {
                    shakeT = -1f;
                    Root.anchoredPosition = Slot;
                }
            }

            if (glowT >= 0)
            {
                glowT += dt;
                float k = Mathf.Clamp01(glowT / 0.6f);
                glow.color = new Color(1f, 0.92f, 0.5f, Mathf.Sin(k * Mathf.PI) * 0.9f);
                if (k >= 1f) glowT = -1f;
            }
        }

        public void StopEffects()
        {
            bounceT = shakeT = glowT = -1f;
            glow.color = new Color(1f, 0.92f, 0.5f, 0f);
            Snap();
        }

        void ApplyFace(bool up)
        {
            shownUp = up;
            front.gameObject.SetActive(up);
            back.gameObject.SetActive(!up);
            ownerRing.enabled = up;
        }
    }
}
