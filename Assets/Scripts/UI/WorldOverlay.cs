using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Riverhold
{
    /// <summary>
    /// Draws world-space health bars and the selection marquee using pooled UGUI images on a layer beneath
    /// the HUD. (UGUI is used instead of IMGUI so the WebGL build needs no GUISkin support.)
    /// </summary>
    public class WorldOverlay : MonoBehaviour
    {
        GameManager gm;
        RectTransform layer;
        readonly List<Bar> bars = new List<Bar>();
        int activeBars;

        RectTransform marquee;
        Image[] marqueeBorders;

        class Bar
        {
            public RectTransform root;
            public Image frame;
            public Image bg;
            public Image fill;
        }

        public void Init(GameManager gameManager)
        {
            gm = gameManager;
            layer = gm.ui != null ? gm.ui.WorldOverlayLayer : null;
            if (layer == null) return;
            BuildMarquee();
        }

        void BuildMarquee()
        {
            marquee = UiKit.NewRect("Marquee", layer);
            marquee.anchorMin = Vector2.zero;
            marquee.anchorMax = Vector2.zero;
            marquee.pivot = Vector2.zero;
            marqueeBorders = new Image[4];
            var fill = UiKit.AddImage(marquee, "Fill", new Color(0.55f, 0.88f, 1f, 0.16f), false, false);
            UiKit.Stretch(fill, 0, 0, 0, 0);
            Color edge = new Color(0.62f, 0.92f, 1f, 0.95f);
            for (int i = 0; i < 4; i++)
                marqueeBorders[i] = UiKit.AddImage(marquee, "Edge" + i, edge, false, false);
            // Top.
            var top = marqueeBorders[0].rectTransform;
            top.anchorMin = new Vector2(0f, 1f); top.anchorMax = new Vector2(1f, 1f); top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -1.5f); top.offsetMax = Vector2.zero;
            // Bottom.
            var bottom = marqueeBorders[1].rectTransform;
            bottom.anchorMin = new Vector2(0f, 0f); bottom.anchorMax = new Vector2(1f, 0f); bottom.pivot = new Vector2(0.5f, 0f);
            bottom.offsetMin = Vector2.zero; bottom.offsetMax = new Vector2(0f, 1.5f);
            // Left.
            var left = marqueeBorders[2].rectTransform;
            left.anchorMin = new Vector2(0f, 0f); left.anchorMax = new Vector2(0f, 1f); left.pivot = new Vector2(0f, 0.5f);
            left.offsetMin = Vector2.zero; left.offsetMax = new Vector2(1.5f, 0f);
            // Right.
            var right = marqueeBorders[3].rectTransform;
            right.anchorMin = new Vector2(1f, 0f); right.anchorMax = new Vector2(1f, 1f); right.pivot = new Vector2(1f, 0.5f);
            right.offsetMin = new Vector2(-1.5f, 0f); right.offsetMax = Vector2.zero;
            marquee.gameObject.SetActive(false);
        }

        Bar GetBar(int index)
        {
            while (bars.Count <= index)
            {
                var b = new Bar();
                b.root = UiKit.NewRect("WorldBar" + bars.Count, layer);
                b.root.anchorMin = Vector2.zero;
                b.root.anchorMax = Vector2.zero;
                b.root.pivot = Vector2.zero;
                b.frame = UiKit.AddImage(b.root, "Frame", Color.white, false, false);
                UiKit.Stretch(b.frame, 0, 0, 0, 0);
                b.bg = UiKit.AddImage(b.root, "Bg", new Color(0.03f, 0.05f, 0.09f, 0.82f), false, false);
                var brt = b.bg.rectTransform;
                brt.anchorMin = new Vector2(0.5f, 0.5f);
                brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = Vector2.zero;
                b.fill = UiKit.AddImage(b.bg.transform, "Fill", Color.white, false, false);
                UiKit.Stretch(b.fill, 0, 0, 0, 0);
                b.fill.type = Image.Type.Filled;
                b.fill.fillMethod = Image.FillMethod.Horizontal;
                b.fill.fillOrigin = 0;
                b.root.gameObject.SetActive(false);
                bars.Add(b);
            }
            return bars[index];
        }

        void LateUpdate()
        {
            if (gm == null || layer == null) return;
            bool show = gm.phase == Phase.Battle && gm.worldCamera != null && gm.ui != null
                        && gm.ui.CurrentScreen == "Battle" && !gm.ui.EndShown;
            if (!show)
            {
                HideAll();
                return;
            }
            float sf = gm.ui.CanvasScaleFactor;
            if (sf <= 0.0001f) sf = 1f;
            Camera cam = gm.worldCamera;
            Vector3 camRight = cam.transform.right;
            int used = 0;

            // Buildings: always show a bar (construction progress while incomplete).
            for (int i = 0; i < gm.buildings.Count; i++)
            {
                var b = gm.buildings[i];
                if (b == null || !b.alive) continue;
                Vector3 wpos = b.transform.position + Vector3.up * b.BarHeight;
                Vector3 sp = cam.WorldToScreenPoint(wpos);
                if (sp.z <= 0f) continue;
                if (sp.x < -160f || sp.x > Screen.width + 160f || sp.y < -120f || sp.y > Screen.height + 160f) continue;
                Vector3 edge = cam.WorldToScreenPoint(wpos + camRight * Mathf.Max(1.7f, b.half * 1.4f));
                float w = Mathf.Clamp(Mathf.Abs(edge.x - sp.x), 36f, 96f);
                Color col = b.complete ? Cfg.Shade(Cfg.TeamColor(b.team), 1.12f) : Cfg.UiGold;
                float fill = b.complete ? Mathf.Clamp01(b.hp / b.maxHp) : Mathf.Clamp01(b.progress);
                DrawBar(used++, sp, w, 6f, fill, col, b.selected || !b.complete, !b.complete, sf);
            }

            // Units: show when damaged or selected.
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || !u.alive) continue;
                if (u.hp >= u.maxHp - 0.01f && !u.selected) continue;
                Vector3 wpos = u.transform.position + Vector3.up * u.BarHeight;
                Vector3 sp = cam.WorldToScreenPoint(wpos);
                if (sp.z <= 0f) continue;
                if (sp.x < -100f || sp.x > Screen.width + 100f || sp.y < -80f || sp.y > Screen.height + 100f) continue;
                Vector3 edge = cam.WorldToScreenPoint(wpos + camRight * 0.95f);
                float w = Mathf.Clamp(Mathf.Abs(edge.x - sp.x), 22f, 52f);
                Color col = Cfg.Shade(Cfg.TeamColor(u.team), 1.12f);
                DrawBar(used++, sp, w, 4f, Mathf.Clamp01(u.hp / u.maxHp), col, u.selected, false, sf);
            }

            for (int i = used; i < activeBars; i++)
                if (bars[i].root.gameObject.activeSelf) bars[i].root.gameObject.SetActive(false);
            activeBars = used;

            UpdateMarquee(sf);
        }

        void DrawBar(int index, Vector3 sp, float wPx, float hPx, float fill, Color fillColor, bool selected, bool goldFrame, float sf)
        {
            var b = GetBar(index);
            if (!b.root.gameObject.activeSelf) b.root.gameObject.SetActive(true);
            float totalW = wPx + 4f;
            float totalH = hPx + 4f;
            b.root.anchoredPosition = new Vector2(sp.x / sf - totalW * 0.5f, sp.y / sf - totalH * 0.5f);
            b.root.sizeDelta = new Vector2(totalW, totalH);
            bool showFrame = selected || goldFrame;
            b.frame.enabled = showFrame;
            if (showFrame) b.frame.color = goldFrame ? new Color(0.96f, 0.79f, 0.4f, 0.95f) : new Color(1f, 1f, 1f, 0.92f);
            b.bg.rectTransform.sizeDelta = new Vector2(wPx, hPx);
            b.fill.fillAmount = Mathf.Clamp01(fill);
            b.fill.color = fillColor;
        }

        void UpdateMarquee(float sf)
        {
            if (marquee == null) return;
            bool show = gm.input != null && gm.input.IsBoxSelecting;
            if (marquee.gameObject.activeSelf != show) marquee.gameObject.SetActive(show);
            if (!show) return;
            Vector2 a = gm.input.BoxStart;
            Vector2 b = gm.input.BoxEnd;
            float xMin = Mathf.Min(a.x, b.x), xMax = Mathf.Max(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y), yMax = Mathf.Max(a.y, b.y);
            marquee.anchoredPosition = new Vector2(xMin / sf, yMin / sf);
            marquee.sizeDelta = new Vector2(Mathf.Max(1f, (xMax - xMin) / sf), Mathf.Max(1f, (yMax - yMin) / sf));
        }

        void HideAll()
        {
            if (activeBars > 0)
            {
                for (int i = 0; i < activeBars && i < bars.Count; i++)
                    if (bars[i].root.gameObject.activeSelf) bars[i].root.gameObject.SetActive(false);
                activeBars = 0;
            }
            if (marquee != null && marquee.gameObject.activeSelf) marquee.gameObject.SetActive(false);
        }
    }
}
