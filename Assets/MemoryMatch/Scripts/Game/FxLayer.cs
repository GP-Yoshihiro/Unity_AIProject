using System;
using System.Collections.Generic;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>
    /// 見た目だけの演出（001 E1〜E5, 002 F4/F5, U2/U3/U7/U8）。ルールの結果には触れない。
    /// </summary>
    public sealed class FxLayer
    {
        sealed class Particle
        {
            public Image Img;
            public Vector2 Pos, Vel;
            public float Life, Age, Spin, Gravity;
            public Color Color;
            public bool Sway;
        }

        sealed class Pop
        {
            public Text Text;
            public Vector2 From;
            public float Age, Life, Scale;
        }

        sealed class Flight
        {
            public RectTransform Rt;
            public Vector2 From, To;
            public float Age, Delay;
            public Action Arrive;
        }

        readonly RectTransform root;
        readonly RectTransform shakeTarget;
        readonly Image flash, dim;
        readonly RectTransform band;
        readonly Image bandImage;
        readonly Text bandText, bigText;
        readonly List<Particle> particles = new List<Particle>();
        readonly Stack<Image> pool = new Stack<Image>();
        readonly List<Pop> pops = new List<Pop>();
        readonly List<Flight> flights = new List<Flight>();
        float flashT = -1f, flashPeak;
        float shakeT = -1f, shakeAmp;
        float bandT = -1f, bandDur;
        float bigT = -1f, bigDur;
        float confettiLeft;
        float dimTarget, dimNow;
        readonly System.Random rnd = new System.Random(11);

        public FxLayer(Transform parent, RectTransform shakeTarget)
        {
            this.shakeTarget = shakeTarget;
            root = Ui.Rect(parent, "Fx").Stretch();
            dim = Ui.Image(root, "Dim", null, new Color(0, 0, 0, 0));
            dim.rectTransform.Stretch();
            flash = Ui.Image(root, "Flash", null, new Color(1, 1, 0.9f, 0));
            flash.rectTransform.Stretch();
            band = Ui.Rect(root, "Band").Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 150));
            bandImage = Ui.Image(band, "Fill", null, Color.clear);
            bandImage.rectTransform.Stretch();
            bandText = Ui.Text(band, "Text", "", 72, Color.white);
            bandText.fontStyle = FontStyle.Bold;
            bandText.rectTransform.Stretch();
            Ui.Outline(bandText, new Color(0, 0, 0, 0.5f), 3);
            band.gameObject.SetActive(false);
            bigText = Ui.Text(root, "Big", "", 150, Ui.Hex("#ffe27a"));
            bigText.fontStyle = FontStyle.Bold;
            bigText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1600, 220));
            Ui.Outline(bigText, new Color(0.3f, 0.1f, 0f, 0.9f), 5);
            bigText.gameObject.SetActive(false);
        }

        public RectTransform Root => root;
        public int ActiveParticles => particles.Count;

        /// <summary>コンボ演出。段階が上がるほど粒・文字・揺れ・閃光が増える（001 E1, E2）。</summary>
        public void Combo(Vector2 at, int combo, int gained)
        {
            int tier = ComboTier.Tier(combo);
            int n = ComboTier.Particles(tier);
            for (int i = 0; i < n; i++)
            {
                float a = (float)(rnd.NextDouble() * Math.PI * 2);
                float speed = 250f + 120f * tier * (float)rnd.NextDouble();
                var c = Color.HSVToRGB((0.08f + 0.9f * i / n) % 1f, 0.75f, 1f);
                Spawn(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, 0.5f + 0.1f * tier, 12f + 4f * tier, c, 600f, false);
            }
            float scale = ComboTier.TextScale(tier);
            float gap = 30f * scale;
            AddPop(at + new Vector2(0, gap), "+" + gained, 54 * scale, Ui.Hex("#fff3b0"), 0.9f);
            var label = ComboTier.Label(combo);
            if (label.Length > 0) AddPop(at - new Vector2(0, gap * 1.3f), label, 40 * scale, Ui.Hex("#ff9d4d"), 1.0f);
            Shake(ComboTier.Shake(tier));
            Flash(ComboTier.Flash(tier));
        }

        public void AddPop(Vector2 at, string text, float size, Color color, float life)
        {
            var t = Ui.Text(root, "Pop", text, Mathf.RoundToInt(size), color);
            t.fontStyle = FontStyle.Bold;
            t.rectTransform.Place(new Vector2(0.5f, 0.5f), at, new Vector2(800, size * 1.4f));
            Ui.Outline(t, new Color(0.2f, 0.05f, 0, 0.9f), 3);
            pops.Add(new Pop { Text = t, From = at, Life = life, Scale = 1f });
        }

        public void Shake(float amplitude)
        {
            shakeAmp = amplitude;
            shakeT = 0f;
        }

        /// <summary>弱い閃光を 1 回だけ（点滅しない）。</summary>
        public void Flash(float alpha)
        {
            flashPeak = alpha;
            flashT = 0f;
        }

        /// <summary>手番交代の帯（002 U3）。</summary>
        public void Band(string text, Color color, float duration)
        {
            band.gameObject.SetActive(true);
            bandImage.color = color.WithAlpha(0.85f);
            bandText.text = text;
            bandT = 0f;
            bandDur = duration;
        }

        /// <summary>中央の大きな文字（READY / GO! / STAGE CLEAR）。</summary>
        public void Big(string text, float duration)
        {
            bigText.gameObject.SetActive(true);
            bigText.text = text;
            bigT = 0f;
            bigDur = duration;
        }

        public void HideBig()
        {
            bigT = -1f;
            bigText.gameObject.SetActive(false);
        }

        /// <summary>成立したペアの写しを得点枠へ飛ばす（002 F4, F5）。</summary>
        public void FlyCopy(Face face, Vector2 size, Vector2 from, Vector2 to, float delay, Action arrive)
        {
            var rt = Ui.Rect(root, "Copy").Place(new Vector2(0.5f, 0.5f), from, size);
            CardArt.BuildFront(rt, size, face);
            rt.gameObject.SetActive(false);
            flights.Add(new Flight { Rt = rt, From = from, To = to, Delay = delay, Arrive = arrive });
        }

        /// <summary>祭り演出の紙吹雪（002 U7）。</summary>
        public void Confetti(float seconds) => confettiLeft = seconds;

        public void Dim(bool on) => dimTarget = on ? 0.45f : 0f;

        public void Clear()
        {
            foreach (var p in particles) Release(p.Img);
            particles.Clear();
            foreach (var p in pops) UnityEngine.Object.Destroy(p.Text.gameObject);
            pops.Clear();
            foreach (var f in flights) UnityEngine.Object.Destroy(f.Rt.gameObject);
            flights.Clear();
            flashT = shakeT = bandT = bigT = -1f;
            confettiLeft = 0f;
            dimTarget = dimNow = 0f;
            dim.color = new Color(0, 0, 0, 0);
            flash.color = new Color(1, 1, 0.9f, 0);
            band.gameObject.SetActive(false);
            bigText.gameObject.SetActive(false);
            if (shakeTarget != null) shakeTarget.anchoredPosition = Vector2.zero;
        }

        public void Tick(float dt)
        {
            if (confettiLeft > 0)
            {
                confettiLeft -= dt;
                int n = Mathf.Max(1, Mathf.RoundToInt(dt * 140));
                for (int i = 0; i < n; i++)
                {
                    var c = Color.HSVToRGB((float)rnd.NextDouble(), 0.7f, 1f);
                    var pos = new Vector2((float)(rnd.NextDouble() - 0.5) * 1900f, 580f);
                    Spawn(pos, new Vector2((float)(rnd.NextDouble() - 0.5) * 120f, -180f - 140f * (float)rnd.NextDouble()), 4.5f, 14f, c, 40f, true);
                }
            }

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    Release(p.Img);
                    particles.RemoveAt(i);
                    continue;
                }
                p.Vel += new Vector2(p.Sway ? Mathf.Sin(p.Age * 5f + p.Spin) * 60f * dt : 0f, -p.Gravity * dt);
                p.Pos += p.Vel * dt;
                p.Img.rectTransform.anchoredPosition = p.Pos;
                p.Img.rectTransform.localRotation = Quaternion.Euler(0, 0, p.Age * p.Spin * 90f);
                p.Img.color = p.Color.WithAlpha(1f - Mathf.Pow(p.Age / p.Life, 2));
            }

            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.Age += dt;
                float k = p.Age / p.Life;
                if (k >= 1)
                {
                    UnityEngine.Object.Destroy(p.Text.gameObject);
                    pops.RemoveAt(i);
                    continue;
                }
                float grow = k < 0.15f ? Mathf.Lerp(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
                p.Text.rectTransform.localScale = Vector3.one * grow;
                p.Text.rectTransform.anchoredPosition = p.From + new Vector2(0, 60f * k);
                p.Text.color = p.Text.color.WithAlpha(k > 0.7f ? (1 - k) / 0.3f : 1f);
            }

            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                f.Age += dt;
                float k = (f.Age - f.Delay) / 0.45f;
                if (k < 0) continue;
                f.Rt.gameObject.SetActive(true);
                k = Mathf.Clamp01(k);
                float e = k * k * (3 - 2 * k);
                f.Rt.anchoredPosition = Vector2.Lerp(f.From, f.To, e) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 80f);
                f.Rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, e);
                if (k >= 1)
                {
                    UnityEngine.Object.Destroy(f.Rt.gameObject);
                    flights.RemoveAt(i);
                    f.Arrive?.Invoke();
                }
            }

            if (flashT >= 0)
            {
                flashT += dt;
                float k = Mathf.Clamp01(flashT / 0.3f);
                flash.color = new Color(1, 1, 0.9f, flashPeak * (1 - k));
                if (k >= 1) flashT = -1f;
            }

            if (shakeT >= 0 && shakeTarget != null)
            {
                shakeT += dt;
                float k = Mathf.Clamp01(shakeT / 0.35f);
                float a = shakeAmp * (1 - k);
                shakeTarget.anchoredPosition = new Vector2(Mathf.Sin(shakeT * 70f) * a, Mathf.Cos(shakeT * 53f) * a * 0.6f);
                if (k >= 1)
                {
                    shakeT = -1f;
                    shakeTarget.anchoredPosition = Vector2.zero;
                }
            }

            if (bandT >= 0)
            {
                bandT += dt;
                float k = Mathf.Clamp01(bandT / bandDur);
                float x = k < 0.25f ? Mathf.Lerp(-1920f, 0f, Ease(k / 0.25f)) : k > 0.75f ? Mathf.Lerp(0f, 1920f, Ease((k - 0.75f) / 0.25f)) : 0f;
                band.anchoredPosition = new Vector2(x, 0);
                if (k >= 1)
                {
                    bandT = -1f;
                    band.gameObject.SetActive(false);
                }
            }

            if (bigT >= 0)
            {
                bigT += dt;
                float k = Mathf.Clamp01(bigT / bigDur);
                float s = k < 0.2f ? Mathf.Lerp(0.3f, 1.1f, k / 0.2f) : Mathf.Lerp(1.1f, 1f, Mathf.Clamp01((k - 0.2f) / 0.2f));
                bigText.rectTransform.localScale = Vector3.one * s;
                bigText.color = bigText.color.WithAlpha(k > 0.8f ? (1 - k) / 0.2f : 1f);
                if (k >= 1) HideBig();
            }

            dimNow = Mathf.MoveTowards(dimNow, dimTarget, dt * 1.5f);
            dim.color = new Color(0, 0, 0, dimNow);
        }

        public void EndBand()
        {
            bandT = -1f;
            band.gameObject.SetActive(false);
        }

        static float Ease(float k) => k * k * (3 - 2 * k);

        void Spawn(Vector2 pos, Vector2 vel, float life, float size, Color color, float gravity, bool sway)
        {
            var img = pool.Count > 0 ? pool.Pop() : Ui.Image(root, "P", Ui.RoundSmall, Color.white);
            img.gameObject.SetActive(true);
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, sway ? new Vector2(size, size * 0.6f) : Vector2.one * size);
            img.transform.SetAsLastSibling();
            particles.Add(new Particle
            {
                Img = img, Pos = pos, Vel = vel, Life = life, Gravity = gravity, Color = color, Sway = sway,
                Spin = (float)(rnd.NextDouble() * 6 - 3),
            });
        }

        void Release(Image img)
        {
            img.gameObject.SetActive(false);
            pool.Push(img);
        }
    }
}
