using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>画面全体に重ねる表示: 暗転、READY/GO、手番の帯、控えめな終わりの暗さ。進み具合を受け取って描くだけ。</summary>
    public sealed class Overlay : MonoBehaviour
    {
        private const float BannerHeight = 96f;
        private const float GoAt = 0.55f;

        private Image _dim;
        private Image _banner;
        private Text _bannerText;
        private Text _call;
        private Image _fade;
        private RectTransform _canvas;

        private float Width => _canvas.rect.width;

        public void Build(RectTransform canvas, Transform belowThis)
        {
            _canvas = canvas;
            _dim = Stretch(UiBuilder.AddImage("Dim", belowThis.parent, ArtKind.Panel, new Color(0f, 0f, 0f, 0.35f)));
            _dim.sprite = null;
            _dim.transform.SetSiblingIndex(belowThis.GetSiblingIndex());

            _banner = UiBuilder.AddImage("TurnBanner", canvas, ArtKind.Panel, Color.white);
            _banner.sprite = null;
            _banner.rectTransform.sizeDelta = new Vector2(Width, BannerHeight);
            _bannerText = UiBuilder.AddText("TurnBannerText", _banner.transform, TextAnchor.MiddleCenter);
            _bannerText.fontSize = 54;
            _bannerText.color = Color.white;
            _bannerText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            _call = UiBuilder.AddText("ReadyGo", canvas, TextAnchor.MiddleCenter);
            _call.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.1f, 0f, 0.9f);

            _fade = Stretch(UiBuilder.AddImage("Fade", canvas, ArtKind.Panel, Color.black));
            _fade.sprite = null;
            StopAll();
        }

        private static Image Stretch(Image image)
        {
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }

        public void StopAll()
        {
            _dim.gameObject.SetActive(false);
            _banner.gameObject.SetActive(false);
            _call.gameObject.SetActive(false);
            _fade.gameObject.SetActive(false);
        }

        public void SetDim(bool on) => _dim.gameObject.SetActive(on);

        /// <summary>暗転。前半で暗くなり、後半で明るくなる。</summary>
        public void Fade(float p)
        {
            float alpha = 1f - Mathf.Abs(2f * p - 1f);
            _fade.gameObject.SetActive(alpha > 0f);
            _fade.color = new Color(0f, 0f, 0f, alpha);
        }

        public static bool IsGo(float p) => p >= GoAt;

        /// <summary>READY → GO!。running でない間は出さない。</summary>
        public void Ready(float p, bool running)
        {
            _call.gameObject.SetActive(running);
            if (!running) return;
            bool go = IsGo(p);
            float local = go ? (p - GoAt) / (1f - GoAt) : p / GoAt;
            _call.text = go ? "GO!" : "READY";
            _call.fontSize = go ? 120 : 84;
            float pop = go ? 1f + 0.35f * Mathf.Exp(-local * 8f) : 1f;
            _call.rectTransform.localScale = Vector3.one * pop;
            var color = go ? new Color(1f, 0.85f, 0.3f) : Color.white;
            color.a = go ? Mathf.Clamp01((1f - local) / 0.3f) : Mathf.Clamp01(local / 0.2f);
            _call.color = color;
        }

        /// <summary>画面を横切る帯。左から入り、止まって、右へ抜ける。</summary>
        public void Banner(float p, bool running, string label, Color color)
        {
            _banner.gameObject.SetActive(running);
            if (!running) return;
            float x = p < 0.25f ? Mathf.Lerp(-Width, 0f, Ease(p / 0.25f))
                    : p > 0.75f ? Mathf.Lerp(0f, Width, Ease((p - 0.75f) / 0.25f)) : 0f;
            _banner.rectTransform.anchoredPosition = new Vector2(x, 0f);
            color.a = 0.9f;
            _banner.color = color;
            _bannerText.text = label;
            _banner.rectTransform.sizeDelta = new Vector2(Width, BannerHeight);
            UiBuilder.Put(_bannerText, 0f, 0f, Width, BannerHeight);
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);
    }
}
