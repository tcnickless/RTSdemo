using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Riverhold
{
    /// <summary>Live minimap rendered into a small texture, with click/drag camera control and a viewport frame.</summary>
    public class MiniMapWidget : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        const int T = 160;
        const float WorldSize = 88f;

        GameManager gm;
        RawImage raw;
        RectTransform rect;
        Texture2D tex;
        Color32[] basePixels;
        Color32[] pixels;
        Image[] viewLines;
        float timer;

        static readonly Color32 LandA = new Color32(76, 121, 82, 255);
        static readonly Color32 LandB = new Color32(66, 108, 74, 255);
        static readonly Color32 Water = new Color32(36, 102, 146, 255);
        static readonly Color32 WaterDeep = new Color32(27, 83, 122, 255);
        static readonly Color32 Bridge = new Color32(202, 156, 96, 255);
        static readonly Color32 Bank = new Color32(154, 149, 132, 255);
        static readonly Color32 Edge = new Color32(28, 48, 40, 255);
        static readonly Color32 PlayerCol = new Color32(127, 208, 255, 255);
        static readonly Color32 SelectedCol = new Color32(255, 228, 122, 255);

        public void Init(GameManager gameManager, RawImage image)
        {
            gm = gameManager;
            raw = image;
            rect = image.rectTransform;
            tex = new Texture2D(T, T, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            basePixels = new Color32[T * T];
            pixels = new Color32[T * T];

            for (int py = 0; py < T; py++)
            {
                for (int px = 0; px < T; px++)
                {
                    float wx = -WorldSize * 0.5f + (px + 0.5f) / T * WorldSize;
                    float wz = -WorldSize * 0.5f + (py + 0.5f) / T * WorldSize;
                    float ax = Mathf.Abs(wx), az = Mathf.Abs(wz);
                    Color32 c;
                    if (ax > 43.4f || az > 43.4f)
                    {
                        c = Edge;
                    }
                    else if (MapData.IsOnBridgeDeck(wx, wz) && MapData.IsWalkableTerrain(wx, wz))
                    {
                        c = Bridge;
                    }
                    else if (!MapData.IsWalkableTerrain(wx, wz))
                    {
                        bool nearBank = (ax > 4.7f && az > 4.7f);
                        c = nearBank ? Bank : ((px + py) % 3 == 0 ? WaterDeep : Water);
                        if (ax < 4.3f && az < 4.3f) c = WaterDeep;
                    }
                    else
                    {
                        float t = ((px * 13 + py * 7) % 11) / 11f;
                        c = Color32.Lerp(LandB, LandA, 0.35f + t * 0.45f);
                    }
                    basePixels[py * T + px] = c;
                }
            }
            System.Array.Copy(basePixels, pixels, basePixels.Length);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            raw.texture = tex;

            viewLines = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var line = UiKit.AddImage(rect, "ViewLine" + i, new Color(1f, 1f, 1f, 0.88f), false, false);
                var lrt = (RectTransform)line.transform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.zero;
                lrt.pivot = new Vector2(0.5f, 0.5f);
                viewLines[i] = line;
            }
            timer = 0f;
        }

        void Update()
        {
            if (gm == null || tex == null) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.1f;
            if (gm.phase != Phase.Battle)
            {
                for (int i = 0; i < viewLines.Length; i++) viewLines[i].enabled = false;
                return;
            }
            RedrawMap();
            UpdateViewFrame();
        }

        void RedrawMap()
        {
            System.Array.Copy(basePixels, pixels, basePixels.Length);

            for (int i = 0; i < gm.buildings.Count; i++)
            {
                var b = gm.buildings[i];
                if (b == null || !b.alive) continue;
                int size = b.type == BuildingType.Castle ? 4 : (b.type == BuildingType.Barracks ? 3 : 3);
                Color32 col = b.team == Cfg.PlayerTeam ? PlayerCol : (Color32)Cfg.TeamColor(b.team);
                if (b.selected) col = SelectedCol;
                Plot(b.transform.position.x, b.transform.position.z, size, col);
                if (b.type == BuildingType.Castle) Plot(b.transform.position.x, b.transform.position.z, 1, new Color32(255, 255, 255, 255));
            }
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || !u.alive) continue;
                Color32 col = u.team == Cfg.PlayerTeam ? PlayerCol : (Color32)Cfg.TeamColor(u.team);
                if (u.selected) col = SelectedCol;
                Plot(u.transform.position.x, u.transform.position.z, u.type == UnitType.Cavalry ? 2 : 2, col);
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
        }

        void Plot(float wx, float wz, int size, Color32 color)
        {
            int cx = Mathf.FloorToInt((wx + WorldSize * 0.5f) / WorldSize * T);
            int cy = Mathf.FloorToInt((wz + WorldSize * 0.5f) / WorldSize * T);
            int start = -(size / 2);
            for (int oy = 0; oy < size; oy++)
            {
                for (int ox = 0; ox < size; ox++)
                {
                    int x = cx + start + ox;
                    int y = cy + start + oy;
                    if (x < 0 || y < 0 || x >= T || y >= T) continue;
                    pixels[y * T + x] = color;
                }
            }
        }

        void UpdateViewFrame()
        {
            if (gm.worldCamera == null || gm.cam == null) return;
            float w = rect.rect.width;
            float h = rect.rect.height;
            Vector3 p0 = Vector3.zero, p1 = Vector3.zero, p2 = Vector3.zero, p3 = Vector3.zero;
            bool ok = gm.cam.TryGetGroundPoint(new Vector2(0f, 0f), out p0)
                      && gm.cam.TryGetGroundPoint(new Vector2(Screen.width, 0f), out p1)
                      && gm.cam.TryGetGroundPoint(new Vector2(Screen.width, Screen.height), out p2)
                      && gm.cam.TryGetGroundPoint(new Vector2(0f, Screen.height), out p3);
            if (!ok)
            {
                for (int i = 0; i < viewLines.Length; i++) viewLines[i].enabled = false;
                return;
            }
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            Accumulate(p0, ref xMin, ref xMax, ref yMin, ref yMax, w, h);
            Accumulate(p1, ref xMin, ref xMax, ref yMin, ref yMax, w, h);
            Accumulate(p2, ref xMin, ref xMax, ref yMin, ref yMax, w, h);
            Accumulate(p3, ref xMin, ref xMax, ref yMin, ref yMax, w, h);
            xMin = Mathf.Clamp(xMin, 0f, w); xMax = Mathf.Clamp(xMax, 0f, w);
            yMin = Mathf.Clamp(yMin, 0f, h); yMax = Mathf.Clamp(yMax, 0f, h);
            for (int i = 0; i < 4; i++) viewLines[i].enabled = true;
            SetLine(viewLines[0], xMin, yMin, xMax, yMin, 1.6f);
            SetLine(viewLines[1], xMax, yMin, xMax, yMax, 1.6f);
            SetLine(viewLines[2], xMax, yMax, xMin, yMax, 1.6f);
            SetLine(viewLines[3], xMin, yMax, xMin, yMin, 1.6f);
        }

        static void Accumulate(Vector3 p, ref float xMin, ref float xMax, ref float yMin, ref float yMax, float w, float h)
        {
            float x = (p.x + WorldSize * 0.5f) / WorldSize * w;
            float y = (p.z + WorldSize * 0.5f) / WorldSize * h;
            if (x < xMin) xMin = x;
            if (x > xMax) xMax = x;
            if (y < yMin) yMin = y;
            if (y > yMax) yMax = y;
        }

        static void SetLine(Image line, float x1, float y1, float x2, float y2, float thickness)
        {
            var rt = line.rectTransform;
            Vector2 a = new Vector2(x1, y1), b = new Vector2(x2, y2);
            Vector2 d = b - a;
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(Mathf.Max(d.magnitude, 0.01f), thickness);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            JumpTo(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            JumpTo(eventData);
        }

        void JumpTo(PointerEventData e)
        {
            if (gm == null || gm.phase != Phase.Battle || gm.paused || gm.cam == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out local)) return;
            float u = Mathf.Clamp01(local.x / rect.rect.width);
            float v = Mathf.Clamp01(local.y / rect.rect.height);
            gm.cam.FocusOn(new Vector3(-WorldSize * 0.5f + u * WorldSize, 0f, -WorldSize * 0.5f + v * WorldSize));
        }
    }
}
