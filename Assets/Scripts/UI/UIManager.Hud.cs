using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Riverhold
{
    public partial class UIManager
    {
        // Resource bar
        Text goldText, goldPopText, incomeText, incomeTimerText, armyText, castleHpText;
        Image incomeBarFill, castleBarFill;
        CanvasGroup goldPopGroup;
        float goldPopTimer;
        int lastIncomeSerial;
        const float GoldPopTime = 1.25f;

        // Team chips
        Image chipsBg;
        class TeamChip
        {
            public int teamId;
            public CanvasGroup group;
            public Image swatch;
            public Text nameText;
            public Text infoText;
        }
        readonly List<TeamChip> teamChips = new List<TeamChip>();

        // Selection panel
        Text selTitle, selSub, selDesc, selQueue;
        Image selHpBack, selHpFill, selQueueBack, selQueueFill;

        // Command area
        RectTransform cmdContainer;
        GameObject cmdInfoRoot;
        int cmdSignature = int.MinValue;
        bool selDirty = true;
        bool cmdsDirty = true;
        float hudTimer;

        class CmdCard
        {
            public Button button;
            public Image bg;
            public Image accent;
            public Text keyText;
            public Text nameText;
            public Text typeText;
            public Text costValueText;
            public Text timeText;
            public Text descText;
            public Text costCaption;
            public Text timeCaption;
            public int cost;
            public bool isBuild;
            public Color normalBg;
            public Color accentColor;
        }
        readonly List<CmdCard> cmdCards = new List<CmdCard>();

        // Placement banner
        GameObject placementBanner;
        Text placementText;

        // Minimap
        MiniMapWidget minimap;
        RawImage minimapImage;

        // ------------------------------------------------------------------ Build HUD

        void BuildHud()
        {
            hudRoot = CreateRoot("HUD");
            Transform root = hudRoot.transform;

            // --- Top-left resources ---
            var res = UiKit.AddImage(root, "Resources", Cfg.UiPanel, true, true);
            UiKit.TopLeft(res, 20, 16, 440, 92);
            Transform r = res.transform;

            var goldIcon = UiKit.AddCircle(r, "GoldIcon", Cfg.UiGold);
            UiKit.TopLeft(goldIcon, 18, 26, 38, 38);
            var g = UiKit.AddText(goldIcon.transform, "G", "G", 19, Cfg.Hex("#142033"), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(g, 0, 1, 0, 0);

            goldText = UiKit.AddText(r, "Gold", "300", 34, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(goldText, 68, 9, 120, 42);

            goldPopText = UiKit.AddText(r, "GoldPop", "", 21, Cfg.UiGreen, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(goldPopText, 150, 15, 100, 30);
            goldPopGroup = goldPopText.gameObject.AddComponent<CanvasGroup>();
            goldPopGroup.alpha = 0f;

            incomeText = UiKit.AddText(r, "Income", "+0 / 3s", 16, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(incomeText, 70, 51, 94, 23);
            incomeTimerText = UiKit.AddText(r, "IncomeTimer", "", 13, Cfg.UiMuted, TextAnchor.MiddleLeft);
            UiKit.TopLeft(incomeTimerText, 160, 52, 102, 22);

            var incomeBarBg = UiKit.AddImage(r, "IncomeBarBg", Cfg.Hex("#081120"), false, false);
            UiKit.TopLeft(incomeBarBg, 70, 78, 180, 5);
            incomeBarFill = UiKit.AddImage(incomeBarBg.transform, "Fill", Cfg.UiGold, false, false);
            UiKit.Stretch(incomeBarFill, 0, 0, 0, 0);
            incomeBarFill.type = Image.Type.Filled;
            incomeBarFill.fillMethod = Image.FillMethod.Horizontal;
            incomeBarFill.fillOrigin = 0;

            var divider = UiKit.AddImage(r, "Divider", Cfg.UiLine, false, false);
            UiKit.TopLeft(divider, 264, 14, 1, 64);

            var castleLabel = UiKit.AddText(r, "CastleLabel", "YOUR CASTLE", 12, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(castleLabel, 280, 11, 150, 18);
            castleHpText = UiKit.AddText(r, "CastleHp", "2600 / 2600", 19, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(castleHpText, 280, 27, 150, 28);

            var cb = UiKit.AddImage(r, "CastleBarBg", Cfg.Hex("#081120"), false, false);
            UiKit.TopLeft(cb, 280, 58, 142, 7);
            castleBarFill = UiKit.AddImage(cb.transform, "Fill", Cfg.TeamColor(0), false, false);
            UiKit.Stretch(castleBarFill, 0, 0, 0, 0);
            castleBarFill.type = Image.Type.Filled;
            castleBarFill.fillMethod = Image.FillMethod.Horizontal;
            castleBarFill.fillOrigin = 0;

            armyText = UiKit.AddText(r, "Army", "Army 2 / 45", 14, Cfg.UiMuted, TextAnchor.MiddleLeft);
            UiKit.TopLeft(armyText, 280, 69, 142, 20);

            // --- Top-right buttons ---
            var helpBtn = UiKit.AddButton(root, "HelpBtn", "?", 19, Cfg.UiPanelLight, Cfg.UiText, () => ShowHelp(true));
            UiKit.TopRight(helpBtn, 108, 20, 42, 38);
            var menuBtn = UiKit.AddButton(root, "MenuBtn", "MENU", 15, Cfg.UiPanelLight, Cfg.UiText, () =>
            {
                if (gm.phase == Phase.Battle && !gm.paused) gm.SetPaused(true);
            });
            UiKit.TopRight(menuBtn, 20, 20, 82, 38);

            // --- Placement banner ---
            var pb = UiKit.AddImage(root, "PlacementBanner", Cfg.UiGold, true, false);
            UiKit.Place(pb, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(610f, 42f));
            placementBanner = pb.gameObject;
            placementText = UiKit.AddText(pb.transform, "Text", "", 16, Cfg.Hex("#142033"), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(placementText, 8, 2, 8, 2);
            placementBanner.SetActive(false);

            BuildMinimap(root);
            BuildCommandPanel(root);
            BuildFeedPanel(root);
        }

        void BuildMinimap(Transform root)
        {
            var panel = UiKit.AddImage(root, "MinimapPanel", Cfg.UiPanel, true, true);
            UiKit.BottomLeft(panel, 20, 20, 236, 260);
            Transform m = panel.transform;
            var header = UiKit.AddText(m, "Header", "RIVERHOLD", 12, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(header, 15, 10, 120, 20);
            var live = UiKit.AddText(m, "Live", "LIVE", 11, Cfg.UiGreen, TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.TopRight(live, 15, 10, 60, 20);

            var rawRt = UiKit.NewRect("Minimap", m);
            rawRt.anchorMin = new Vector2(0f, 1f);
            rawRt.anchorMax = new Vector2(0f, 1f);
            rawRt.pivot = new Vector2(0f, 0f);
            rawRt.anchoredPosition = new Vector2(14f, -248f);
            rawRt.sizeDelta = new Vector2(208f, 208f);
            minimapImage = rawRt.gameObject.AddComponent<RawImage>();
            minimapImage.raycastTarget = true;
            minimapImage.color = Color.white;
            minimap = rawRt.gameObject.AddComponent<MiniMapWidget>();
            minimap.Init(gm, minimapImage);
        }

        void BuildCommandPanel(Transform root)
        {
            var panel = UiKit.AddImage(root, "CommandPanel", Cfg.UiPanel, true, true);
            UiKit.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(880f, 176f));
            Transform cp = panel.transform;

            selTitle = UiKit.AddText(cp, "SelTitle", "NO SELECTION", 24, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(selTitle, 22, 10, 258, 30);
            selSub = UiKit.AddText(cp, "SelSub", "", 14, Cfg.UiMuted, TextAnchor.MiddleLeft);
            UiKit.TopLeft(selSub, 22, 42, 262, 20);

            Vector2 tlAnchor = new Vector2(0f, 1f), tlPivot = new Vector2(0f, 1f);
            selHpBack = UiKit.MakeBar(cp, "HpBar", tlAnchor, tlPivot, new Vector2(22f, -68f), new Vector2(246f, 8f), Cfg.Hex("#081120"), Cfg.UiGold, out selHpFill);
            selDesc = UiKit.AddText(cp, "SelDesc", "", 14, Cfg.Hex("#C6D4E8"), TextAnchor.UpperLeft, FontStyle.Normal, true);
            selDesc.lineSpacing = 1.05f;
            UiKit.TopLeft(selDesc, 22, 84, 254, 50);

            selQueue = UiKit.AddText(cp, "SelQueue", "", 13, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(selQueue, 22, 138, 266, 22);
            selQueueBack = UiKit.MakeBar(cp, "QueueBar", tlAnchor, tlPivot, new Vector2(22f, -165f), new Vector2(246f, 4f), Cfg.Hex("#081120"), Cfg.UiGold, out selQueueFill);

            var vline = UiKit.AddImage(cp, "Divider", Cfg.UiLine, false, false);
            UiKit.TopLeft(vline, 294, 16, 1, 144);

            cmdContainer = UiKit.NewRect("CommandArea", cp);
            cmdContainer.anchorMin = new Vector2(0f, 1f);
            cmdContainer.anchorMax = new Vector2(0f, 1f);
            cmdContainer.pivot = new Vector2(0f, 1f);
            cmdContainer.anchoredPosition = new Vector2(310f, -14f);
            cmdContainer.sizeDelta = new Vector2(556f, 146f);
        }

        void BuildFeedPanel(Transform root)
        {
            var panel = UiKit.AddImage(root, "FeedPanel", Cfg.UiPanel, true, true);
            UiKit.BottomRight(panel, 20, 20, 324, 176);
            Transform f = panel.transform;
            var header = UiKit.AddText(f, "Header", "DISPATCHES", 12, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(header, 16, 10, 160, 20);

            for (int i = 0; i < feedRows.Length; i++)
            {
                float y = 36f + i * 36f;
                var row = new FeedRow();
                row.bullet = UiKit.AddImage(f, "Bullet" + i, Cfg.UiGold, true, false);
                UiKit.TopLeft(row.bullet, 17, y + 6, 5, 5);
                row.text = UiKit.AddText(f, "Feed" + i, "", 13, Cfg.UiText, TextAnchor.UpperLeft, FontStyle.Normal, true);
                row.text.lineSpacing = 0.95f;
                UiKit.TopLeft(row.text, 30, y, 280, 34);
                feedRows[i] = row;
            }

            var hint = UiKit.AddText(f, "Hint", "WASD pan  |  Wheel zoom  |  Space: Castle", 12, Cfg.WithA(Cfg.UiMuted, 0.85f), TextAnchor.MiddleLeft);
            UiKit.TopLeft(hint, 16, 148, 296, 18);
        }

        // ------------------------------------------------------------------ Battle start / reset

        void ResetHudState()
        {
            goldPopTimer = 0f;
            if (goldPopGroup != null) goldPopGroup.alpha = 0f;
            lastIncomeSerial = gm.incomeTickSerial;
            feedItems.Clear();
            RefreshFeed();
            BuildChips();
            ClearCommandCards();
            cmdSignature = int.MinValue;
            selDirty = true;
            cmdsDirty = true;
            hudTimer = 0f;
            UpdateHudTick();
            UpdateSelectionPanel();
            UpdateCommandAvailability();
        }

        void BuildChips()
        {
            if (chipsBg != null)
            {
                Destroy(chipsBg.gameObject);
                chipsBg = null;
            }
            teamChips.Clear();
            if (hudRoot == null) return;

            int active = 0;
            for (int i = 0; i < 4; i++) if (gm.teams[i] != null && gm.teams[i].active) active++;
            if (active == 0) return;

            float chipW = 190f, gap = 6f;
            float total = 6f + active * (chipW + gap);
            chipsBg = UiKit.AddImage(hudRoot.transform, "TeamChips", Cfg.UiPanel, true, true);
            UiKit.TopRight(chipsBg, 160f, 20f, total, 48f);

            int idx = 0;
            for (int i = 0; i < 4; i++)
            {
                var t = gm.teams[i];
                if (t == null || !t.active) continue;
                var chipBg = UiKit.AddImage(chipsBg.transform, "Chip_" + i, Cfg.Hex("#16253D"), true, false);
                UiKit.TopLeft(chipBg, 6f + idx * (chipW + gap), 5f, chipW, 38f);
                var chip = new TeamChip();
                chip.teamId = i;
                chip.group = chipBg.gameObject.AddComponent<CanvasGroup>();
                chip.swatch = UiKit.AddCircle(chipBg.transform, "Swatch", Cfg.TeamColor(i));
                UiKit.TopLeft(chip.swatch, 9f, 12f, 14f, 14f);
                chip.nameText = UiKit.AddText(chipBg.transform, "Name", Cfg.TeamName(i), 13, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.TopLeft(chip.nameText, 28f, 5f, 106f, 28f);
                chip.infoText = UiKit.AddText(chipBg.transform, "Info", "", 11, Cfg.UiMuted, TextAnchor.MiddleRight, FontStyle.Bold);
                UiKit.TopLeft(chip.infoText, 124f, 5f, 60f, 28f);
                var stripe = UiKit.AddImage(chipBg.transform, "Stripe", Cfg.WithA(Cfg.TeamColor(i), 0.8f), false, false);
                UiKit.TopLeft(stripe, 9f, 34f, chipW - 18f, 2f);
                teamChips.Add(chip);
                idx++;
            }
        }

        // ------------------------------------------------------------------ Periodic HUD refresh

        void UpdateHudTick()
        {
            var team = gm.PlayerTeam;
            if (team == null || goldText == null) return;

            goldText.text = team.gold.ToString();
            int farms = gm.CompletedFarms(Cfg.PlayerTeam);
            int perTick = farms * Cfg.IncomePerFarm;
            float remaining = Mathf.Max(0f, gm.incomeTimer);
            incomeText.text = "+" + perTick + " / 3s";
            incomeTimerText.text = "next +" + perTick + " in " + remaining.ToString("0.0") + "s";
            if (incomeBarFill != null) incomeBarFill.fillAmount = Mathf.Clamp01(1f - remaining / Cfg.IncomeInterval);

            var castle = team.castle;
            if (castle != null && castle.alive)
            {
                castleHpText.text = Mathf.CeilToInt(castle.hp) + " / " + Mathf.RoundToInt(castle.maxHp);
                castleBarFill.fillAmount = Mathf.Clamp01(castle.hp / castle.maxHp);
            }
            else
            {
                castleHpText.text = "FALLEN";
                castleBarFill.fillAmount = 0f;
            }
            armyText.text = "Army " + gm.CountUnits(Cfg.PlayerTeam) + " / " + Cfg.UnitCap;

            if (gm.incomeTickSerial != lastIncomeSerial)
            {
                lastIncomeSerial = gm.incomeTickSerial;
                if (gm.lastPlayerIncome > 0)
                {
                    goldPopText.text = "+" + gm.lastPlayerIncome;
                    goldPopTimer = GoldPopTime;
                }
            }

            for (int i = 0; i < teamChips.Count; i++)
            {
                var chip = teamChips[i];
                var t = gm.teams[chip.teamId];
                if (t == null || !t.active) continue;
                chip.group.alpha = t.alive ? 1f : 0.45f;
                chip.swatch.color = t.alive ? t.Color : Cfg.WithA(t.Color, 0.45f);
                chip.nameText.color = t.alive ? Cfg.UiText : Cfg.UiMuted;
                if (t.alive)
                {
                    int hp = t.castle != null && t.castle.alive ? Mathf.CeilToInt(t.castle.hp) : 0;
                    chip.infoText.text = (t.isAI ? "AI " : "YOU ") + hp;
                    chip.infoText.color = Cfg.UiMuted;
                }
                else
                {
                    chip.infoText.text = "FALLEN";
                    chip.infoText.color = Cfg.UiDanger;
                }
            }

            selDirty = true;
            cmdsDirty = true;
        }

        void UpdateGoldPop(float udt)
        {
            if (goldPopGroup == null) return;
            if (goldPopTimer > 0f)
            {
                goldPopTimer -= udt;
                float t = 1f - Mathf.Clamp01(goldPopTimer / GoldPopTime);
                goldPopGroup.alpha = Mathf.Clamp01(Mathf.Min(t * 8f, (1f - t) * 3.5f));
                var rt = goldPopText.rectTransform;
                rt.anchoredPosition = new Vector2(150f, -15f - t * 13f);
            }
            else
            {
                goldPopGroup.alpha = 0f;
            }
        }

        // ------------------------------------------------------------------ Selection + command cards

        int CurrentSelectionSignature()
        {
            var sel = gm.selection;
            if (sel == null) return 0;
            var b = sel.Building;
            if (b != null && b.alive)
                return 100000 + b.GetInstanceID() * 4 + (b.complete ? 1 : 0);
            if (sel.HasBuilder) return 2;
            if (sel.Units.Count > 0) return 1;
            return 0;
        }

        void UpdateSelectionPanel()
        {
            if (gm == null || gm.selection == null || selTitle == null) return;
            var sel = gm.selection;
            var units = sel.AliveUnits();
            var b = sel.Building != null && sel.Building.alive ? sel.Building : null;
            int sig = CurrentSelectionSignature();
            if (sig != cmdSignature)
            {
                cmdSignature = sig;
                RebuildCommandArea(b, units);
            }

            if (b != null)
            {
                string name = Cfg.Building(b.type).Name;
                selHpBack.gameObject.SetActive(true);
                if (!b.complete)
                {
                    selTitle.text = name + " (site)";
                    selSub.text = "Under construction   " + Mathf.RoundToInt(b.progress * 100f) + "%";
                    selHpFill.fillAmount = Mathf.Clamp01(b.progress);
                    selHpFill.color = Cfg.UiGold;
                    selDesc.text = "Right-click the site with selected Builders to help. Production unlocks when construction reaches 100%.";
                    selQueue.gameObject.SetActive(false);
                    selQueueBack.gameObject.SetActive(false);
                }
                else
                {
                    selTitle.text = name;
                    selSub.text = "Your building   |   " + Mathf.CeilToInt(b.hp) + " / " + Mathf.RoundToInt(b.maxHp) + " HP";
                    selHpFill.fillAmount = Mathf.Clamp01(b.hp / b.maxHp);
                    selHpFill.color = Cfg.TeamColor(Cfg.PlayerTeam);
                    selDesc.text = b.stats.Description;
                    if (b.type == BuildingType.Farm || b.type == BuildingType.Tower)
                    {
                        selQueue.gameObject.SetActive(false);
                        selQueueBack.gameObject.SetActive(false);
                    }
                    else if (b.queue.Count > 0)
                    {
                        selQueue.gameObject.SetActive(true);
                        selQueueBack.gameObject.SetActive(true);
                        UnitType cur = b.queue[0];
                        string q = "Training " + Cfg.Unit(cur).Name + "   " + Mathf.Max(0f, b.prodRemaining).ToString("0.0") + "s";
                        if (b.queue.Count > 1) q += "   |   Queue " + (b.queue.Count - 1);
                        selQueue.text = q;
                        selQueueFill.fillAmount = b.TrainingProgress;
                        selQueueFill.color = Cfg.UiGold;
                    }
                    else
                    {
                        selQueue.gameObject.SetActive(true);
                        selQueueBack.gameObject.SetActive(false);
                        selQueue.text = "Queue empty";
                        selQueueFill.fillAmount = 0f;
                    }
                }
            }
            else if (units.Count > 0)
            {
                selHpBack.gameObject.SetActive(true);
                selQueue.gameObject.SetActive(false);
                selQueueBack.gameObject.SetActive(false);
                selHpFill.color = Cfg.TeamColor(Cfg.PlayerTeam);
                if (units.Count == 1)
                {
                    var u = units[0];
                    selTitle.text = u.stats.Name;
                    selSub.text = "Your unit   |   " + Mathf.CeilToInt(u.hp) + " / " + Mathf.RoundToInt(u.maxHp) + " HP";
                    selHpFill.fillAmount = Mathf.Clamp01(u.hp / u.maxHp);
                    selDesc.text = u.stats.Description;
                }
                else
                {
                    float hp = 0f, max = 0f;
                    int[] counts = new int[4];
                    for (int i = 0; i < units.Count; i++)
                    {
                        hp += units[i].hp;
                        max += units[i].maxHp;
                        counts[(int)units[i].type]++;
                    }
                    selTitle.text = "Task Force  (" + units.Count + ")";
                    selSub.text = "Your units   |   " + Mathf.CeilToInt(hp) + " / " + Mathf.RoundToInt(max) + " HP";
                    selHpFill.fillAmount = max > 0f ? Mathf.Clamp01(hp / max) : 0f;
                    var parts = new List<string>();
                    string[] names = { "Builder", "Archer", "Soldier", "Cavalry" };
                    for (int i = 0; i < 4; i++)
                        if (counts[i] > 0) parts.Add(counts[i] + " " + names[i] + (counts[i] > 1 ? "s" : ""));
                    selDesc.text = string.Join(", ", parts.ToArray()) + ". Right-click to move or attack.";
                }
            }
            else
            {
                selTitle.text = "NO SELECTION";
                selSub.text = "Nothing selected";
                selHpBack.gameObject.SetActive(false);
                selQueue.gameObject.SetActive(false);
                selQueueBack.gameObject.SetActive(false);
                selDesc.text = "Left-click your units or buildings, or drag a box around units. Right-click to move, attack or assist construction.";
            }
        }

        void ClearCommandCards()
        {
            for (int i = 0; i < cmdCards.Count; i++)
                if (cmdCards[i].button != null) Destroy(cmdCards[i].button.gameObject);
            cmdCards.Clear();
            if (cmdInfoRoot != null)
            {
                Destroy(cmdInfoRoot);
                cmdInfoRoot = null;
            }
        }

        void RebuildCommandArea(Building b, List<Unit> units)
        {
            ClearCommandCards();
            if (cmdContainer == null) return;
            int cardCount = 0;

            if (b != null)
            {
                if (!b.complete)
                {
                    BuildCommandInfo(0f, 556f, "UNDER CONSTRUCTION", "Builders speed this up. Right-click the site with Builders selected, or assign them from the build menu.", false);
                    cardCount = 0;
                }
                else if (b.type == BuildingType.Barracks)
                {
                    AddUnitCard(0, UnitType.Archer, "1", 0f, Cfg.Hex("#7BD4EA"), "Ranged. Strong vs Soldiers.");
                    AddUnitCard(1, UnitType.Soldier, "2", 144f, Cfg.Hex("#C5CFDD"), "Melee. Strong vs Cavalry.");
                    AddUnitCard(2, UnitType.Cavalry, "3", 288f, Cfg.Hex("#F3A35C"), "Fast. Strong vs Archers.");
                    cardCount = 3;
                    BuildCommandInfo(3 * 144f + 4f, 556f - (3 * 144f + 4f), "COUNTERS", "Soldier > Cavalry > Archer > Soldier.", true);
                }
                else if (b.type == BuildingType.Castle)
                {
                    AddUnitCard(0, UnitType.Builder, "1", 0f, Cfg.UiGold, "Builds Barracks, Farms and Towers.");
                    cardCount = 1;
                    BuildCommandInfo(148f, 408f, "REINFORCE", "Keep two Builders working. If yours fall, your Castle can train replacements.", true);
                }
                else if (b.type == BuildingType.Tower)
                {
                    BuildCommandInfo(0f, 556f, "RANGED DEFENSE", "The Tower automatically fires 22-damage bolts at the nearest enemy within 10.5 range. Pair it with your army to hold a flank.", false);
                    cardCount = 0;
                }
                else
                {
                    BuildCommandInfo(0f, 556f, "+25 GOLD EVERY 3 SECONDS", "Each completed Farm pays passive income to your treasury. More Farms mean more gold for armies, and armies win castles.", false);
                    cardCount = 0;
                }
            }
            else if (units.Count > 0 && HasBuilderIn(units))
            {
                AddBuildCard(0, BuildingType.Barracks, "B", 0f, Cfg.UiGold, "Trains Archer, Soldier, Cavalry.");
                AddBuildCard(1, BuildingType.Farm, "F", 144f, Cfg.UiGreen, "Passive income +25 every 3s.");
                AddBuildCard(2, BuildingType.Tower, "T", 288f, Cfg.UiSelection, "Ranged defense. Shoots enemies.");
                cardCount = 3;
                BuildCommandInfo(436f, 120f, "DEFENSES", "Towers fire at enemies within 10.5 range.", true);
            }
            else if (units.Count > 0)
            {
                BuildCommandInfo(0f, 556f, "ARMY SELECTED", "Right-click the ground to move, or right-click an enemy to attack. Select a Barracks or Castle to train more units.", false);
                cardCount = 0;
            }
            else
            {
                BuildCommandInfo(0f, 556f, "COMMAND", "Select a Builder to construct buildings. Select a Barracks or Castle to train units. Drag on the ground to box-select your army.", false);
                cardCount = 0;
            }
            UpdateCommandAvailability();
        }

        static bool HasBuilderIn(List<Unit> units)
        {
            for (int i = 0; i < units.Count; i++)
                if (units[i] != null && units[i].alive && units[i].IsBuilder) return true;
            return false;
        }

        void BuildCommandInfo(float x, float width, string title, string body, bool compact)
        {
            var bg = UiKit.AddImage(cmdContainer, "CmdInfo", new Color(0.032f, 0.056f, 0.105f, 0.72f), true, false);
            UiKit.TopLeft(bg, x, 2f, Mathf.Max(80f, width), 140f);
            cmdInfoRoot = bg.gameObject;
            var t = UiKit.AddText(bg.transform, "Title", title, compact ? 12 : 16, Cfg.UiGold, TextAnchor.UpperLeft, FontStyle.Bold);
            UiKit.TopLeft(t, 14f, 12f, width - 26f, compact ? 20f : 24f);
            var b = UiKit.AddText(bg.transform, "Body", body, compact ? 13 : 15, Cfg.Hex("#B9CBE2"), TextAnchor.UpperLeft, FontStyle.Normal, true);
            b.lineSpacing = 1.08f;
            UiKit.TopLeft(b, 14f, compact ? 34f : 42f, width - 26f, 92f);
        }

        void AddBuildCard(int index, BuildingType type, string key, float x, Color accent, string desc)
        {
            var st = Cfg.Building(type);
            var card = CreateCardBase(index, key, st.Name, "BUILDING", st.Cost, st.BuildTime.ToString("0.0") + "s", desc, accent, true);
            UiKit.TopLeft(card.button, x, 2f, 132f, 140f);
            BuildingType captured = type;
            UiKit.Wire(card.button, () => gm.input.BeginPlacement(captured));
            cmdCards.Add(card);
        }

        void AddUnitCard(int index, UnitType type, string key, float x, Color accent, string desc)
        {
            var st = Cfg.Unit(type);
            var card = CreateCardBase(index, key, st.Name, "UNIT", st.Cost, st.TrainTime.ToString("0.0") + "s", desc, accent, false);
            UiKit.TopLeft(card.button, x, 2f, 132f, 140f);
            UnitType captured = type;
            UiKit.Wire(card.button, () =>
            {
                var b = gm.selection != null ? gm.selection.Building : null;
                if (b != null && b.alive && b.complete) gm.TryTrain(b, captured);
            });
            cmdCards.Add(card);
        }

        CmdCard CreateCardBase(int index, string key, string name, string typeLabel, int cost, string time, string desc, Color accent, bool isBuild)
        {
            var card = new CmdCard();
            card.isBuild = isBuild;
            card.cost = cost;
            card.normalBg = Cfg.Hex("#1A2C49");
            card.accentColor = accent;
            card.button = UiKit.AddButtonBase(cmdContainer, "Cmd_" + name, card.normalBg);
            card.bg = card.button.targetGraphic as Image;
            Transform c = card.button.transform;

            card.accent = UiKit.AddImage(c, "Accent", accent, true, false);
            UiKit.TopLeft(card.accent, 10f, 10f, 30f, 4f);

            var keyBg = UiKit.AddImage(c, "KeyBg", Cfg.Hex("#0A1322"), true, false);
            UiKit.TopRight(keyBg, 8f, 8f, 26f, 24f);
            card.keyText = UiKit.AddText(keyBg.transform, "Key", key, 13, Cfg.UiText, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(card.keyText, 1, 1, 1, 1);

            card.nameText = UiKit.AddText(c, "Name", name, 20, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.nameText, 10f, 22f, 108f, 28f);
            card.typeText = UiKit.AddText(c, "Type", typeLabel, 12, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.typeText, 10f, 50f, 100f, 18f);

            var coin = UiKit.AddCircle(c, "Coin", Cfg.UiGold);
            UiKit.TopLeft(coin, 10f, 76f, 13f, 13f);
            card.costValueText = UiKit.AddText(c, "Cost", cost.ToString(), 22, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.costValueText, 28f, 68f, 62f, 28f);
            card.timeText = UiKit.AddText(c, "Time", time, 12, Cfg.UiMuted, TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.TopRight(card.timeText, 8f, 72f, 56f, 22f);

            card.descText = UiKit.AddText(c, "Desc", desc, 13, Cfg.Hex("#BCCDE3"), TextAnchor.UpperLeft, FontStyle.Normal, true);
            card.descText.lineSpacing = 0.95f;
            UiKit.TopLeft(card.descText, 10f, 100f, 112f, 36f);

            return card;
        }

        void UpdateCommandAvailability()
        {
            if (cmdCards.Count == 0 || gm == null || gm.PlayerTeam == null) return;
            int gold = gm.PlayerTeam.gold;
            var building = gm.selection != null ? gm.selection.Building : null;
            int totalUnits = gm.CountUnits(Cfg.PlayerTeam);
            for (int i = 0; i < cmdCards.Count; i++)
            {
                var c = cmdCards[i];
                if (c == null || c.button == null) continue;
                bool ok = gold >= c.cost;
                if (!c.isBuild && building != null)
                {
                    if (building.queue.Count >= Cfg.QueueCap) ok = false;
                    if (totalUnits + building.queue.Count >= Cfg.UnitCap) ok = false;
                }
                c.button.interactable = ok;
                c.bg.color = ok ? c.normalBg : Cfg.Hex("#152033");
                c.nameText.color = ok ? Cfg.UiText : Cfg.WithA(Cfg.UiText, 0.42f);
                c.typeText.color = ok ? Cfg.UiGold : Cfg.WithA(Cfg.UiGold, 0.38f);
                c.costValueText.color = ok ? Cfg.UiGold : Cfg.Hex("#B06A6A");
                c.timeText.color = ok ? Cfg.UiMuted : Cfg.WithA(Cfg.UiMuted, 0.45f);
                c.descText.color = ok ? Cfg.Hex("#BCCDE3") : Cfg.WithA(Cfg.UiMuted, 0.48f);
                c.accent.color = ok ? c.accentColor : Cfg.WithA(c.accentColor, 0.35f);
                c.keyText.color = ok ? Cfg.UiText : Cfg.WithA(Cfg.UiMuted, 0.6f);
            }
        }

        // ------------------------------------------------------------------ Placement banner

        public void SetPlacementBanner(bool active, BuildingType type)
        {
            if (placementBanner == null) return;
            placementBanner.SetActive(active);
            if (active && placementText != null)
                placementText.text = "PLACING " + Cfg.Building(type).Name.ToUpperInvariant() + "   |   Left-click open ground   |   Right-click to cancel";
        }
    }
}
