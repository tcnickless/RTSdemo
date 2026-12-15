using UnityEngine;
using UnityEngine.EventSystems;

namespace Riverhold
{
    /// <summary>RTS camera: cinematic drift in menus, pan/zoom/edge-scroll/minimap focus in battle.</summary>
    public class CameraController : MonoBehaviour
    {
        Camera cam;
        int mode; // 0 = menu, 1 = battle
        Vector3 focus;
        Vector3 dragStartFocus;
        Vector3 dragStartMouse;
        bool dragging;
        float dist = 92f;
        float targetDist = 92f;
        float pitch = 58f;
        float fov = 40f;
        float menuTime;

        public Vector3 Focus { get { return focus; } }
        public float Distance { get { return dist; } }

        public void Init(Camera camera)
        {
            cam = camera;
            EnterMenu();
            ApplyTransform();
        }

        public void EnterMenu()
        {
            mode = 0;
            menuTime = 0f;
            dist = 92f;
            targetDist = 92f;
            pitch = 58f;
            fov = 40f;
            dragging = false;
            focus = Vector3.zero;
            ApplyTransform();
        }

        public void EnterBattle(Vector3 playerStart)
        {
            mode = 1;
            dragging = false;
            pitch = 55f;
            fov = 44f;
            dist = 35f;
            targetDist = 35f;
            Vector3 toCentre = new Vector3(-playerStart.x, 0f, -playerStart.z);
            if (toCentre.sqrMagnitude > 0.01f) toCentre.Normalize();
            Vector3 startFocus = playerStart + toCentre * 4.5f;
            focus = new Vector3(Mathf.Clamp(startFocus.x, -40f, 40f), 0f, Mathf.Clamp(startFocus.z, -40f, 40f));
            ApplyTransform();
        }

        public void FocusOn(Vector3 worldPos)
        {
            if (mode != 1) return;
            focus = new Vector3(Mathf.Clamp(worldPos.x, -40f, 40f), 0f, Mathf.Clamp(worldPos.z, -40f, 40f));
            ApplyTransform();
        }

        public void ZoomBy(float delta)
        {
            if (mode != 1) return;
            targetDist = Mathf.Clamp(targetDist - delta, 20f, 48f);
        }

        public bool TryGetGroundPoint(Vector2 screenPos, out Vector3 point, float groundY = 0.12f)
        {
            point = Vector3.zero;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            if (Mathf.Abs(ray.direction.y) < 0.0001f) return false;
            float t = (groundY - ray.origin.y) / ray.direction.y;
            if (t <= 0f) return false;
            point = ray.origin + ray.direction * t;
            point.y = 0f;
            return true;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;

            if (mode == 0)
            {
                menuTime += Time.unscaledDeltaTime;
                focus = new Vector3(Mathf.Sin(menuTime * 0.055f) * 3.2f, 0f, 0.8f + Mathf.Cos(menuTime * 0.043f) * 1.6f);
                ApplyTransform();
                return;
            }

            if (gm.phase != Phase.Battle || gm.paused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Keyboard pan (WASD + arrows).
            Vector3 pan = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) pan.z += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) pan.z -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) pan.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) pan.x -= 1f;
            if (pan.sqrMagnitude > 0.01f)
            {
                pan.Normalize();
                focus += pan * (dist * 0.62f * dt);
            }

            // Edge scrolling, suppressed while the pointer is over HUD panels.
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!overUI && Application.isFocused)
            {
                Vector3 m = Input.mousePosition;
                const float edge = 12f;
                float ex = 0f, ez = 0f;
                if (m.x >= 0f && m.x <= edge) ex = -1f;
                else if (m.x >= Screen.width - edge && m.x <= Screen.width) ex = 1f;
                if (m.y >= 0f && m.y <= edge) ez = -1f;
                else if (m.y >= Screen.height - edge && m.y <= Screen.height) ez = 1f;
                if (ex != 0f || ez != 0f)
                    focus += new Vector3(ex, 0f, ez) * (dist * 0.55f * dt);
            }

            // Middle mouse drag pan.
            if (Input.GetMouseButtonDown(2) && !overUI)
            {
                dragging = true;
                dragStartMouse = Input.mousePosition;
                dragStartFocus = focus;
            }
            if (dragging)
            {
                if (Input.GetMouseButton(2))
                {
                    Vector3 delta = Input.mousePosition - dragStartMouse;
                    float scale = dist * 0.0019f;
                    focus = dragStartFocus + new Vector3(-delta.x * scale, 0f, -delta.y * scale);
                }
                else
                {
                    dragging = false;
                }
            }

            // Wheel zoom (smooth).
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.001f) targetDist = Mathf.Clamp(targetDist - wheel * 3.2f, 20f, 48f);
            dist = Mathf.Lerp(dist, targetDist, 1f - Mathf.Exp(-10f * dt));

            focus.x = Mathf.Clamp(focus.x, -40f, 40f);
            focus.z = Mathf.Clamp(focus.z, -40f, 40f);
            ApplyTransform();
        }

        void ApplyTransform()
        {
            if (cam == null) return;
            Quaternion rot = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 look = new Vector3(focus.x, 0.45f, focus.z);
            cam.transform.rotation = rot;
            cam.transform.position = look - rot * Vector3.forward * dist;
            cam.fieldOfView = fov;
        }
    }
}
