using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Riverhold
{
    /// <summary>
    /// Runtime-built interface: main menu, pre-match lobby, HUD, minimap, pause, help and end screens.
    /// Split across UIManager*.cs partial files to keep menus and HUD logic readable.
    /// </summary>
    public partial class UIManager : MonoBehaviour
    {
        GameManager gm;
        Canvas canvas;
        RectTransform worldOverlayLayer;

        GameObject mainRoot, lobbyRoot, hudRoot, pauseRoot, endRoot, helpRoot;

        public RectTransform WorldOverlayLayer { get { return worldOverlayLayer; } }
        public float CanvasScaleFactor { get { return canvas != null ? canvas.scaleFactor : 1f; } }

        bool helpResumeOnClose;
        public bool HelpOpen { get; private set; }
        public bool EndShown { get; private set; }
        public bool PauseShown { get; private set; }

        public string CurrentScreen
        {
            get
            {
                if (mainRoot != null && mainRoot.activeSelf) return "MainMenu";
                if (lobbyRoot != null && lobbyRoot.activeSelf) return "Lobby";
                if (hudRoot != null && hudRoot.activeSelf) return "Battle";
                return "None";
            }
        }

        // Lobby state
        int lobbyOpponents = 1;
        LobbyCard[] lobbyCards = new LobbyCard[4];
        MenuSegButton[] lobbyOppButtons = new MenuSegButton[3];
        Text lobbySummary;

        // Feed
        class FeedItem { public string text; public Color color; }
        class FeedRow { public Image bullet; public Text text; }
        readonly List<FeedItem> feedItems = new List<FeedItem>();
        FeedRow[] feedRows = new FeedRow[3];

        // End screen
        Text endTitle, endSubtitle, endStats;
        Image endAccent;
        Button endAgainButton;

        public void Init(GameManager manager)
        {
            gm = manager;
            UiKit.Init();
            EnsureEventSystem();
            BuildCanvas();
            // Bottom-most canvas layer: world health bars and selection marquee sit beneath all HUD panels.
            worldOverlayLayer = UiKit.NewRect("WorldOverlayLayer", canvas.transform);
            UiKit.Stretch(worldOverlayLayer, 0, 0, 0, 0);
            worldOverlayLayer.SetAsFirstSibling();

            BuildMainMenu();
            BuildLobby();
            BuildHud();
            BuildPauseMenu();
            BuildEndScreen();
            BuildHelpOverlay();

            mainRoot.SetActive(false);
            lobbyRoot.SetActive(false);
            hudRoot.SetActive(false);
            pauseRoot.SetActive(false);
            endRoot.SetActive(false);
            helpRoot.SetActive(false);
        }

        void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        void BuildCanvas()
        {
            var go = new GameObject("UI_Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        GameObject CreateRoot(string name)
        {
            var rt = UiKit.NewRect(name, canvas.transform);
            UiKit.Stretch(rt, 0, 0, 0, 0);
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        // ------------------------------------------------------------------ Screen switching

        public void ShowMainMenu()
        {
            CloseOverlaysForTransition();
            mainRoot.SetActive(true);
            lobbyRoot.SetActive(false);
            hudRoot.SetActive(false);
            mainRoot.transform.SetAsLastSibling();
        }

        public void ShowLobby()
        {
            CloseOverlaysForTransition();
            mainRoot.SetActive(false);
            lobbyRoot.SetActive(true);
            hudRoot.SetActive(false);
            RefreshLobby();
            lobbyRoot.transform.SetAsLastSibling();
        }

        void CloseOverlaysForTransition()
        {
            HelpOpen = false;
            PauseShown = false;
            EndShown = false;
            helpResumeOnClose = false;
            if (helpRoot != null) helpRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (endRoot != null) endRoot.SetActive(false);
        }

        public void OnBattleStarted()
        {
            CloseOverlaysForTransition();
            mainRoot.SetActive(false);
            lobbyRoot.SetActive(false);
            hudRoot.SetActive(true);
            hudRoot.transform.SetAsLastSibling();
            if (placementBanner != null) placementBanner.SetActive(false);

            ResetHudState();
        }

        public void OnSelectionChanged()
        {
            selDirty = true;
            cmdsDirty = true;
        }

        public void OnPausedChanged(bool paused)
        {
            PauseShown = paused;
            if (pauseRoot != null)
            {
                pauseRoot.SetActive(paused);
                if (paused)
                {
                    pauseRoot.transform.SetAsLastSibling();
                    if (helpRoot != null && helpRoot.activeSelf) helpRoot.transform.SetAsLastSibling();
                }
            }
        }

        // ------------------------------------------------------------------ Help overlay

        public void ShowHelp(bool open)
        {
            if (open)
            {
                if (gm.phase == Phase.Battle && !gm.paused && !HelpOpen)
                {
                    gm.paused = true;
                    Time.timeScale = 0f;
                    helpResumeOnClose = true;
                }
                else
                {
                    helpResumeOnClose = false;
                }
                HelpOpen = true;
                helpRoot.SetActive(true);
                helpRoot.transform.SetAsLastSibling();
            }
            else
            {
                CloseHelp();
            }
        }

        public void CloseHelp()
        {
            if (!HelpOpen)
            {
                if (helpRoot != null) helpRoot.SetActive(false);
                return;
            }
            HelpOpen = false;
            helpRoot.SetActive(false);
            if (helpResumeOnClose)
            {
                helpResumeOnClose = false;
                if (gm.phase == Phase.Battle && gm.paused)
                {
                    gm.paused = false;
                    Time.timeScale = gm.simSpeed;
                }
            }
        }

        // ------------------------------------------------------------------ Feed

        public void AddFeed(string message, Color color)
        {
            if (string.IsNullOrEmpty(message) || feedRows[0] == null) return;
            feedItems.Insert(0, new FeedItem { text = message, color = color });
            while (feedItems.Count > feedRows.Length) feedItems.RemoveAt(feedItems.Count - 1);
            RefreshFeed();
        }

        public List<string> DebugFeed()
        {
            var list = new List<string>();
            for (int i = 0; i < feedItems.Count; i++) list.Add(feedItems[i].text);
            return list;
        }

        void RefreshFeed()
        {
            for (int i = 0; i < feedRows.Length; i++)
            {
                var row = feedRows[i];
                if (row == null) continue;
                bool has = i < feedItems.Count;
                row.bullet.gameObject.SetActive(has);
                row.text.gameObject.SetActive(has);
                if (!has) continue;
                row.bullet.color = feedItems[i].color;
                row.text.text = feedItems[i].text;
                row.text.color = i == 0 ? Cfg.UiText : Cfg.WithA(Cfg.UiMuted, 0.92f);
            }
        }

        // ------------------------------------------------------------------ Frame update

        void Update()
        {
            if (gm == null || canvas == null) return;

            if (Input.GetKeyDown(KeyCode.F1))
            {
                if (HelpOpen) CloseHelp();
                else ShowHelp(true);
            }

            if ((gm.phase == Phase.Battle || gm.phase == Phase.Ended) && hudRoot != null && hudRoot.activeSelf)
            {
                float udt = Time.unscaledDeltaTime;
                UpdateGoldPop(udt);
                hudTimer -= udt;
                if (hudTimer <= 0f)
                {
                    hudTimer = 0.1f;
                    UpdateHudTick();
                }
                if (selDirty || cmdsDirty)
                {
                    selDirty = false;
                    cmdsDirty = false;
                    UpdateSelectionPanel();
                }
                UpdateCommandAvailability();
            }
        }
    }
}
