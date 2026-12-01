using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Core;

namespace LightPlatformer.UI
{
    public sealed class GameMenuView : MonoBehaviour
    {
        static readonly Color Background = new Color32(17, 22, 29, 255);
        static readonly Color Panel = new Color32(29, 37, 47, 255);
        static readonly Color Muted = new Color32(161, 177, 193, 255);
        static readonly Color Accent = new Color32(165, 234, 203, 255);
        static readonly Color Edge = new Color32(64, 92, 103, 255);
        static readonly Color Gold = new Color32(248, 212, 145, 255);
        readonly List<Button> focusOrder = new List<Button>();
        readonly List<Button> levelButtons = new List<Button>();
        readonly List<string> levelPaths = new List<string>();
        GameObject canvasObject;
        RectTransform canvas;
        GameMenuController controller;
        TMP_Text errorText;
        TMP_Text levelTitle;
        TMP_Text levelDescription;
        TMP_Text levelCoins;
        TMP_Text playLabel;
        TMP_Text clockText;
        int lastClockSeconds = -1;
        Button playButton;
        LevelEntry selected;
        string selectedPath;
        GameObject controls;
        GameObject mainContent;
        Button focusBeforeControls;
        string typed = "";

        public void Render(GameMenuController owner, IReadOnlyList<LevelEntry> levelOverride = null)
        {
            controller = owner;
            if (canvasObject != null) { canvasObject.SetActive(false); Destroy(canvasObject); }
            focusOrder.Clear(); levelButtons.Clear(); levelPaths.Clear();
            errorText = null; controls = null; clockText = null; lastClockSeconds = -1;
            canvasObject = new GameObject("Game UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<RectTransform>();
            var uiCanvas = canvasObject.GetComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 1000;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (owner.State == MenuState.Playing) RenderHud();
            else if (owner.State == MenuState.LevelSelect && TitleScreen.Showing) RenderTitle();
            else if (owner.State == MenuState.LevelSelect) RenderLevelSelect(levelOverride ?? LevelCatalog.ReadBuildLevels());
            else if (owner.State == MenuState.Loading) RenderLoading();
            else if (owner.State == MenuState.Victory)
                RenderScoreboard(owner.VictoryScore);
            else
                RenderPauseOrResult(owner.State);
            Canvas.ForceUpdateCanvases();
            if (owner.State == MenuState.Playing) EventSystem.current?.SetSelectedGameObject(null);
            else FocusFirst();
        }

        void RenderTitle()
        {
            var card = FramedPanel(canvas, "Title artwork", 900, 188, 0, 174);
            card.GetComponent<Image>().color = new Color32(64, 92, 103, 185);
            card.Find("Panel surface").GetComponent<Image>().color = new Color32(17, 22, 29, 185);
            LightMark(card, 0, 77, 0.8f, Accent);
            var title = Text(canvas, "LIGHTFOOTED", 72, Color.white, 0, 170, 900, 96);
            title.alignment = TextAlignmentOptions.Center;
            var subtitle = Text(canvas, "Stay in the light or fall off the platform", 22, Accent, 0, 112, 900, 36);
            subtitle.alignment = TextAlignmentOptions.Center;
            Rule(canvas, 344, 2, 0, 85, Accent);
            var promptCard = FramedPanel(canvas, "Start prompt artwork", 430, 58, 0, -190);
            promptCard.GetComponent<Image>().color = new Color32(64, 92, 103, 190);
            promptCard.Find("Panel surface").GetComponent<Image>().color = new Color32(17, 22, 29, 205);
            var prompt = Text(canvas, "Click or press Enter to play", 26, Color.white, 0, -190, 900, 40);
            prompt.alignment = TextAlignmentOptions.Center;
            var hint = Text(canvas, "A / D  move      Space  jump      Shift  dash", 16, Muted, 0, -250, 900, 28);
            hint.alignment = TextAlignmentOptions.Center;
        }

        void StartFromTitle()
        {
            if (!TitleScreen.Showing) return;
            TitleScreen.Dismiss();
            EventSystem.current?.SetSelectedGameObject(null);
            Render(controller);
        }

        public void RenderLevelSelect(IReadOnlyList<LevelEntry> levels)
        {
            ArtBackdrop(canvas, "Menu background");
            var shell = Box(canvas, "Level selection", 880, 520, 0, 0);
            mainContent = shell.gameObject;
            LightMark(shell, 410, 236, 0.36f, Gold);
            Text(shell, "LIGHTFOOTED", 14, Accent, 0, 242, 864, 24);
            Text(shell, "Stay in the light or fall off the platform", 34, Color.white, 0, 204, 864, 48);
            Rule(shell, 864, 1, 0, 170, Edge);
            var listPanel = FramedPanel(shell, "Levels", 336, 326, -264, -32);
            Text(listPanel, "LEVELS", 13, Muted, 0, 139, 296, 24);
            var scrollRoot = Box(listPanel, "Level list", 304, 232, 0, 0);
            var viewport = Fill(scrollRoot, Color.clear, "Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            const float levelRowHeight = 40;
            layout.spacing = 6; layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 24;

            var detail = FramedPanel(shell, "Selected level", 512, 326, 176, -32);
            Text(detail, "YOUR NEXT CHALLENGE", 13, Accent, 0, 131, 448, 24);
            levelTitle = Text(detail, "", 32, Color.white, 0, 89, 448, 46);
            levelDescription = Text(detail, "", 18, Muted, 0, 28, 448, 68);
            levelCoins = Text(detail, "", 15, Muted, 0, -48, 448, 48);
            playButton = Button(detail, "Play", 448, 52, 0, -112, () =>
            {
                if (selected != null) controller.LoadLevel(selected.ScenePath);
            }, true);
            playLabel = playButton.GetComponentInChildren<TMP_Text>();
            // Level cards come first in keyboard navigation, followed by Play and Controls.
            focusOrder.Remove(playButton);
            selected = null;
            for (int i = 0; i < levels.Count; i++)
            {
                var entry = levels[i];
                string rowLabel = i.ToString("00") + "    " + entry.Title + (LevelUnlocks.IsUnlocked(entry.ScenePath) ? "" : "   LOCKED");
                var button = Button(content, rowLabel, 296, levelRowHeight, 0, 0, () => SelectLevel(entry));
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = levelRowHeight;
                button.gameObject.AddComponent<MenuFocusScroll>().Scroll = scroll;
                levelButtons.Add(button);
                levelPaths.Add(entry.ScenePath);
                if (selectedPath == entry.ScenePath) selected = entry;
            }
            if (selected == null && levels.Count > 0) selected = levels[0];
            focusOrder.Add(playButton);
            Text(listPanel, levels.Count == 1 ? "1 level available" : levels.Count + " levels available", 14, Muted, 0, -139, 296, 24);
            Text(shell, levels.Count == 0 ? "Your next adventure is on its way." : "More challenges are on their way.", 14, Muted, -70, -222, 720, 28);
            Button(shell, "Controls", 116, 36, 374, -222, ToggleControls);
            errorText = Text(shell, "", 15, new Color32(255, 180, 168, 255), 0, -263, 864, 28);
            if (selected != null) SelectLevel(selected);
            else
            {
                levelTitle.text = "No levels yet";
                levelDescription.text = "There are no playable levels available right now. Please check back soon.";
                playLabel.text = "No level available";
                playLabel.color = Muted;
                playButton.interactable = false;
            }
        }

        void SelectLevel(LevelEntry entry)
        {
            selected = entry; selectedPath = entry.ScenePath;
            levelTitle.text = entry.Title; levelDescription.text = entry.Description;
            if (levelCoins != null)
            {
                string summary = LevelCatalog.CoinSummary(entry.ScenePath);
                levelCoins.text = (summary.Length > 0 ? summary + "\n" : "") + "Total challenge coins: " + LevelUnlocks.TotalFound;
            }
            int missing = LevelUnlocks.Missing(entry.ScenePath);
            playLabel.text = missing > 0
                ? "Find " + missing + " more challenge coin" + (missing == 1 ? "" : "s") + " to unlock"
                : "Play " + entry.Title;
            playButton.interactable = missing == 0;
            for (int i = 0; i < levelButtons.Count; i++)
            {
                var label = levelButtons[i].GetComponentInChildren<TMP_Text>();
                bool active = levelPaths[i] == entry.ScenePath;
                label.color = active ? Accent : LevelUnlocks.IsUnlocked(levelPaths[i]) ? Color.white : Muted;
                var colors = levelButtons[i].colors;
                colors.normalColor = active ? new Color32(45, 78, 71, 255) : new Color32(43, 54, 67, 255);
                levelButtons[i].colors = colors;
            }
        }
        void RenderHud()
        {
            var bar = FramedPanel(canvas, "Gameplay menu", 920, 52, 0, 0);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1); bar.anchoredPosition = new Vector2(0, -32);
            var scene = LevelCatalog.Describe(SceneManager.GetActiveScene().path);
            Text(bar, scene.Title, 16, Color.white, -330, 0, 240, 36);
            var coins = Text(bar, "", 16, Accent, 0, 0, 200, 36);
            coins.gameObject.name = "Coin counter";
            coins.alignment = TextAlignmentOptions.Center;
            coins.gameObject.AddComponent<CoinCounter>();
            var pause = Button(bar, "Pause  [Esc]", 144, 40, 378, 0, controller.Pause);
            pause.navigation = new Navigation { mode = Navigation.Mode.None };
            var clock = FramedPanel(canvas, "Time passed", 176, 34, 0, 0);
            clock.anchorMin = clock.anchorMax = new Vector2(0.5f, 1);
            clock.anchoredPosition = new Vector2(-372, -84);
            clockText = Text(clock, "", 15, Accent, 0, 0, 160, 28);
            clockText.alignment = TextAlignmentOptions.Center;
            UpdateClock();

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            foreach (var behaviour in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(behaviour is ILanternStatus lantern)) continue;
                var meter = new GameObject("Lantern meter", typeof(RectTransform)).AddComponent<LanternMeter>();
                meter.transform.SetParent(canvas, false);
                meter.Bind(lantern);
                break;
            }
        }
        void RenderScoreboard(LevelScoreboard.Result score)
        {
            ArtBackdrop(canvas, "Modal backdrop", new Color(0.035f, 0.05f, 0.065f, 0.93f));
            var panel = FramedPanel(canvas, "Level scoreboard", 800, 500, 0, 0);
            mainContent = panel.gameObject;

            string path = SceneManager.GetActiveScene().path;
            string title = LevelCatalog.Describe(path).Title;
            Text(panel, "LIGHTFOOTED / " + title, 13, Accent, 0, 215, 728, 24);
            Text(panel, "Level complete", 34, Color.white, 0, 175, 728, 50);

            bool hasCoins = score.current.coinTotal > 0;
            int columns = 3;
            if (hasCoins) columns = 4;

            float width = 728f / columns;
            var stats = Box(panel, "This run", 728, 76, 0, 105, Background);

            ScoreStat(stats, "YOUR TIME", score.current.TimeLabel(), width, 0);
            ScoreStat(stats, "PERSONAL RANK", $"#{score.rank} of {score.totalRuns}", width, 1);
            ScoreStat(stats, "DEATHS", score.current.deaths.ToString(), width, 2);
            if (hasCoins)
                ScoreStat(stats, "COINS", score.current.CoinLabel(), width, 3);

            var table = Box(panel, "Personal best times", 456, 226, -136, -61, Background);
            Text(table, "PERSONAL BEST TIMES", 13, Accent, 0, 92, 424, 22);
            ScoreRow(table, 62, "Rank", "Time", "Deaths", "Coins", hasCoins, Muted, 13);

            for (int i = 0; i < score.bestRuns.Count; i++)
            {
                var run = score.bestRuns[i];
                int rank = i + 1;
                string label = "#" + rank;
                Color color = Color.white;

                if (rank == score.rank)
                {
                    label += "  This run";
                    color = Accent;
                }

                ScoreRow(table, 34 - i * 29, label, run.TimeLabel(),
                    run.deaths.ToString(), run.CoinLabel(), hasCoins, color, 16);
            }

            var levels = LevelCatalog.ReadBuildLevels();
            int index = levels.FindIndex(level => level.ScenePath == path);

            if (index >= 0 && index + 1 < levels.Count && LevelUnlocks.IsUnlocked(levels[index + 1].ScenePath))
            {
                Button(panel, "Next level", 240, 44, 244, 13, () => controller.NextLevel(), true);
                Button(panel, "Restart level", 240, 44, 244, -40, () => controller.Restart());
            }
            else
            {
                Button(panel, "Play again", 240, 44, 244, -40, () => controller.Restart(), true);
            }

            Button(panel, "Level select", 240, 44, 244, -93, () => controller.GoToMenu());
            Button(panel, "Controls", 240, 44, 244, -146, ToggleControls);

            Text(panel, "Personal times are stored on this device.", 14, Muted, 0, -196, 728, 24);
            errorText = Text(panel, "", 14, new Color32(255, 180, 168, 255), 0, -226, 728, 28);
            panel.gameObject.AddComponent<VictoryConfetti>();
        }

        static void ScoreStat(Transform parent, string label, string value, float width, int index)
        {
            float x = -364 + width * (index + 0.5f);
            Text(parent, label, 12, Muted, x, 17, width - 32, 20);
            Text(parent, value, 25, Color.white, x, -11, width - 32, 34);
        }

        static void ScoreRow(Transform parent, float y, string rank, string time,
            string deaths, string coins, bool hasCoins, Color color, float size)
        {
            Text(parent, rank, size, color, -157, y, 110, 26);
                Text(parent, time, size, color, -30, y, 132, 26);
            Text(parent, deaths, size, color, 77, y, 70, 26);

            if (hasCoins)
                 Text(parent, coins, size, color, 173, y, 78, 26);
        }
        void RenderPauseOrResult(MenuState state)
        {
            ArtBackdrop(canvas, "Modal backdrop", new Color(0.035f, 0.05f, 0.065f, 0.93f));

            bool victory = state == MenuState.Victory;
            bool paused = state == MenuState.Paused;
            bool hasSave = (paused || state == MenuState.GameOver) && CheckpointProgress.HasCheckpointForScene(SceneManager.GetActiveScene().path);

            var buildLevels = LevelCatalog.ReadBuildLevels();
            int current = buildLevels.FindIndex(entry => entry.ScenePath == SceneManager.GetActiveScene().path);
            bool next = victory && current >= 0 && current + 1 < buildLevels.Count && LevelUnlocks.IsUnlocked(buildLevels[current + 1].ScenePath);

            var actions = new List<(string label, Action action)>();
            if (paused) actions.Add(("Resume game", controller.Resume));
            else if (next) actions.Add(("Next level", () => controller.NextLevel()));
            else actions.Add((victory ? "Play again" : hasSave ? "Respawn at checkpoint" : "Restart level", () => controller.Restart()));

            if (paused && hasSave) actions.Add(("Respawn at checkpoint", () => controller.Restart()));
            if (hasSave) actions.Add(("Restart from beginning", () => controller.RestartFromBeginning()));
            else if (paused || next) actions.Add(("Restart level", () => controller.Restart()));
            actions.Add(("Level select", () => controller.GoToMenu()));

            float half = Mathf.Max(0, actions.Count - 3) * 30f;
            var panel = FramedPanel(canvas, "Pause and results", 464, 490 + half * 2f, 0, 0);
            mainContent = panel.gameObject;
            Text(panel, "LIGHTFOOTED", 13, Accent, 0, half + 207, 400, 24);
            Text(panel, paused ? "Take a breath" : victory ? "Level complete" : "Try again", 34, Color.white, 0, half + 158, 400, 50);
            Text(panel, paused ? "Your game is paused." : victory ? "You found your way through." : "A new attempt starts with a little light.", 17, Muted, 0, half + 111, 400, 42);

            float y = half + 43;
            for (int i = 0; i < actions.Count; i++, y -= 60)
                Button(panel, actions[i].label, 392, 48, 0, y, actions[i].action, i == 0);
            Button(panel, "Controls", 392, 42, 0, y + 3, ToggleControls);

            Text(panel, paused ? "Esc or P to resume  ·  Deaths: " + CheckpointProgress.deathTimes : victory && !next ? "All available levels complete. Thanks for playing!" : state == MenuState.GameOver ? "Deaths: " + CheckpointProgress.deathTimes : "You can retry as often as you like.", 14, Muted, 0, -half - 188, 400, 42);
            errorText = Text(panel, "", 14, new Color32(255, 180, 168, 255), 0, -half - 224, 416, 32);
        }

        void RenderLoading()
        {
            ArtBackdrop(canvas, "Loading background");
            LightMark(canvas, 0, 102, 1f, Accent);
            Text(canvas, "Finding the light...", 32, Color.white, 0, 22, 600, 52);
            Text(canvas, "Opening your level", 16, Muted, 0, -24, 600, 32);
        }

        void ToggleControls()
        {
            if (controls != null)
            {
                controls.SetActive(false); Destroy(controls); controls = null;
                mainContent.SetActive(true);
                if (focusBeforeControls != null) EventSystem.current?.SetSelectedGameObject(focusBeforeControls.gameObject);
                return;
            }
            focusBeforeControls = EventSystem.current?.currentSelectedGameObject?.GetComponent<Button>();
            mainContent.SetActive(false);
            var overlay = ArtBackdrop(canvas, "Controls screen"); controls = overlay.gameObject;
            var panel = FramedPanel(overlay, "Controls", 620, 570, 0, 0);
            Text(panel, "A little light goes a long way", 28, Color.white, 0, 233, 560, 56);
            Text(panel, "CONTROLS", 13, Accent, 0, 180, 560, 24);

            (string Key, string Action)[] rows =
            {
                ("A / D", "Move"),
                ("Space", "Jump"),
                ("Left Shift", "Dash"),
                ("Click a light, then F", "Rotate the light"),
                ("E", "Enter an open door"),
                ("Esc / P", "Pause or resume")
            };

            for (int i = 0; i < rows.Length; i++)
            {
                float y = 128 - i * 44;
                Text(panel, rows[i].Key, 20, Accent, -176, y, 208, 34);
                Text(panel, rows[i].Action, 20, Color.white, 114, y, 332, 34);
            }

            Text(panel, "Stay in the light to stay solid.", 16, Muted, 0, -169, 560, 62);
            var back = Button(panel, "Back", 432, 48, 0, -233, ToggleControls, true);
            EventSystem.current?.SetSelectedGameObject(back.gameObject);
        }

        public bool CloseControls()
        {
            if (controls == null) return false;
            ToggleControls();
            return true;
        }

        public void ShowError(string message) { if (errorText != null) errorText.text = message; }

        void Update()
        {
            UpdateClock();
            if (controller == null || controller.State != MenuState.LevelSelect) return;
            if (TitleScreen.Showing && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0))) { StartFromTitle(); return; }
            if (Input.inputString.Length == 0) return;
            typed = (typed + Input.inputString.ToUpperInvariant());
            if (typed.Length > LevelUnlocks.SecretWord.Length) typed = typed.Substring(typed.Length - LevelUnlocks.SecretWord.Length);
            if (typed != LevelUnlocks.SecretWord) return;
            typed = "";
            LevelUnlocks.UnlockAll();
            Render(controller);
            if (errorText != null) { errorText.color = Accent; errorText.text = "All levels unlocked"; }
        }

        void UpdateClock()
        {
            if (clockText == null) return;
            int seconds = Mathf.FloorToInt(LevelStats.AttemptSeconds);
            if (seconds == lastClockSeconds) return;
            lastClockSeconds = seconds;
            clockText.text = "TIME  " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        static RectTransform ArtBackdrop(Transform parent, string name, Color? color = null)
        {
            var backdrop = Fill(parent, color ?? Background, name);
            Rule(backdrop, 700, 2, -260, 206, new Color32(165, 234, 203, 18), -29);
            Rule(backdrop, 760, 2, 290, -206, new Color32(165, 234, 203, 18), -29);
            Rule(backdrop, 790, 1, 0, -282, new Color32(165, 234, 203, 45));
            LightMark(backdrop, -420, 0, 0.55f, new Color32(165, 234, 203, 65));
            LightMark(backdrop, 425, -218, 0.85f, new Color32(248, 212, 145, 40));
            return backdrop;
        }

        static RectTransform FramedPanel(Transform parent, string name, float width, float height, float x, float y)
        {
            var panel = Box(parent, name, width, height, x, y, Edge);
            var surface = Fill(panel, Panel, "Panel surface");
            surface.offsetMin = new Vector2(2, 2);
            surface.offsetMax = new Vector2(-2, -2);
            Rule(panel, 68, 3, -width / 2 + 44, height / 2 - 2, Accent);
            Rule(panel, 26, 2, width / 2 - 18, -height / 2 + 2, Gold);
            return panel;
        }

        static void LightMark(Transform parent, float x, float y, float scale, Color color)
        {
            var mark = Box(parent, "Light artwork", 48, 48, x, y);
            mark.localScale = Vector3.one * scale;
            Rule(mark, 38, 2, 0, 0, color);
            Rule(mark, 38, 2, 0, 0, color, 90);
            Rule(mark, 18, 18, 0, 0, color, 45);
            Rule(mark, 8, 8, 0, 0, Color.white, 45);
        }

        static void Rule(Transform parent, float width, float height, float x, float y, Color color, float angle = 0)
        {
            var line = Box(parent, "Light artwork", width, height, x, y, color);
            line.localRotation = Quaternion.Euler(0, 0, angle);
        }

        void FocusFirst()
        {
            foreach (var button in focusOrder)
                if (button != null && button.IsActive() && button.interactable)
                { EventSystem.current?.SetSelectedGameObject(button.gameObject); return; }
        }

        public void MoveFocus(bool backwards)
        {
            if (controller.State == MenuState.Playing) return;
            var available = focusOrder.FindAll(button => button != null && button.IsActive() && button.interactable);
            if (available.Count == 0 || EventSystem.current == null) return;
            int i = available.FindIndex(button => button.gameObject == EventSystem.current.currentSelectedGameObject);
            int next = i < 0 ? 0 : (i + (backwards ? -1 : 1) + available.Count) % available.Count;
            EventSystem.current.SetSelectedGameObject(available[next].gameObject);
        }

        static RectTransform Box(Transform parent, string name, float width, float height, float x, float y, Color? color = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition = new Vector2(x, y);
            if (color.HasValue) { var image = rect.gameObject.AddComponent<Image>(); image.color = color.Value; image.raycastTarget = false; }
            return rect;
        }

        static RectTransform Fill(Transform parent, Color color, string name)
        {
            var rect = Box(parent, name, 0, 0, 0, 0, color);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static TMP_Text Text(Transform parent, string value, float size, Color color, float x, float y, float width, float height)
        {
            var rect = Box(parent, "Text " + value, width, height, x, y);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value; text.font = TMP_Settings.defaultFontAsset; text.fontSize = size; text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        Button Button(Transform parent, string label, float width, float height, float x, float y, Action action, bool primary = false)
        {
            var rect = Box(parent, label, width, height, x, y, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            Rule(rect, 3, height - 12, -width / 2 + 7, 0, primary ? Background : Accent);
            var colors = button.colors;
            colors.normalColor = primary ? Accent : new Color32(43, 54, 67, 255);
            colors.highlightedColor = primary ? new Color32(193, 249, 224, 255) : new Color32(65, 85, 101, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(114, 183, 153, 255);
            colors.disabledColor = new Color32(44, 48, 53, 255);
            colors.fadeDuration = 0.08f; button.colors = colors;
            var text = Text(rect, label, 17, primary ? Background : Color.white, 0, 0, width - 32, height - 4);
            text.alignment = TextAlignmentOptions.Center;
            button.onClick.AddListener(() => action());
            focusOrder.Add(button);
            return button;
        }
    }

    // Keep focused cards visible when arrow keys / Tab move beyond the viewport.
    public sealed class MenuFocusScroll : MonoBehaviour, ISelectHandler
    {
        public ScrollRect Scroll;
        public void OnSelect(BaseEventData eventData)
        {
            if (Scroll == null) return;
            Canvas.ForceUpdateCanvases();
            float contentHeight = Scroll.content.rect.height;
            float viewportHeight = Scroll.viewport.rect.height;
            if (contentHeight <= viewportHeight) return;
            var rect = (RectTransform)transform;
            float top = -rect.anchoredPosition.y - rect.rect.height * (1 - rect.pivot.y);
            float visibleTop = Scroll.content.anchoredPosition.y;
            float target = top < visibleTop ? top : top + rect.rect.height > visibleTop + viewportHeight ? top + rect.rect.height - viewportHeight : visibleTop;
            Scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / (contentHeight - viewportHeight));
        }
    }
}
