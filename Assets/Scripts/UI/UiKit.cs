using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Riverhold
{
    /// <summary>Small helper layer for building the entire runtime UGUI interface without prefabs.</summary>
    public static class UiKit
    {
        public static Font Font;
        public static Sprite RoundedSprite;
        public static Sprite CircleSprite;
        public static Sprite GradientHSprite;
        public static Sprite WhiteSprite;
        static bool ready;

        public static void Init()
        {
            if (ready) return;
            ready = true;
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Font == null) Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            RoundedSprite = BuildRoundedSprite(32, 10f);
            CircleSprite = BuildCircleSprite(64);
            GradientHSprite = BuildGradientSprite(128, 8);
            WhiteSprite = BuildWhiteSprite(8);
        }

        static Sprite BuildWhiteSprite(int size)
        {
            // Image.Type.Filled only honours fillAmount when the Image has a sprite; plain untextured
            // images fall back to a full quad. Every non-rounded image uses this tiny white sprite.
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply(false, false);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "White";
            return sp;
        }

        static Sprite BuildRoundedSprite(int size, float radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float cx = Mathf.Max(dx, 0f), cy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(cx * cx + cy * cy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            var border = new Vector4(10f, 10f, 10f, 10f);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.name = "RoundedRect";
            return sp;
        }

        static Sprite BuildCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            float r = size * 0.5f - 1f;
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "Circle";
            return sp;
        }

        static Sprite BuildGradientSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float t = x / (float)(w - 1);
                    float a = Mathf.Pow(1f - t, 1.55f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "GradientH";
            return sp;
        }

        // ------------------------------------------------------------------ Creation helpers

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image AddImage(Transform parent, string name, Color color, bool rounded = false, bool raycast = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            if (rounded)
            {
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
            }
            else
            {
                img.sprite = WhiteSprite;
                img.type = Image.Type.Simple;
            }
            return img;
        }

        public static Image AddCircle(Transform parent, string name, Color color, bool raycast = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = CircleSprite;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image AddGradient(Transform parent, string name, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GradientHSprite;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text AddText(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Shadow AddShadow(Text t, float x = 2f, float y = -3f, float alpha = 0.45f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            s.effectDistance = new Vector2(x, y);
            return s;
        }

        public static Outline AddOutline(Text t, Color color, float distance = 1.5f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
            return o;
        }

        public static Button AddButtonBase(Transform parent, string name, Color bg, bool raycast = true)
        {
            var img = AddImage(parent, name, bg, true, raycast);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.58f, 0.64f, 0.55f);
            cb.fadeDuration = 0.07f;
            cb.colorMultiplier = 1f;
            b.colors = cb;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            return b;
        }

        public static void Wire(Button b, UnityAction onClick)
        {
            b.onClick.AddListener(() =>
            {
                Sfx.Play(Sfx.Click, 0.7f);
                if (onClick != null) onClick();
            });
        }

        public static Button AddButton(Transform parent, string name, string text, int fontSize, Color bg, Color fg, UnityAction onClick)
        {
            var b = AddButtonBase(parent, name, bg);
            var label = AddText(b.transform, "Label", text, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(label.gameObject, 4, 2, 4, 2);
            Wire(b, onClick);
            return b;
        }

        public static void SetButtonColors(Button b, Color bg, Color fg)
        {
            if (b == null) return;
            var img = b.targetGraphic as Image;
            if (img != null) img.color = bg;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = fg;
        }

        // ------------------------------------------------------------------ Layout helpers

        public static RectTransform Place(Component c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = c.transform as RectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.transform as RectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Component c, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            var rt = c.transform as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Stretch(GameObject go, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            return Stretch(go.transform, left, bottom, right, top);
        }

        public static RectTransform TopLeft(Component c, float x, float y, float w, float h)
        {
            return Place(c, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
        }

        public static RectTransform TopRight(Component c, float x, float y, float w, float h)
        {
            return Place(c, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-x, -y), new Vector2(w, h));
        }

        public static RectTransform BottomLeft(Component c, float x, float y, float w, float h)
        {
            return Place(c, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(x, y), new Vector2(w, h));
        }

        public static RectTransform BottomRight(Component c, float x, float y, float w, float h)
        {
            return Place(c, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-x, y), new Vector2(w, h));
        }

        public static RectTransform Centre(Component c, Vector2 pos, float w, float h)
        {
            return Place(c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
        }

        public static Image MakeBar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Color fill, out Image fillImage)
        {
            var back = AddImage(parent, name, bg, false, false);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = anchor;
            brt.anchorMax = anchor;
            brt.pivot = pivot;
            brt.anchoredPosition = pos;
            brt.sizeDelta = size;
            fillImage = AddImage(back.transform, "Fill", fill, false, false);
            var frt = (RectTransform)fillImage.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(0, 0);
            frt.offsetMax = new Vector2(0, 0);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            fillImage.fillAmount = 1f;
            return back;
        }
    }
}
