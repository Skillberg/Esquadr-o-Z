// =====================================================================
//  ESQUADRÃO Z - ferramentas para montar a interface por código
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EsquadraoZ
{
    public static class U
    {
        static Font font; static Sprite round, circle;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                return font;
            }
        }
        public static Sprite Round { get { if (round == null) round = MakeRound(64, 24); return round; } }
        public static Sprite Circle { get { if (circle == null) circle = MakeRound(128, 64); return circle; } }

        static Sprite MakeRound(int size, int r)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r, size - r), cy = Mathf.Clamp(y + .5f, r, size - r);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(r - d + .5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        public static Color C(string h) => G.Hex(h);
        public static Color A(Color c, float a) { c.a = a; return c; }
        public static readonly Color Gray = new Color(.42f, .45f, .5f);

        public static RectTransform R(string n, Transform p)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.layer = 5;
            var r = (RectTransform)go.transform; r.SetParent(p, false); return r;
        }
        // posição a partir do canto superior esquerdo do pai
        public static RectTransform TL(this RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        // posição a partir do canto inferior esquerdo do pai
        public static RectTransform BL(this RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 0); r.pivot = new Vector2(0, 0);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        // posição a partir do canto superior direito do pai
        public static RectTransform TR(this RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(1, 1);
            r.anchoredPosition = new Vector2(-x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform BR(this RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(1, 0);
            r.anchoredPosition = new Vector2(-x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Center(this RectTransform r, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Fill(this RectTransform r, float pad = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad); return r;
        }

        public static Image Img(Transform p, Color c, bool rounded = true, bool raycast = false)
        {
            var r = R("img", p); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = raycast;
            if (rounded) { i.sprite = Round; i.type = Image.Type.Sliced; }
            return i;
        }
        public static Image Dot(Transform p, Color c)
        {
            var r = R("dot", p); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = Circle; i.raycastTarget = false;
            return i;
        }
        public static Text Txt(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true)
        {
            var r = R("txt", p); var t = r.gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; return t;
        }
        public static Text Shadow(this Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .6f); o.effectDistance = new Vector2(2, -2); return t; }

        public static Button Btn(Transform p, string label, Color c, Action a, int size = 40, bool enabled = true)
        {
            var img = Img(p, enabled ? c : C("#4b5563"), true, true);
            var b = img.gameObject.AddComponent<Button>(); b.interactable = enabled;
            var cb = b.colors; cb.disabledColor = Color.white; cb.pressedColor = new Color(.8f, .8f, .8f); b.colors = cb;
            b.onClick.AddListener(() => { Sfx.Click(); a?.Invoke(); });
            var t = Txt(img.transform, label, size, enabled ? Color.white : C("#9ca3af")); t.rectTransform.Fill(6);
            return b;
        }
        // área de toque invisível
        public static Button Hit(Transform p, Action a)
        {
            var r = R("hit", p); var i = r.gameObject.AddComponent<Image>(); i.color = new Color(0, 0, 0, 0);
            var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Click(); a?.Invoke(); });
            return b;
        }
        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }

        // ícones simples desenhados com formas
        public static void ResIcon(Transform p, string res, float x, float y, float s)
        {
            if (res == "food") { var a = Dot(p, C("#ea580c")); a.rectTransform.TL(x, y, s, s); var b = Dot(p, C("#fb923c")); b.rectTransform.TL(x + s * .12f, y + s * .1f, s * .55f, s * .55f); }
            else if (res == "iron") { var a = Img(p, C("#64748b")); a.rectTransform.TL(x, y + s * .15f, s, s * .7f); var b = Img(p, C("#cbd5e1")); b.rectTransform.TL(x + s * .18f, y + s * .27f, s * .64f, s * .22f); }
            else if (res == "coins") { var a = Dot(p, C("#f59e0b")); a.rectTransform.TL(x, y, s, s); var b = Dot(p, C("#fde047")); b.rectTransform.TL(x + s * .2f, y + s * .2f, s * .6f, s * .6f); }
            else if (res == "gems") { var a = Img(p, C("#22d3ee"), false); a.rectTransform.TL(x + s * .15f, y + s * .15f, s * .7f, s * .7f); a.rectTransform.pivot = new Vector2(.5f, .5f); a.rectTransform.anchoredPosition = new Vector2(x + s * .5f, -(y + s * .5f)); a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
        }
    }

    // Empilha elementos de cima para baixo dentro de um painel
    public class Stack
    {
        public RectTransform root; public float y, w, x0;
        public Stack(RectTransform root, float x0, float y, float w) { this.root = root; this.x0 = x0; this.y = y; this.w = w; }
        public Text Label(string s, int size, Color c, bool bold = true, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var t = U.Txt(root, s, size, c, a, bold);
            var gs = t.GetGenerationSettings(new Vector2(w, 0));
            float h = t.cachedTextGeneratorForLayout.GetPreferredHeight(s, gs) / Mathf.Max(0.01f, t.pixelsPerUnit) + 10;
            t.rectTransform.TL(x0, y, w, h); y += h; return t;
        }
        public void Space(float h) { y += h; }
        public void Line() { var i = U.Img(root, U.C("#374151"), false); i.rectTransform.TL(x0, y + 8, w, 3); y += 20; }
        public Button Button(string label, Color c, Action a, float h = 120, bool en = true, int size = 42)
        {
            var b = U.Btn(root, label, c, a, size, en); ((RectTransform)b.transform).TL(x0, y, w, h); y += h + 16; return b;
        }
        public void Row(float h, params (string label, Color c, Action a, bool en)[] items)
        {
            float gap = 16, bw = (w - gap * (items.Length - 1)) / items.Length;
            for (int k = 0; k < items.Length; k++)
            {
                var it = items[k];
                var b = U.Btn(root, it.label, it.c, it.a, 34, it.en);
                ((RectTransform)b.transform).TL(x0 + k * (bw + gap), y, bw, h);
            }
            y += h + 16;
        }
        public void Bar(float prog, Color c, string label)
        {
            var bg = U.Img(root, U.C("#374151")); bg.rectTransform.TL(x0, y, w, 44);
            var f = U.Img(bg.transform, c); var fr = f.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(Mathf.Clamp(prog, .04f, 1), 1); fr.offsetMin = fr.offsetMax = Vector2.zero;
            var t = U.Txt(bg.transform, label, 28, Color.white).Shadow(); t.rectTransform.Fill();
            y += 60;
        }
        public RectTransform Box(float h, Color c)
        {
            var i = U.Img(root, c); i.rectTransform.TL(x0, y, w, h); y += h + 16; return i.rectTransform;
        }
    }

    // Sons simples gerados por código
    public static class Sfx
    {
        static AudioSource src; static readonly Dictionary<int, AudioClip> cache = new Dictionary<int, AudioClip>();
        static AudioClip Tone(float f, float d)
        {
            int key = (int)(f * 10) * 1000 + (int)(d * 1000);
            if (cache.TryGetValue(key, out var c)) return c;
            int rate = 22050, n = (int)(rate * d); var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; data[i] = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.12f * (1 - i / (float)n); }
            c = AudioClip.Create("t" + key, n, 1, rate, false); c.SetData(data, 0); cache[key] = c; return c;
        }
        public static void Play(float f, float d)
        {
            if (src == null) { var go = new GameObject("Sfx"); UnityEngine.Object.DontDestroyOnLoad(go); src = go.AddComponent<AudioSource>(); }
            src.PlayOneShot(Tone(f, d), 0.5f);
        }
        public static void Click() => Play(520, .05f);
        public static void Good() { Play(660, .1f); }
        public static void Bad() => Play(160, .12f);
    }
}
