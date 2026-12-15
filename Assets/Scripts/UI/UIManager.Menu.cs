using UnityEngine;
using UnityEngine.UI;

namespace Riverhold
{
    public partial class UIManager
    {
        class LobbyCard
        {
            public CanvasGroup group;
            public Image bg;
            public Image accent;
            public Text label;
            public Image badgeBg;
            public Text badgeLabel;
            public Image swatch;
            public Text name;
            public Text role;
            public Text body;
            public Text corner;
            public Image statusDot;
            public Text status;
        }

        class MenuSegButton
        {
            public Button button;
            public Text label;
        }

        Text[] endStatValues;

        // ------------------------------------------------------------------ Main menu

        void BuildMainMenu()
        {
            mainRoot = CreateRoot("MainMenu");
            Transform root = mainRoot.transform;

            var dim = UiKit.AddImage(root, "Dim", new Color(0.02f, 0.035f, 0.065f, 0.34f), false, true);
            UiKit.Stretch(dim, 0, 0, 0, 0);

            var fade = UiKit.AddGradient(root, "LeftFade", new Color(0.022f, 0.04f, 0.075f, 0.97f));
            UiKit.Stretch(fade, 0, 0, 0, 0);

            var brandBar = UiKit.AddImage(root, "BrandBar", Cfg.UiGold, true);
            UiKit.TopLeft(brandBar, 94, 76, 58, 6);
            var eyebrow = UiKit.AddText(root, "Eyebrow", "REAL-TIME STRATEGY SKIRMISH", 17, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(eyebrow, 94, 96, 620, 28);

            var title = UiKit.AddText(root, "Title", "RIVERHOLD", 112, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(title, 86, 128, 1000, 132);
            UiKit.AddShadow(title, 4f, -5f, 0.4f);

            var tagline = UiKit.AddText(root, "Tagline", "Crossed rivers. Four realms. One survivor.", 28, Cfg.Hex("#D6E2F4"), TextAnchor.MiddleLeft);
            UiKit.TopLeft(tagline, 94, 262, 760, 42);

            var blurb = UiKit.AddText(root, "Blurb",
                "Command your realm, grow your economy, raise an army and tear down every rival castle before they destroy yours.",
                19, Cfg.UiMuted, TextAnchor.UpperLeft, FontStyle.Normal, true);
            blurb.lineSpacing = 1.15f;
            UiKit.TopLeft(blurb, 94, 318, 590, 90);

            var start = UiKit.AddButton(root, "StartSkirmish", "START SKIRMISH", 27, Cfg.UiGold, Cfg.Hex("#142033"), () => gm.OpenLobby());
            UiKit.TopLeft(start, 94, 442, 370, 70);
            UiKit.AddShadow(start.GetComponentInChildren<Text>(), 0f, -2f, 0.18f);

            var how = UiKit.AddButton(root, "HowToPlay", "HOW TO PLAY", 19, Cfg.UiPanelLight, Cfg.UiText, () => ShowHelp(true));
            UiKit.TopLeft(how, 94, 528, 370, 54);

            var hint = UiKit.AddText(root, "Hint", "Skirmish   |   1-3 independent AI opponents   |   Free-for-all", 16, Cfg.UiMuted);
            UiKit.TopLeft(hint, 94, 606, 640, 28);

            // Battlefield briefing card.
            var card = UiKit.AddImage(root, "FieldCard", new Color(0.043f, 0.078f, 0.137f, 0.92f), true, true);
            UiKit.Place(card, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, -12f), new Vector2(440f, 448f));
            Transform c = card.transform;
            var accent = UiKit.AddImage(c, "Accent", Cfg.UiGold, true);
            UiKit.TopLeft(accent, 28, 26, 44, 5);
            var header = UiKit.AddText(c, "Header", "THE BATTLEFIELD", 18, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(header, 28, 42, 380, 26);

            AddFeatureRow(c, 94, "FOUR REALMS", Cfg.TeamColor(0),
                "Command the Azure Vanguard against up to three rival commanders. Every AI runs its own base, economy and attacks.");
            AddFeatureRow(c, 192, "CROSSED RIVERS", Cfg.TeamColor(2),
                "Twin rivers split the land into four balanced quadrants. Four bridges are the only way across.");
            AddFeatureRow(c, 290, "CASTLE OR NOTHING", Cfg.TeamColor(1),
                "Farms fund your army, Barracks train it. Lose your Castle and your realm is wiped from the map.");

            var rule = UiKit.AddImage(c, "Rule", Cfg.UiLine);
            UiKit.TopLeft(rule, 28, 392, 384, 1);
            var footer = UiKit.AddText(c, "Footer", "Last realm standing wins.", 15, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(footer, 28, 404, 384, 24);

            var footL = UiKit.AddText(root, "FootL", "RIVERHOLD  v1.0   |   Built with Unity", 14, Cfg.WithA(Cfg.UiMuted, 0.7f));
            UiKit.BottomLeft(footL, 94, 28, 600, 24);
            var footR = UiKit.AddText(root, "FootR", "WASD pan   |   Wheel zoom   |   Right-click orders", 14, Cfg.WithA(Cfg.UiMuted, 0.7f), TextAnchor.MiddleRight);
            UiKit.Place(footR, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-70f, 28f), new Vector2(600f, 24f));
        }

        void AddFeatureRow(Transform parent, float y, string heading, Color accent, string bodyText)
        {
            var bar = UiKit.AddImage(parent, "RowBar", accent, true);
            UiKit.TopLeft(bar, 28, y + 4, 4, 22);
            var h = UiKit.AddText(parent, "RowTitle", heading, 20, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(h, 42, y, 360, 30);
            var b = UiKit.AddText(parent, "RowBody", bodyText, 16, Cfg.UiMuted, TextAnchor.UpperLeft, FontStyle.Normal, true);
            b.lineSpacing = 1.05f;
            UiKit.TopLeft(b, 28, y + 36, 384, 58);
        }

        // ------------------------------------------------------------------ Lobby

        void BuildLobby()
        {
            lobbyRoot = CreateRoot("Lobby");
            Transform root = lobbyRoot.transform;

            var dim = UiKit.AddImage(root, "Dim", new Color(0.018f, 0.032f, 0.06f, 0.66f), false, true);
            UiKit.Stretch(dim, 0, 0, 0, 0);

            var bar = UiKit.AddImage(root, "BrandBar", Cfg.UiGold, true);
            UiKit.TopLeft(bar, 86, 40, 46, 5);
            var eyebrow = UiKit.AddText(root, "Eyebrow", "PRE-MATCH SETUP", 15, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(eyebrow, 86, 54, 400, 22);
            var title = UiKit.AddText(root, "Title", "SKIRMISH LOBBY", 50, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(title, 82, 72, 800, 62);
            UiKit.AddShadow(title, 2f, -3f, 0.35f);
            var sub = UiKit.AddText(root, "Sub", "Choose your opposition, then deploy to the battlefield.", 19, Cfg.UiMuted);
            UiKit.TopLeft(sub, 86, 134, 900, 28);

            var panel = UiKit.AddImage(root, "LobbyPanel", new Color(0.055f, 0.094f, 0.165f, 0.96f), true, true);
            UiKit.Centre(panel, new Vector2(0f, -36f), 1320f, 640f);
            Transform p = panel.transform;

            // Opponent selector.
            var selLabel = UiKit.AddText(p, "SelLabel", "AI OPPONENTS", 16, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(selLabel, 38, 24, 170, 40);
            for (int i = 0; i < 3; i++)
            {
                int count = i + 1;
                var btn = UiKit.AddButtonBase(p, "OpponentCount" + count, Cfg.UiPanelLight);
                UiKit.TopLeft(btn, 194 + i * 92, 20, 82, 44);
                var lbl = UiKit.AddText(btn.transform, "Label", count + " AI", 17, Cfg.UiText, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Stretch(lbl, 2, 2, 2, 2);
                UiKit.Wire(btn, () => SetLobbyOpponents(count));
                lobbyOppButtons[i] = new MenuSegButton { button = btn, label = lbl };
            }
            lobbySummary = UiKit.AddText(p, "Summary", "", 16, Cfg.UiMuted, TextAnchor.MiddleRight);
            UiKit.TopLeft(lobbySummary, 478, 22, 804, 40);

            // Team cards.
            const float cardW = 298f, cardH = 386f, gap = 18f, startX = 37f;
            for (int i = 0; i < 4; i++)
            {
                lobbyCards[i] = BuildLobbyCard(p, i, startX + i * (cardW + gap), 82f, cardW, cardH);
            }

            // Footer actions.
            var note = UiKit.AddText(p, "Note",
                "Free-for-all: every realm is hostile to every other realm. The last castle standing wins the match.",
                16, Cfg.UiMuted, TextAnchor.MiddleLeft, FontStyle.Normal, true);
            UiKit.TopLeft(note, 38, 520, 720, 64);

            var back = UiKit.AddButton(p, "Back", "BACK", 18, Cfg.UiPanelLight, Cfg.UiText, () => gm.EnterMainMenu());
            UiKit.TopLeft(back, 806, 546, 150, 56);

            var deploy = UiKit.AddButton(p, "Deploy", "DEPLOY TO BATTLE", 23, Cfg.UiGold, Cfg.Hex("#142033"), () => gm.StartBattle(lobbyOpponents));
            UiKit.TopLeft(deploy, 972, 546, 310, 58);
        }

        LobbyCard BuildLobbyCard(Transform parent, int index, float x, float y, float w, float h)
        {
            var card = new LobbyCard();
            card.bg = UiKit.AddImage(parent, "TeamCard" + (index + 1), Cfg.Hex("#142239"), true, false);
            UiKit.TopLeft(card.bg, x, y, w, h);
            card.group = card.bg.gameObject.AddComponent<CanvasGroup>();
            Transform c = card.bg.transform;

            card.accent = UiKit.AddImage(c, "Accent", Cfg.TeamColor(index), true);
            UiKit.TopLeft(card.accent, 14, 12, w - 28, 6);

            card.label = UiKit.AddText(c, "TeamLabel", "TEAM " + (index + 1), 14, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.label, 22, 28, 160, 22);

            card.badgeBg = UiKit.AddImage(c, "BadgeBg", Cfg.WithA(Cfg.TeamColor(index), 0.22f), true);
            UiKit.TopRight(card.badgeBg, 20, 26, 70, 24);
            card.badgeLabel = UiKit.AddText(card.badgeBg.transform, "BadgeText", "YOU", 12, Cfg.TeamColor(index), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(card.badgeLabel, 2, 1, 2, 1);

            card.swatch = UiKit.AddCircle(c, "Swatch", Cfg.TeamColor(index));
            UiKit.TopLeft(card.swatch, 22, 62, 44, 44);
            var swatchInner = UiKit.AddCircle(card.swatch.transform, "SwatchInner", Cfg.WithA(Cfg.Shade(Cfg.TeamColor(index), 1.35f), 0.85f));
            UiKit.Centre(swatchInner, Vector2.zero, 18, 18);

            card.name = UiKit.AddText(c, "Name", Cfg.TeamName(index), 23, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.name, 80, 58, 204, 36);

            card.role = UiKit.AddText(c, "Role", "HUMAN COMMANDER", 14, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.role, 22, 116, 256, 22);

            card.body = UiKit.AddText(c, "Body", "", 15, Cfg.UiMuted, TextAnchor.UpperLeft, FontStyle.Normal, true);
            card.body.lineSpacing = 1.08f;
            UiKit.TopLeft(card.body, 22, 148, 254, 90);

            var line = UiKit.AddImage(c, "Line", Cfg.UiLine);
            UiKit.TopLeft(line, 22, 248, 254, 1);

            var startLabel = UiKit.AddText(c, "StartLabel", "START", 12, Cfg.UiMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(startLabel, 22, 262, 120, 18);
            card.corner = UiKit.AddText(c, "Corner", Cfg.TeamCorner(index) + " Corner", 18, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.corner, 22, 280, 256, 28);

            var statusLabel = UiKit.AddText(c, "StatusLabel", "STATUS", 12, Cfg.UiMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(statusLabel, 22, 326, 120, 18);
            card.statusDot = UiKit.AddCircle(c, "StatusDot", Cfg.UiGreen);
            UiKit.TopLeft(card.statusDot, 24, 356, 11, 11);
            card.status = UiKit.AddText(c, "Status", "READY", 17, Cfg.UiGreen, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(card.status, 43, 345, 230, 30);

            return card;
        }

        void SetLobbyOpponents(int count)
        {
            lobbyOpponents = Mathf.Clamp(count, 1, 3);
            RefreshLobby();
        }

        void RefreshLobby()
        {
            for (int i = 0; i < 3; i++)
            {
                var seg = lobbyOppButtons[i];
                if (seg == null) continue;
                bool selected = (i + 1) == lobbyOpponents;
                UiKit.SetButtonColors(seg.button, selected ? Cfg.UiGold : Cfg.UiPanelLight, selected ? Cfg.Hex("#142033") : Cfg.UiText);
            }

            for (int i = 0; i < 4; i++)
            {
                var c = lobbyCards[i];
                if (c == null) continue;
                bool active = i == 0 || i <= lobbyOpponents;
                Color tc = Cfg.TeamColor(i);
                c.group.alpha = active ? 1f : 0.4f;
                c.bg.color = active ? Cfg.Hex("#142239") : Cfg.Hex("#0E1728");
                c.accent.color = active ? tc : Cfg.WithA(tc, 0.45f);
                c.label.text = "TEAM " + (i + 1);
                c.name.text = Cfg.TeamName(i);
                c.swatch.color = tc;
                c.corner.text = Cfg.TeamCorner(i) + " Corner";
                c.badgeBg.color = active ? Cfg.WithA(tc, 0.24f) : Cfg.WithA(Cfg.UiMuted, 0.12f);
                c.badgeLabel.color = active ? Cfg.Shade(tc, 1.25f) : Cfg.UiMuted;
                c.badgeLabel.text = i == 0 ? "YOU" : (active ? "AI" : "EMPTY");

                if (i == 0)
                {
                    c.role.text = "HUMAN COMMANDER";
                    c.body.text = "Your realm. You command the Azure Vanguard from the south-west corner.";
                    c.status.text = "READY";
                    c.status.color = Cfg.UiGreen;
                    c.statusDot.color = Cfg.UiGreen;
                }
                else if (active)
                {
                    c.role.text = "AI COMMANDER";
                    c.body.text = "An independent AI commander. Builds its own base, economy and attack waves.";
                    c.status.text = "READY";
                    c.status.color = Cfg.UiGreen;
                    c.statusDot.color = Cfg.UiGreen;
                }
                else
                {
                    c.role.text = "INACTIVE";
                    c.body.text = "Empty seat. Add more opponents to bring this realm into the match.";
                    c.status.text = "EMPTY SEAT";
                    c.status.color = Cfg.UiMuted;
                    c.statusDot.color = Cfg.WithA(Cfg.UiMuted, 0.6f);
                }
            }

            if (lobbySummary != null)
            {
                string who = lobbyOpponents == 1 ? "1 rival commander" : lobbyOpponents + " rival commanders";
                lobbySummary.text = who + " will contest the realm. Each AI builds, expands and attacks independently.";
            }
        }

        // ------------------------------------------------------------------ Pause menu

        void BuildPauseMenu()
        {
            pauseRoot = CreateRoot("PauseMenu");
            Transform root = pauseRoot.transform;
            var dim = UiKit.AddImage(root, "Dim", new Color(0.015f, 0.025f, 0.05f, 0.76f), false, true);
            UiKit.Stretch(dim, 0, 0, 0, 0);

            var panel = UiKit.AddImage(root, "Panel", new Color(0.055f, 0.094f, 0.165f, 0.98f), true, true);
            UiKit.Centre(panel, Vector2.zero, 480f, 560f);
            Transform p = panel.transform;

            var accent = UiKit.AddImage(p, "Accent", Cfg.UiGold, true);
            UiKit.Place(accent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(58f, 5f));

            var title = UiKit.AddText(p, "Title", "PAUSED", 46, Cfg.UiText, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(420f, 60f));
            var sub = UiKit.AddText(p, "Sub", "The realm holds its breath.", 17, Cfg.UiMuted, TextAnchor.MiddleCenter);
            UiKit.Place(sub, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(420f, 26f));

            float bx = 50f, bw = 380f, bh = 54f;
            var resume = UiKit.AddButton(p, "Resume", "RESUME", 21, Cfg.UiGold, Cfg.Hex("#142033"), () =>
            {
                if (gm.phase == Phase.Battle) gm.SetPaused(false);
            });
            UiKit.TopLeft(resume, bx, 146, bw, bh);

            var restart = UiKit.AddButton(p, "Restart", "RESTART SKIRMISH", 19, Cfg.UiPanelLight, Cfg.UiText, () =>
            {
                gm.StartBattle(gm.opponentCount);
            });
            UiKit.TopLeft(restart, bx, 212, bw, bh);

            var help = UiKit.AddButton(p, "Help", "HOW TO PLAY", 19, Cfg.UiPanelLight, Cfg.UiText, () => ShowHelp(true));
            UiKit.TopLeft(help, bx, 278, bw, bh);

            var menu = UiKit.AddButton(p, "MainMenu", "MAIN MENU", 19, Cfg.Hex("#442633"), Cfg.Hex("#FFD9DD"), () => gm.EnterMainMenu());
            UiKit.TopLeft(menu, bx, 344, bw, bh);

            var controls = UiKit.AddText(p, "Controls",
                "WASD / arrows: pan   |   Wheel: zoom\nMiddle-drag: pan   |   Space: jump to Castle\nEsc: resume",
                15, Cfg.UiMuted, TextAnchor.UpperCenter);
            controls.lineSpacing = 1.25f;
            UiKit.TopLeft(controls, 40, 428, 400, 96);
        }

        // ------------------------------------------------------------------ End screen

        void BuildEndScreen()
        {
            endRoot = CreateRoot("EndScreen");
            Transform root = endRoot.transform;
            var dim = UiKit.AddImage(root, "Dim", new Color(0.015f, 0.025f, 0.05f, 0.8f), false, true);
            UiKit.Stretch(dim, 0, 0, 0, 0);

            var panel = UiKit.AddImage(root, "Panel", new Color(0.055f, 0.094f, 0.165f, 0.98f), true, true);
            UiKit.Centre(panel, Vector2.zero, 660f, 612f);
            Transform p = panel.transform;

            endAccent = UiKit.AddImage(p, "Accent", Cfg.UiGold, true);
            UiKit.Place(endAccent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(300f, 5f));

            endTitle = UiKit.AddText(p, "Title", "VICTORY", 62, Cfg.UiGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(endTitle, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(600f, 76f));
            UiKit.AddShadow(endTitle, 2f, -4f, 0.35f);

            endSubtitle = UiKit.AddText(p, "Subtitle", "", 18, Cfg.UiMuted, TextAnchor.MiddleCenter);
            UiKit.Place(endSubtitle, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -114f), new Vector2(600f, 30f));

            var rule = UiKit.AddImage(p, "Rule", Cfg.UiLine);
            UiKit.TopLeft(rule, 70, 162, 520, 1);

            string[] labels = { "Battle time", "Units trained", "Units lost", "Gold earned", "Rival castles toppled" };
            endStatValues = new Text[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                float y = 188f + i * 40f;
                var l = UiKit.AddText(p, "StatLabel" + i, labels[i], 19, Cfg.UiMuted, TextAnchor.MiddleLeft);
                UiKit.TopLeft(l, 130, y, 250, 30);
                var v = UiKit.AddText(p, "StatValue" + i, "0", 20, Cfg.UiText, TextAnchor.MiddleRight, FontStyle.Bold);
                UiKit.TopLeft(v, 360, y, 170, 30);
                endStatValues[i] = v;
            }

            endAgainButton = UiKit.AddButton(p, "PlayAgain", "PLAY AGAIN", 21, Cfg.UiGold, Cfg.Hex("#142033"), () =>
            {
                gm.RestartBattle();
            });
            UiKit.TopLeft(endAgainButton, 50, 516, 270, 58);

            var menuBtn = UiKit.AddButton(p, "MainMenu", "MAIN MENU", 20, Cfg.UiPanelLight, Cfg.UiText, () => gm.EnterMainMenu());
            UiKit.TopLeft(menuBtn, 340, 516, 270, 58);
        }

        public void ShowEnd(bool victory)
        {
            EndShown = true;
            PauseShown = false;
            HelpOpen = false;
            helpResumeOnClose = false;
            helpRoot.SetActive(false);
            pauseRoot.SetActive(false);
            endRoot.SetActive(true);
            endRoot.transform.SetAsLastSibling();

            Color accent = victory ? Cfg.UiGold : Cfg.UiDanger;
            endAccent.color = accent;
            endTitle.text = victory ? "VICTORY" : "DEFEAT";
            endTitle.color = accent;
            endSubtitle.text = victory
                ? "Every rival castle has fallen. The realm is yours."
                : "Your Castle has fallen. The Azure Vanguard is no more.";

            var s = gm.stats ?? new MatchStats();
            endStatValues[0].text = FormatTime(s.time);
            endStatValues[1].text = s.unitsTrained.ToString();
            endStatValues[2].text = s.unitsLost.ToString();
            endStatValues[3].text = s.goldEarned.ToString("N0");
            endStatValues[4].text = s.enemiesEliminated + " / " + gm.opponentCount;
        }

        static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // ------------------------------------------------------------------ Help overlay

        void BuildHelpOverlay()
        {
            helpRoot = CreateRoot("Help");
            Transform root = helpRoot.transform;
            var dim = UiKit.AddImage(root, "Dim", new Color(0.012f, 0.022f, 0.045f, 0.78f), false, true);
            UiKit.Stretch(dim, 0, 0, 0, 0);

            var panel = UiKit.AddImage(root, "Panel", new Color(0.055f, 0.094f, 0.165f, 0.99f), true, true);
            UiKit.Centre(panel, Vector2.zero, 900f, 690f);
            Transform p = panel.transform;

            var accent = UiKit.AddImage(p, "Accent", Cfg.UiGold, true);
            UiKit.TopLeft(accent, 38, 24, 44, 5);
            var eyebrow = UiKit.AddText(p, "Eyebrow", "FIELD MANUAL", 14, Cfg.UiGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(eyebrow, 38, 36, 320, 22);
            var title = UiKit.AddText(p, "Title", "HOW TO PLAY", 38, Cfg.UiText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(title, 36, 56, 560, 52);

            var closeTop = UiKit.AddButton(p, "CloseTop", "CLOSE", 16, Cfg.UiPanelLight, Cfg.UiText, CloseHelp);
            UiKit.TopRight(closeTop, 36, 34, 104, 42);

            var rule = UiKit.AddImage(p, "TopRule", Cfg.UiLine);
            UiKit.TopLeft(rule, 38, 112, 824, 1);

            float colL = 38f, colR = 466f, colW = 396f;
            AddHelpSection(p, colL, 126f, colW, "OBJECTIVE", Cfg.UiGold,
                "Destroy every rival Castle. If your Castle falls, your realm is wiped out. The last realm standing wins.");
            AddHelpSection(p, colL, 228f, colW, "ECONOMY", Cfg.UiGold,
                "Each completed Farm pays +25 gold every 3 seconds. Gold buys buildings and trains units.");
            AddHelpSection(p, colL, 324f, colW, "BUILDING", Cfg.UiGold,
                "Select a Builder, press B for a Barracks (150g), F for a Farm (100g) or T for a Tower (125g), then click open ground. Builders walk over and construct. Right-click an unfinished site with Builders to help - more Builders finish faster.");

            AddHelpSection(p, colR, 126f, colW, "ARMY", Cfg.UiGold,
                "Select a Barracks and press 1, 2 or 3 to queue an Archer (85g), Soldier (95g) or Cavalry (135g). Right-click open ground with the Barracks selected to set a rally point. A Castle can train replacement Builders (60g).");
            AddHelpSection(p, colR, 250f, colW, "COUNTERS", Cfg.UiGold,
                "Soldiers beat Cavalry. Cavalry beats Archers. Archers beat Soldiers. Mix your army and scout before committing.");
            AddHelpSection(p, colR, 346f, colW, "CONTROLS", Cfg.UiGold,
                "Left-click: select   |   Drag: box-select\nRight-click: move / attack / assist build\nWASD, arrows or edge: pan   |   Wheel: zoom\nMiddle-drag: pan   |   Space: jump to Castle\nB / F / T: build   |   1-3: train\nEsc: cancel order or pause");

            var divider = UiKit.AddImage(p, "ColDivider", Cfg.UiLine);
            UiKit.TopLeft(divider, 448, 128, 1, 450);

            var note = UiKit.AddText(p, "Note", "Tip: Focus the enemy Castle with your whole army. A fallen Castle eliminates the entire team.", 15, Cfg.UiMuted, TextAnchor.MiddleLeft);
            UiKit.TopLeft(note, 38, 608, 580, 28);

            var closeBottom = UiKit.AddButton(p, "CloseBottom", "GOT IT", 19, Cfg.UiGold, Cfg.Hex("#142033"), CloseHelp);
            UiKit.TopLeft(closeBottom, 660, 608, 200, 48);
        }

        void AddHelpSection(Transform parent, float x, float y, float w, string heading, Color headingColor, string body)
        {
            var h = UiKit.AddText(parent, "Heading", heading, 17, headingColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.TopLeft(h, x, y, w, 24);
            var b = UiKit.AddText(parent, "Body", body, 15, Cfg.Hex("#CBD8EA"), TextAnchor.UpperLeft, FontStyle.Normal, true);
            b.lineSpacing = 1.12f;
            UiKit.TopLeft(b, x, y + 28, w, 140);
        }
    }
}
