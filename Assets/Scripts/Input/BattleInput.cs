using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Riverhold
{
    /// <summary>Mouse and keyboard control for selection, unit orders, building placement and hotkeys.</summary>
    public class BattleInput : MonoBehaviour
    {
        GameManager gm;

        // Box selection
        bool dragging;
        bool dragMoved;
        Vector2 dragStart;
        Vector2 dragCurrent;
        public bool IsBoxSelecting { get { return dragging && dragMoved; } }
        public Vector2 BoxStart { get { return dragStart; } }
        public Vector2 BoxEnd { get { return dragCurrent; } }

        // Double-click selection
        float lastUnitClickTime = -10f;
        int lastUnitClickId = -1;
        const float DoubleClickWindow = 0.32f;

        // Building placement
        bool placing;
        BuildingType placingType;
        GameObject ghost;
        Material ghostMat;
        Vector3 ghostPos;
        bool ghostValid;
        string ghostReason = "";
        readonly List<Unit> placingBuilders = new List<Unit>();
        public bool IsPlacing { get { return placing; } }
        public BuildingType PlacingType { get { return placingType; } }
        public bool GhostValid { get { return ghostValid; } }
        public Vector3 GhostPosition { get { return ghostPos; } }

        public void Init(GameManager gameManager)
        {
            gm = gameManager;
            dragging = false;
            placing = false;
            lastUnitClickId = -1;
            lastUnitClickTime = -10f;
        }

        public static bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        static bool ShiftHeld
        {
            get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
        }

        void Update()
        {
            if (gm == null) return;
            HandleEscape();

            bool live = gm.phase == Phase.Battle && !gm.paused && gm.ui != null && !gm.ui.HelpOpen;
            if (!live)
            {
                dragging = false;
                return;
            }

            UpdatePlacement();
            UpdateMouse();
            UpdateHotkeys();
        }

        void HandleEscape()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (gm.phase == Phase.Battle)
            {
                if (gm.ui != null && gm.ui.HelpOpen) { gm.ui.CloseHelp(); return; }
                if (placing) { CancelPlacement(); return; }
                if (gm.paused) { gm.SetPaused(false); return; }
                gm.SetPaused(true);
            }
            else if (gm.phase == Phase.Lobby)
            {
                if (gm.ui != null && gm.ui.HelpOpen) gm.ui.CloseHelp();
                else gm.EnterMainMenu();
            }
            else if (gm.phase == Phase.MainMenu)
            {
                if (gm.ui != null && gm.ui.HelpOpen) gm.ui.CloseHelp();
            }
        }

        void UpdateMouse()
        {
            bool overUI = PointerOverUI();

            // Left button: placement click, entity selection, or start box-select drag.
            if (Input.GetMouseButtonDown(0) && !overUI)
            {
                if (placing)
                {
                    TryPlace();
                    dragging = false;
                }
                else
                {
                    Unit hu;
                    Building hb;
                    if (RaycastEntity(out hu, out hb))
                    {
                        bool shift = ShiftHeld;
                        if (hu != null)
                        {
                            if (hu.team == Cfg.PlayerTeam)
                            {
                                bool isDoubleClick = lastUnitClickId == hu.debugId &&
                                    Time.unscaledTime - lastUnitClickTime <= DoubleClickWindow;
                                if (isDoubleClick)
                                {
                                    // Double-click a unit to select every living unit of the same type you own.
                                    var allOfType = new List<Unit>();
                                    for (int i = 0; i < gm.units.Count; i++)
                                    {
                                        var u = gm.units[i];
                                        if (u != null && u.alive && u.team == Cfg.PlayerTeam && u.type == hu.type)
                                            allOfType.Add(u);
                                    }
                                    gm.selection.SelectUnits(allOfType, shift);
                                    lastUnitClickId = -1;
                                    lastUnitClickTime = -10f;
                                }
                                else
                                {
                                    if (shift) gm.selection.ToggleUnit(hu);
                                    else gm.selection.SelectUnits(new[] { hu }, false);
                                    lastUnitClickId = hu.debugId;
                                    lastUnitClickTime = Time.unscaledTime;
                                }
                            }
                            else
                            {
                                lastUnitClickId = -1;
                                if (!shift) gm.selection.Clear();
                            }
                        }
                        else if (hb != null)
                        {
                            lastUnitClickId = -1;
                            if (hb.team == Cfg.PlayerTeam)
                            {
                                if (shift) gm.selection.ToggleBuilding(hb);
                                else gm.selection.SelectBuilding(hb);
                            }
                            else if (!shift) gm.selection.Clear();
                        }
                        dragging = false;
                        dragMoved = false;
                    }
                    else
                    {
                        lastUnitClickId = -1;
                        dragging = true;
                        dragMoved = false;
                        dragStart = Input.mousePosition;
                        dragCurrent = dragStart;
                    }
                }
            }

            if (dragging)
            {
                dragCurrent = Input.mousePosition;
                if ((dragCurrent - dragStart).sqrMagnitude > 64f) dragMoved = true;
                if (Input.GetMouseButtonUp(0))
                {
                    Vector2 a = dragStart;
                    Vector2 b = dragCurrent;
                    bool moved = dragMoved;
                    bool shift = ShiftHeld;
                    dragging = false;
                    dragMoved = false;
                    if (moved) BoxSelect(a, b, shift);
                    else if (!shift) gm.selection.Clear();
                }
            }

            // Right button: cancel placement, assist construction, attack or move.
            if (Input.GetMouseButtonDown(1) && !overUI)
            {
                if (placing)
                {
                    CancelPlacement();
                    return;
                }

                // With a Barracks selected, right-clicking the ground sets its rally point.
                var selectedBuilding = gm.selection.Building;
                if (selectedBuilding != null && selectedBuilding.alive && selectedBuilding.team == Cfg.PlayerTeam &&
                    selectedBuilding.type == BuildingType.Barracks)
                {
                    Vector3 rally;
                    if (gm.cam.TryGetGroundPoint(Input.mousePosition, out rally))
                    {
                        selectedBuilding.SetRallyPoint(rally);
                        gm.AddFeed("Rally point set.", Cfg.UiText);
                        Sfx.Play(Sfx.Place, 0.5f);
                        return;
                    }
                }

                if (gm.selection.Units.Count == 0) return;

                Unit hu;
                Building hb;
                bool hit = RaycastEntity(out hu, out hb);
                if (hit && hb != null && hb.team == Cfg.PlayerTeam && !hb.complete)
                {
                    AssignBuilders(hb);
                    return;
                }
                if (hit && hu != null && hu.team != Cfg.PlayerTeam)
                {
                    IssueAttackUnit(hu);
                    return;
                }
                if (hit && hb != null && hb.team != Cfg.PlayerTeam)
                {
                    IssueAttackBuilding(hb);
                    return;
                }

                Vector3 gp;
                if (gm.cam.TryGetGroundPoint(Input.mousePosition, out gp))
                    IssueMove(gp);
            }
        }

        void UpdateHotkeys()
        {
            if (placing) return;
            if (gm.selection.HasBuilder)
            {
                if (Input.GetKeyDown(KeyCode.B)) BeginPlacement(BuildingType.Barracks);
                else if (Input.GetKeyDown(KeyCode.F)) BeginPlacement(BuildingType.Farm);
                else if (Input.GetKeyDown(KeyCode.T)) BeginPlacement(BuildingType.Tower);
            }

            var b = gm.selection.Building;
            if (b != null && b.alive && b.complete && b.team == Cfg.PlayerTeam)
            {
                if (b.type == BuildingType.Barracks)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) gm.TryTrain(b, UnitType.Archer);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) gm.TryTrain(b, UnitType.Soldier);
                    else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) gm.TryTrain(b, UnitType.Cavalry);
                }
                else if (b.type == BuildingType.Castle)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) gm.TryTrain(b, UnitType.Builder);
                }
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                var castle = gm.PlayerTeam != null ? gm.PlayerTeam.castle : null;
                if (castle != null && castle.alive) gm.cam.FocusOn(castle.Centre);
            }
        }

        bool RaycastEntity(out Unit unit, out Building building)
        {
            unit = null;
            building = null;
            if (gm.worldCamera == null) return false;
            Ray ray = gm.worldCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 300f, ~0, QueryTriggerInteraction.Ignore)) return false;
            unit = hit.collider.GetComponentInParent<Unit>();
            if (unit != null && unit.alive) return true;
            unit = null;
            building = hit.collider.GetComponentInParent<Building>();
            if (building != null && building.alive) return true;
            building = null;
            return false;
        }

        void BoxSelect(Vector2 a, Vector2 b, bool shift)
        {
            float minX = Mathf.Min(a.x, b.x), maxX = Mathf.Max(a.x, b.x);
            float minY = Mathf.Min(a.y, b.y), maxY = Mathf.Max(a.y, b.y);
            var found = new List<Unit>();
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || !u.alive || u.team != Cfg.PlayerTeam) continue;
                Vector3 sp = gm.worldCamera.WorldToScreenPoint(u.transform.position + Vector3.up * 0.7f);
                if (sp.z <= 0f) continue;
                if (sp.x >= minX && sp.x <= maxX && sp.y >= minY && sp.y <= maxY) found.Add(u);
            }
            gm.selection.SelectUnits(found, shift);
        }

        void IssueMove(Vector3 ground)
        {
            var units = gm.selection.AliveUnits();
            if (units.Count == 0) return;
            int n = units.Count;
            Vector3 centroid = Vector3.zero;
            for (int i = 0; i < n; i++) centroid += units[i].Pos2D;
            centroid /= n;
            Vector3 dir = ground - centroid;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            int cols = Mathf.CeilToInt(Mathf.Sqrt(n));
            int rows = Mathf.CeilToInt(n / (float)cols);
            const float spacing = 1.4f;
            for (int i = 0; i < n; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float ox = (col - (cols - 1) * 0.5f) * spacing;
                float oz = (row - (rows - 1) * 0.5f) * spacing;
                Vector3 dest = ground + right * ox + dir * oz;
                units[i].OrderMove(dest);
            }
        }

        void IssueAttackUnit(Unit target)
        {
            var units = gm.selection.AliveUnits();
            for (int i = 0; i < units.Count; i++) units[i].OrderAttack(target);
        }

        void IssueAttackBuilding(Building target)
        {
            var units = gm.selection.AliveUnits();
            for (int i = 0; i < units.Count; i++) units[i].OrderAttack(target);
        }

        void AssignBuilders(Building site)
        {
            var builders = gm.selection.AliveBuilders();
            if (builders.Count == 0)
            {
                gm.AddFeed("Select a Builder to help construct.", Cfg.UiMuted);
                return;
            }
            for (int i = 0; i < builders.Count; i++) builders[i].OrderBuild(site);
            gm.AddFeed("Builder assigned to " + Cfg.Building(site.type).Name + ".", Cfg.UiText);
        }

        // ------------------------------------------------------------------ Placement

        public void BeginPlacement(BuildingType type)
        {
            if (gm == null || gm.phase != Phase.Battle || gm.paused) return;
            if (placing) CancelPlacement();
            var builders = gm.selection.AliveBuilders();
            if (builders.Count == 0)
            {
                gm.AddFeed("Select a Builder first.", Cfg.UiMuted);
                Sfx.Play(Sfx.Error, 0.6f);
                return;
            }
            int cost = Cfg.BuildingCost(type);
            if (gm.PlayerTeam.gold < cost)
            {
                gm.AddFeed("Not enough gold for a " + Cfg.Building(type).Name + ".", Cfg.UiDanger);
                Sfx.Play(Sfx.Error, 0.65f);
                return;
            }

            placing = true;
            placingType = type;
            placingBuilders.Clear();
            placingBuilders.AddRange(builders);
            ghostPos = builders[0].Pos2D + new Vector3(Cfg.Building(type).Footprint + 3f, 0f, 0f);
            ghostMat = Prims.CreateTransparentMat(new Color(0.3f, 1f, 0.55f, 0.55f));
            var refs = BuildingVisuals.Build(type, gm.fxRoot, Cfg.PlayerTeam == 0 ? Cfg.TeamColor(0) : Color.white, ghostMat, false);
            ghost = refs.model.gameObject;
            ghost.name = "PlacementGhost";
            ghost.transform.position = ghostPos;
            ghost.transform.localScale = Vector3.one;
            ghost.SetActive(false);
            ghostValid = false;
            ghostReason = "";
            if (gm.ui != null) gm.ui.SetPlacementBanner(true, type);
        }

        public void CancelPlacementSilent()
        {
            if (ghost != null) Destroy(ghost);
            if (ghostMat != null) Destroy(ghostMat);
            ghost = null;
            ghostMat = null;
            placing = false;
            placingBuilders.Clear();
            ghostValid = false;
        }

        public void CancelPlacement()
        {
            bool was = placing;
            CancelPlacementSilent();
            if (was && gm != null && gm.ui != null) gm.ui.SetPlacementBanner(false, placingType);
        }

        void UpdatePlacement()
        {
            if (!placing) return;
            if (gm.phase != Phase.Battle || ghost == null || gm.fxRoot == null)
            {
                CancelPlacement();
                return;
            }

            // Drop builders that died while placement mode was open.
            for (int i = placingBuilders.Count - 1; i >= 0; i--)
                if (placingBuilders[i] == null || !placingBuilders[i].alive) placingBuilders.RemoveAt(i);
            if (gm.selection.BuilderCount() == 0 && placingBuilders.Count == 0)
            {
                CancelPlacement();
                return;
            }

            bool overUI = PointerOverUI();
            Vector3 gp;
            if (gm.cam.TryGetGroundPoint(Input.mousePosition, out gp))
            {
                float x = Mathf.Clamp(Mathf.Round(gp.x * 2f) * 0.5f, -41f, 41f);
                float z = Mathf.Clamp(Mathf.Round(gp.z * 2f) * 0.5f, -41f, 41f);
                ghostPos = new Vector3(x, 0f, z);
                ghost.transform.position = ghostPos;
            }
            ghost.SetActive(!overUI);

            string reason;
            bool valid = gm.CanPlaceBuilding(placingType, ghostPos, out reason);
            if (gm.PlayerTeam.gold < Cfg.BuildingCost(placingType))
            {
                valid = false;
                reason = "Not enough gold.";
            }
            ghostValid = valid;
            ghostReason = reason ?? "";
            if (ghostMat != null)
                ghostMat.color = valid ? new Color(0.3f, 1f, 0.55f, 0.55f) : new Color(1f, 0.3f, 0.3f, 0.55f);
        }

        void TryPlace()
        {
            if (!placing) return;
            if (!ghostValid)
            {
                Sfx.Play(Sfx.Error, 0.6f);
                gm.AddFeed(string.IsNullOrEmpty(ghostReason) ? "Can't build there." : ghostReason, Cfg.UiDanger);
                return;
            }
            int cost = Cfg.BuildingCost(placingType);
            if (gm.PlayerTeam.gold < cost)
            {
                gm.AddFeed("Not enough gold.", Cfg.UiDanger);
                CancelPlacement();
                return;
            }

            gm.PlayerTeam.gold -= cost;
            string error;
            var site = gm.CreateBuilding(placingType, Cfg.PlayerTeam, ghostPos, true, out error);
            if (site == null)
            {
                gm.PlayerTeam.gold += cost;
                CancelPlacement();
                return;
            }

            var builders = gm.selection.AliveBuilders();
            if (builders.Count == 0)
            {
                for (int i = 0; i < placingBuilders.Count; i++)
                    if (placingBuilders[i] != null && placingBuilders[i].alive) builders.Add(placingBuilders[i]);
            }
            for (int i = 0; i < builders.Count; i++) builders[i].OrderBuild(site);

            Sfx.Play(Sfx.Place, 0.8f);
            gm.AddFeed(Cfg.Building(placingType).Name + " site placed. Builders are on their way.", Cfg.UiText);
            CancelPlacement();
        }
    }
}
