using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NeonBreach
{
    /// <summary>
    /// Every screen of the game, built in code: hub, HUD, level-up cards, pause, settings, death and win screens.
    /// Layout is for a 1280 x 720 reference screen and scales to the window.
    /// </summary>
    public class Screens : MonoBehaviour
    {
        Game game;
        public Canvas canvas;
        RectTransform root;

        // HUD
        GameObject hud; Text timer, sectorName, killsT, levelT, dashT, objectiveT, helpT, bannerT; float bannerTimer;
        RectTransform xpFill; RawImage vignette; Image fade; ShapeGraphic minimap;
        readonly List<Text> floatPool = new(); RectTransform floatLayer;

        // screens
        public GameObject hub, levelup, pause, over, win, settings;
        Text coresT, chestResult, statsLine, godT; UIKit.NeonButton chestBtn, godBtn; RectTransform perkRow;
        Text luCores; readonly List<(UIKit.NeonButton b, ShapeGraphic icon, Text name, Text desc, Text lvl, Text dmg)> cards = new(); UIKit.NeonButton rerollBtn;
        Text overStats, winTitle, winStats, winNote; UIKit.NeonButton nextBtn;
        Slider musicSlider, sfxSlider; Text musicVal, sfxVal; UIKit.NeonButton soundBtn, fullBtn;
        GameObject settingsReturn;
        public List<UpgradeDef> shownCards = new();

        public static Screens Create(Game g, Camera cam)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            var s = go.AddComponent<Screens>();
            s.game = g;
            s.canvas = go.AddComponent<Canvas>();
            s.canvas.renderMode = RenderMode.ScreenSpaceCamera; // drawn by the game camera so the bloom makes titles glow
            s.canvas.worldCamera = cam; s.canvas.planeDistance = 5;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            s.root = (RectTransform)go.transform;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>();
            }
            s.Build();
            return s;
        }

        // ======================= BUILD =======================
        void Build()
        {
            BuildHud();
            BuildHub();
            BuildLevelUp();
            BuildPause();
            BuildOver();
            BuildWin();
            BuildSettings();
            BuildCodex();
            fade =UIKit.Panel(root, Pal.Bg, "Fade"); fade.rectTransform.Fill(); fade.raycastTarget = false; fade.color = Pal.A(Pal.Bg, 0);
        }

        GameObject Overlay(string name, float alpha = 0.92f)
        {
            var p = UIKit.Panel(root, new Color(0.012f, 0.016f, 0.04f, alpha), name);
            p.rectTransform.Fill();
            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        void BuildHud()
        {
            var h = UIKit.Rect(root, "HUD").Fill(); hud = h.gameObject;
            floatLayer = UIKit.Rect(h, "Floaters").Fill();
            var vt = UIKit.RadialTexture(new Color(1, 0.16f, 0.24f, 0), new Color(1, 0.16f, 0.24f, 0.85f), 128, 3.2f);
            vignette = UIKit.Raw(h, vt, "Vignette"); vignette.rectTransform.Fill(); vignette.color = new Color(1, 1, 1, 0);

            var xpBg = UIKit.Panel(h, new Color(0.05f, 0.06f, 0.1f), "XP"); xpBg.rectTransform.anchorMin = new Vector2(0, 1); xpBg.rectTransform.anchorMax = new Vector2(1, 1);
            xpBg.rectTransform.pivot = new Vector2(0.5f, 1); xpBg.rectTransform.sizeDelta = new Vector2(0, 6); xpBg.rectTransform.anchoredPosition = Vector2.zero; xpBg.raycastTarget = false;
            var fill = UIKit.Panel(xpBg.transform, Pal.Cyan, "Fill"); fill.material = UIKit.GlowMat; fill.raycastTarget = false;
            xpFill = fill.rectTransform; xpFill.anchorMin = Vector2.zero; xpFill.anchorMax = new Vector2(0, 1); xpFill.pivot = new Vector2(0, 0.5f); xpFill.offsetMin = xpFill.offsetMax = Vector2.zero;

            timer = UIKit.Label(h, "0:00", 26, new Color(0.92f, 0.96f, 1f), TextAnchor.UpperLeft, true, true); timer.rectTransform.Place(0, 1, 18, -14, 200, 34);
            sectorName = UIKit.Label(h, "The Breach", 15, Pal.CyanLight, TextAnchor.UpperLeft); sectorName.rectTransform.Place(0, 1, 18, -48, 260, 22);
            killsT = UIKit.Label(h, "Kills: 0", 15, Pal.Text, TextAnchor.UpperLeft); killsT.rectTransform.Place(0, 1, 18, -70, 260, 22);
            levelT = UIKit.Label(h, "Level: 1", 15, Pal.Text, TextAnchor.UpperLeft); levelT.rectTransform.Place(0, 1, 18, -92, 260, 22);
            dashT = UIKit.Label(h, "Dash ready", 15, Pal.CyanLight, TextAnchor.UpperLeft); dashT.rectTransform.Place(0, 1, 18, -114, 260, 22);
            objectiveT = UIKit.Label(h, "", 15, Pal.CyanLight, TextAnchor.UpperRight); objectiveT.rectTransform.Place(1, 1, -18, -16, 330, 60);
            helpT = UIKit.Label(h, "WASD / Arrows to move   •   SPACE to dash   •   ESC to pause", 13, new Color(0.33f, 0.36f, 0.45f), TextAnchor.LowerCenter);
            helpT.rectTransform.Place(0.5f, 0, 0, 10, 800, 20);
            bannerT = UIKit.Label(h, "", 40, Pal.Red, TextAnchor.MiddleCenter, true, true); bannerT.rectTransform.Place(0.5f, 0.5f, 0, 90, 1200, 60);

            var mm = UIKit.Rect(h, "Minimap").Place(0.5f, 1, 0, -12, 150, 100);
            var mmBg = UIKit.Panel(mm, new Color(0.024f, 0.04f, 0.08f, 0.75f)); mmBg.rectTransform.Fill(); mmBg.raycastTarget = false;
            var mmFrame = UIKit.Rect(mm, "Frame").Fill().gameObject.AddComponent<Frame>();
            mmFrame.fill = Color.clear; mmFrame.border = new Color(0.16f, 0.27f, 0.44f); mmFrame.borderWidth = 1; mmFrame.cut = 0; mmFrame.raycastTarget = false;
            minimap = UIKit.Rect(mm, "Dots").Fill().gameObject.AddComponent<ShapeGraphic>(); minimap.raycastTarget = false;
            hud.SetActive(false);
        }

        void BuildHub()
        {
            var bg = UIKit.Raw(root, UIKit.RadialTexture(new Color(0.04f, 0.08f, 0.16f), Pal.Bg, 256, 1.1f, new Vector2(0.5f, 0.62f)), "Hub");
            bg.rectTransform.Fill(); bg.raycastTarget = true; hub = bg.gameObject; var h = bg.transform;
            var title = UIKit.Label(h, "NEON BREACH", 68, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter, true, true); title.rectTransform.Place(0.5f, 0.5f, 0, 238, 900, 90);
            var glow = title.gameObject.AddComponent<Shadow>(); glow.effectColor = Pal.A(Pal.Cyan, 0.5f); glow.effectDistance = new Vector2(0, -3);
            var tag = UIKit.Label(h, "G H O S T   O P E R A T O R", 15, Pal.CyanLight, TextAnchor.MiddleCenter, true); tag.rectTransform.Place(0.5f, 0.5f, 0, 186, 600, 24);
            coresT = UIKit.Label(h, "◆ 0 DATA CORES", 18, Pal.Gold, TextAnchor.MiddleCenter, false, true); coresT.rectTransform.Place(0.5f, 0.5f, 0, 146, 600, 28);

            var enter = UIKit.Button(h, "ENTER THE GRID", 19, () => game.StartRun(), true); enter.rect.Place(0.5f, 0.5f, -150, 80, 270, 58);
            chestBtn = UIKit.Button(h, "OPEN DATA CHEST — 20 ◆", 18, () => game.OpenChest()); chestBtn.rect.Place(0.5f, 0.5f, 165, 80, 320, 58);
            UIKit.Button(h, "VIEW UPGRADES", 14, ShowCodex).rect.Place(0.5f, 0.5f, -205, 18, 200, 40);
            var set = UIKit.Button(h, "SETTINGS", 14, () => ShowSettings(hub)); set.rect.Place(0.5f, 0.5f, 0, 18, 170, 40);
            UIKit.Button(h, "DEV MODE", 14, () => game.StartHardMode(), false, Pal.Red).rect.Place(0.5f, 0.5f, 195, 18, 180, 40);
            godBtn = UIKit.Button(h, "DEV: GOD MODE — OFF", 14, () => game.ToggleGod(), false, Pal.Red); godBtn.rect.Place(0.5f, 0.5f, 0, -32, 290, 40);
            godT = godBtn.text;
            chestResult = UIKit.Label(h, "", 16, Pal.Green, TextAnchor.MiddleCenter, false, true); chestResult.rectTransform.Place(0.5f, 0.5f, 0, -76, 900, 26);
            var ph = UIKit.Label(h, "P E R M A N E N T   U P G R A D E S", 13, Pal.CyanLight, TextAnchor.MiddleCenter, true); ph.rectTransform.Place(0.5f, 0.5f, 0, -112, 600, 20);
            perkRow = UIKit.Rect(h, "Perks").Place(0.5f, 0.5f, 0, -146, 1100, 36);
            var ctrls = UIKit.Label(h, "WASD / ARROWS — MOVE   ·   SPACE — DASH   ·   ESC — PAUSE   ·   GAMEPAD WORKS TOO\nCollect ◆ Data Cores in runs · spend them on permanent upgrades · clear sectors to go deeper\nDEV MODE starts at Sector 6 with 1300 cores and 25 level-ups (for testing)", 13, new Color(0.38f, 0.42f, 0.5f));
            ctrls.rectTransform.Place(0.5f, 0.5f, 0, -214, 1000, 64);
            statsLine = UIKit.Label(h, "", 12, new Color(0.3f, 0.35f, 0.47f)); statsLine.rectTransform.Place(0.5f, 0.5f, 0, -266, 800, 20);
            var ver = UIKit.Label(h, "Unity version 0.2  ·  all 10 sectors", 11, new Color(0.23f, 0.27f, 0.38f)); ver.rectTransform.Place(0.5f, 0, 0, 14, 600, 18);
            hub.SetActive(false);
        }

        void BuildLevelUp()
        {
            levelup = Overlay("LevelUp", 0.88f); var l = levelup.transform;
            var t = UIKit.Label(l, "LEVEL UP", 40, Pal.Cyan, TextAnchor.MiddleCenter, true, true); t.rectTransform.Place(0.5f, 0.5f, 0, 255, 600, 56);
            luCores = UIKit.Label(l, "", 15, Pal.Dim); luCores.rectTransform.Place(0.5f, 0.5f, 0, 216, 600, 22);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UIKit.Button(l, "", 1, () => game.PickCard(idx));
                b.rect.Place(0.5f, 0.5f, (i - 1) * 250, 20, 226, 300);
                b.frame.fill = new Color(0.063f, 0.094f, 0.153f, 0.95f); b.frame.border = Pal.CardEdge; b.frame.cut = 14;
                b.text.text = (i + 1).ToString(); b.text.fontSize = 13; b.text.color = new Color(0.3f, 0.36f, 0.47f);
                b.text.alignment = TextAnchor.UpperLeft; b.text.rectTransform.offsetMin = new Vector2(12, 0); b.text.rectTransform.offsetMax = new Vector2(0, -10);
                var icon = UIKit.Rect(b.rect, "Icon").Place(0.5f, 1, 0, -24, 64, 64).gameObject.AddComponent<ShapeGraphic>(); icon.raycastTarget = false;
                icon.material = UIKit.GlowMat;
                var name = UIKit.Label(b.rect, "", 19, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter, true); name.rectTransform.Place(0.5f, 1, 0, -100, 210, 28);
                var desc = UIKit.Label(b.rect, "", 13, new Color(0.6f, 0.64f, 0.73f), TextAnchor.UpperCenter); desc.rectTransform.Place(0.5f, 1, 0, -134, 196, 80);
                var lvl = UIKit.Label(b.rect, "", 13, Pal.CyanLight, TextAnchor.MiddleCenter, true); lvl.rectTransform.Place(0.5f, 0, 0, 44, 210, 22);
                var dmg = UIKit.Label(b.rect, "", 12, new Color(1f, 0.62f, 0.42f)); dmg.rectTransform.Place(0.5f, 0, 0, 22, 210, 20);
                cards.Add((b, icon, name, desc, lvl, dmg));
            }
            rerollBtn = UIKit.Button(l, "REROLL — 5 ◆", 15, () => game.Reroll()); rerollBtn.rect.Place(0.5f, 0.5f, 0, -190, 260, 44);
            var hint = UIKit.Label(l, "Click a card, or press 1 / 2 / 3.   R to reroll.", 12, new Color(0.33f, 0.36f, 0.45f)); hint.rectTransform.Place(0.5f, 0.5f, 0, -236, 600, 20);
        }

        void BuildPause()
        {
            pause = Overlay("Pause"); var p = pause.transform;
            var t = UIKit.Label(p, "PAUSED", 40, Pal.Cyan, TextAnchor.MiddleCenter, true, true); t.rectTransform.Place(0.5f, 0.5f, 0, 170, 600, 56);
            UIKit.Button(p, "RESUME", 17, () => game.Resume(), true).rect.Place(0.5f, 0.5f, 0, 90, 280, 48);
            UIKit.Button(p, "SETTINGS", 15, () => ShowSettings(pause)).rect.Place(0.5f, 0.5f, 0, 32, 280, 44);
            UIKit.Button(p, "RESTART SECTOR", 15, () => game.RestartSector()).rect.Place(0.5f, 0.5f, 0, -24, 280, 44);
            UIKit.Button(p, "QUIT TO GRID", 15, () => game.ToHub()).rect.Place(0.5f, 0.5f, 0, -80, 280, 44);
            var h = UIKit.Label(p, "ESC / P to resume", 12, new Color(0.33f, 0.36f, 0.45f)); h.rectTransform.Place(0.5f, 0.5f, 0, -130, 400, 20);
        }

        void BuildOver()
        {
            over = Overlay("Over"); var o = over.transform;
            var t = UIKit.Label(o, "SIGNAL LOST", 48, Pal.Red, TextAnchor.MiddleCenter, true, true); t.rectTransform.Place(0.5f, 0.5f, 0, 190, 800, 64);
            overStats = UIKit.Label(o, "", 15, new Color(0.67f, 0.7f, 0.77f), TextAnchor.UpperCenter); overStats.rectTransform.Place(0.5f, 0.5f, 0, -12, 820, 270);
            UIKit.Button(o, "RETURN TO GRID", 17, () => game.ToHub(), true).rect.Place(0.5f, 0.5f, 0, -200, 280, 50);
        }

        void BuildWin()
        {
            win = Overlay("Win"); var w = win.transform;
            winTitle = UIKit.Label(w, "SECTOR CLEARED", 46, Pal.Green, TextAnchor.MiddleCenter, true, true); winTitle.rectTransform.Place(0.5f, 0.5f, 0, 90, 800, 64);
            winStats = UIKit.Label(w, "", 16, new Color(0.67f, 0.7f, 0.77f)); winStats.rectTransform.Place(0.5f, 0.5f, 0, 32, 800, 50);
            nextBtn = UIKit.Button(w, "NEXT SECTOR →", 17, () => game.NextSector(), true); nextBtn.rect.Place(0.5f, 0.5f, -110, -40, 200, 50);
            UIKit.Button(w, "BANK & RETURN", 17, () => game.ToHub()).rect.Place(0.5f, 0.5f, 110, -40, 200, 50);
            winNote = UIKit.Label(w, "", 13, Pal.Dim); winNote.rectTransform.Place(0.5f, 0.5f, 0, -96, 800, 22);
        }

        void BuildSettings()
        {
            settings = Overlay("Settings", 1f); var s = settings.transform;
            var t = UIKit.Label(s, "SETTINGS", 34, Pal.CyanLight, TextAnchor.MiddleCenter, true, true); t.rectTransform.Place(0.5f, 0.5f, 0, 190, 600, 50);
            (musicSlider, musicVal) = SliderRow(s, "MUSIC", 110, v => game.SetMusicVol(v));
            (sfxSlider, sfxVal) = SliderRow(s, "SOUND FX", 40, v => game.SetSfxVol(v));
            soundBtn = UIKit.Button(s, "SOUND: ON", 14, () => game.ToggleMute()); soundBtn.rect.Place(0.5f, 0.5f, -80, -30, 150, 40);
            fullBtn = UIKit.Button(s, "FULLSCREEN: OFF", 14, () => game.ToggleFullscreen()); fullBtn.rect.Place(0.5f, 0.5f, 90, -30, 180, 40);
            var note = UIKit.Label(s, "Sound effects are not made yet (the game is silent apart from Sector 1 music).", 12, new Color(0.38f, 0.42f, 0.5f)); note.rectTransform.Place(0.5f, 0.5f, 0, -80, 700, 20);
            UIKit.Button(s, "CLOSE", 17, CloseSettings, true).rect.Place(0.5f, 0.5f, 0, -150, 200, 48);
        }

        (Slider, Text) SliderRow(Transform parent, string label, float y, System.Action<float> onChange)
        {
            var l = UIKit.Label(parent, label, 14, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleLeft, true); l.rectTransform.Place(0.5f, 0.5f, -160, y + 22, 200, 22);
            l.rectTransform.pivot = new Vector2(0, 0.5f);
            var val = UIKit.Label(parent, "50%", 14, Pal.CyanLight, TextAnchor.MiddleRight); val.rectTransform.Place(0.5f, 0.5f, 160, y + 22, 100, 22);
            val.rectTransform.pivot = new Vector2(1, 0.5f);
            var r = UIKit.Rect(parent, label + " Slider").Place(0.5f, 0.5f, 0, y, 320, 18);
            var bg = UIKit.Panel(r, new Color(0.08f, 0.12f, 0.2f)); bg.rectTransform.Fill();
            var fa = UIKit.Rect(r, "Fill Area").Fill(); fa.offsetMax = new Vector2(-9, 0); fa.offsetMin = new Vector2(9, 0);
            var f = UIKit.Panel(fa, Pal.Cyan, "Fill"); f.rectTransform.Fill(); f.raycastTarget = false;
            var ha = UIKit.Rect(r, "Handle Area").Fill(); ha.offsetMax = new Vector2(-9, 0); ha.offsetMin = new Vector2(9, 0);
            var hd = UIKit.Panel(ha, new Color(0.75f, 0.94f, 1f), "Handle"); hd.rectTransform.sizeDelta = new Vector2(18, 0);
            var sl = r.gameObject.AddComponent<Slider>();
            sl.fillRect = f.rectTransform; sl.handleRect = hd.rectTransform; sl.targetGraphic = hd; sl.minValue = 0; sl.maxValue = 1;
            sl.onValueChanged.AddListener(v => { val.text = Mathf.RoundToInt(v * 100) + "%"; onChange(v); });
            return (sl, val);
        }

        // ======================= HUB =======================
        public void ShowHub()
        {
            HideAll(); hub.SetActive(true); hud.SetActive(false); RefreshHub();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        public void RefreshHub()
        {
            var d = Save.Data;
            coresT.text = "◆ " + d.cores + " DATA CORES";
            bool allMax = true; foreach (var p in Perks.Pool) if (Save.Perk(p.id) < p.max) allMax = false;
            chestBtn.SetText(allMax ? "DATA CHEST — ALL UNLOCKED" : "OPEN DATA CHEST — " + Tuning.ChestCost + " ◆");
            chestBtn.SetInteractable(d.cores >= Tuning.ChestCost && !allMax);
            godT.text = "DEV: GOD MODE — " + (Run.GodMode ? "ON" : "OFF");
            godBtn.frame.border = Run.GodMode ? Pal.Green : Pal.Red; godBtn.frame.SetVerticesDirty();
            godT.color = Run.GodMode ? Pal.Green : new Color(1f, 0.6f, 0.66f);
            statsLine.text = d.runs > 0 ? $"Runs: {d.runs}   ·   Sectors cleared: {d.sectorsCleared}   ·   Best kills in a run: {d.bestKills}" : "";
            // perk chips
            for (int i = perkRow.childCount - 1; i >= 0; i--) Destroy(perkRow.GetChild(i).gameObject);
            var owned = new List<PerkDef>(); foreach (var p in Perks.Pool) if (Save.Perk(p.id) > 0) owned.Add(p);
            if (owned.Count == 0)
            {
                var none = UIKit.Label(perkRow, "none yet — open a Data Chest", 13, new Color(0.45f, 0.5f, 0.6f)); none.rectTransform.Fill();
                return;
            }
            float total = 0; var widths = new List<float>();
            foreach (var p in owned)
            {
                string label = p.name + (p.max > 1 ? " " + Save.Perk(p.id) : "");
                float w = 46 + label.Length * 7.6f; widths.Add(w); total += w + 10;
            }
            float x = -total / 2 + 5;
            for (int i = 0; i < owned.Count; i++)
            {
                var p = owned[i];
                var chip = UIKit.Rect(perkRow, "Chip").Place(0.5f, 0.5f, x + widths[i] / 2, 0, widths[i], 32);
                var fr = chip.gameObject.AddComponent<Frame>(); fr.fill = new Color(0.04f, 0.06f, 0.1f, 0.9f); fr.border = new Color(0.16f, 0.27f, 0.44f); fr.borderWidth = 1; fr.cut = 6; fr.raycastTarget = false;
                var ic = UIKit.Rect(chip, "Icon").Place(0, 0.5f, 8, 0, 20, 20).gameObject.AddComponent<ShapeGraphic>(); ic.raycastTarget = false;
                string id = p.id; var col = Icons.ColorFor(id); ic.build = b => Icons.Draw(b, id, col, 2f); ic.material = UIKit.GlowMat;
                var t = UIKit.Label(chip, p.name + (p.max > 1 ? " " + Save.Perk(p.id) : ""), 13, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleLeft);
                t.rectTransform.Fill(); t.rectTransform.offsetMin = new Vector2(34, 0);
                x += widths[i] + 10;
            }
        }

        public void ChestResult(string s) { chestResult.text = s; }

        // ======================= HUD =======================
        public void ShowHud() { HideAll(); hud.SetActive(true); bannerTimer = 0; bannerT.color = Pal.A(bannerT.color, 0); }

        public void Banner(string t, Color c) { bannerT.text = t; bannerT.color = c; bannerTimer = 2.2f; }
        public void Objective(string t) { objectiveT.text = t; }

        public void UpdateHud(Run r, Camera cam, float dt)
        {
            int el = Mathf.FloorToInt(r.runTime);
            timer.text = el / 60 + ":" + (el % 60).ToString("00");
            sectorName.text = r.LV.name; sectorName.color = r.LV.accent2;
            killsT.text = "Kills: " + r.kills; levelT.text = "Level: " + r.level;
            dashT.text = r.dashCd > 0 ? "Dash " + r.dashCd.ToString("0.0") + "s" : "Dash ready";
            dashT.color = r.dashCd > 0 ? new Color(0.33f, 0.33f, 0.4f) : r.LV.accent2;
            xpFill.anchorMax = new Vector2(Mathf.Clamp01(r.xp / r.xpNeeded), 1);
            xpFill.GetComponent<Image>().color = r.LV.accent;
            objectiveT.color = r.LV.accent2;
            // banner fades out
            if (bannerTimer > 0) { bannerTimer -= dt; float a = Mathf.Clamp01(bannerTimer / 0.3f); bannerT.color = Pal.A(bannerT.color, a); }
            // low-health / hit vignette
            float hpFrac = r.player.hp / r.player.maxhp, danger = hpFrac < 0.5f ? (0.5f - hpFrac) * 0.9f : 0;
            if (hpFrac < 0.25f) danger += 0.12f + 0.12f * Mathf.Sin(Time.unscaledTime * 1000 / 160);
            vignette.color = new Color(1, 1, 1, Mathf.Min(0.92f, Mathf.Max(r.dmgVig, danger)));
            // minimap
            minimap.build = b =>
            {
                float sx = 2f / Tuning.WorldW, sy = 2f / Tuning.WorldH;
                void Dot(float x, float y, Color c) => b.Box(-1 + x * sx - 0.035f, 1 - y * sy - 0.05f, 0.07f, 0.1f, c);
                if (r.phase == "explore") foreach (var n in r.nodes) if (!n.dead) Dot(n.x, n.y, Pal.Gold);
                if (r.phase == "escape") Dot(r.objective.x, r.objective.y, Pal.Green);
                if (r.boss != null) Dot(r.boss.x, r.boss.y, r.LV.wall);
                Dot(r.player.x, r.player.y, r.LV.accent2);
            };
            minimap.Rebuild();
            DrawFloaters(r, cam);
        }

        void DrawFloaters(Run r, Camera cam)
        {
            int used = 0;
            foreach (var f in r.floaters) Floater(cam, f.x, f.y, f.text, Pal.A(f.color, Mathf.Clamp01(f.life * 1.5f)), f.big ? 20 : 14, used++);
            foreach (var l in r.labels) Floater(cam, l.x, l.y, l.text, l.color, l.size, used++);
            for (int i = used; i < floatPool.Count; i++) if (floatPool[i].gameObject.activeSelf) floatPool[i].gameObject.SetActive(false);
        }

        void Floater(Camera cam, float x, float y, string text, Color c, int size, int i)
        {
            while (floatPool.Count <= i)
            {
                var t = UIKit.Label(floatLayer, "", 14, Color.white, TextAnchor.MiddleCenter, true);
                t.rectTransform.sizeDelta = new Vector2(120, 30); floatPool.Add(t);
            }
            var ft = floatPool[i];
            if (!ft.gameObject.activeSelf) ft.gameObject.SetActive(true);
            var sp = cam.WorldToScreenPoint(new Vector3(x, -y, 0));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, sp, cam, out var lp);
            ft.rectTransform.anchoredPosition = lp; ft.text = text; ft.color = c; ft.fontSize = size;
        }

        public void SetFade(float a) { fade.color = Pal.A(Pal.Bg, a); fade.raycastTarget = a > 0.01f; }

        // ======================= LEVEL UP =======================
        public void ShowLevelUp(Run r, List<UpgradeDef> pick)
        {
            shownCards = pick;
            levelup.SetActive(true);
            luCores.text = "Level " + r.level + "  ·  choose one  ·  <color=#ffe14f>◆ " + r.runCores + "</color>";
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                bool on = i < pick.Count; c.b.rect.gameObject.SetActive(on); if (!on) continue;
                var u = pick[i];
                string id = u.id; var col = Icons.ColorFor(id);
                c.icon.build = b => Icons.Draw(b, id, col, 4f); c.icon.Rebuild();
                c.name.text = u.name; c.desc.text = u.desc; c.lvl.text = u.lvl();
                c.dmg.text = "";
                if (u.kind == "wpn" && u.dmg != null)
                {
                    var d = u.dmg();
                    if (d.HasValue) c.dmg.text = d.Value.next > d.Value.now ? $"{d.Value.now:0.#} > {d.Value.next:0.#} dmg per hit" : $"{d.Value.now:0.#} dmg per hit";
                }
                c.b.frame.border = u.kind == "wpn" ? new Color(0.16f, 0.3f, 0.45f) : Pal.CardEdge; c.b.frame.SetVerticesDirty();
            }
            int cost = r.RerollCost;
            rerollBtn.SetText("REROLL — " + cost + " ◆");
            rerollBtn.SetInteractable(r.runCores >= cost);
            EventSystem.current?.SetSelectedGameObject(cards[0].b.button.gameObject);
        }

        public void HideLevelUp() => levelup.SetActive(false);

        // ======================= PAUSE / OVER / WIN =======================
        public void ShowPause(bool on) { pause.SetActive(on); if (on) EventSystem.current?.SetSelectedGameObject(null); }

        public void ShowOver(string html) { over.SetActive(true); overStats.text = html; }

        public bool NextShown => nextBtn.rect.gameObject.activeSelf;
        public string WinTitle => winTitle.text;

        public void ShowWin(string title, string stats, bool canNext, string note)
        {
            win.SetActive(true); winTitle.text = title; winStats.text = stats;
            nextBtn.rect.gameObject.SetActive(canNext); winNote.text = note;
        }

        // ======================= SETTINGS =======================
        public void ShowSettings(GameObject from)
        {
            settingsReturn = from;
            settings.SetActive(true); settings.transform.SetAsLastSibling(); fade.transform.SetAsLastSibling();
            musicSlider.SetValueWithoutNotify(Save.Data.musicVol); musicVal.text = Mathf.RoundToInt(Save.Data.musicVol * 100) + "%";
            sfxSlider.SetValueWithoutNotify(Save.Data.sfxVol); sfxVal.text = Mathf.RoundToInt(Save.Data.sfxVol * 100) + "%";
            RefreshSettings();
        }

        public void RefreshSettings()
        {
            soundBtn.SetText(Save.Data.muted ? "SOUND: OFF" : "SOUND: ON");
            fullBtn.SetText(Screen.fullScreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF");
        }

        public void CloseSettings() { settings.SetActive(false); Save.Write(); }
        public bool SettingsOpen => settings.activeSelf;

        // ======================= CODEX ("VIEW UPGRADES") =======================
        public GameObject codex; RectTransform codexContent, codexViewport;
        public int CodexWeapons, CodexPassives;

        static readonly (string id, string name, string text)[] CheatSheet =
        {
            ("damage", "Weapon Power", "ALL weapons hit harder (+ drone damage)"),
            ("crit", "Targeting", "Crit chance for ALL weapons"),
            ("cdr", "Overclock", "Faster fire/pulse rate for ALL timed weapons (beam, pulse, mines, discs, turrets, wisps…)"),
            ("area", "Amplitude", "Bigger area weapons: Pulse Nova, Frost Field, Black Hole, Beam width, Orbital Blade"),
            ("pspeed", "Muzzle Velocity", "Faster projectiles: Bolt Array, Scatter, Turret shots"),
            ("magnet", "Tractor Field", "Wider XP/pickup magnet (utility)"),
            ("xp", "Data Sync", "More XP per gem (utility)"),
            ("luck", "Fortune", "Better drop luck (utility)"),
            ("speed", "Servo Boost", "Player move speed (defense/mobility)"),
            ("armor", "Plating / Deflector", "Damage reduction / dodge (survivability)"),
        };

        /// <summary>The browser's openCodex(): every weapon and passive you can find in a run, plus the cheat sheet.</summary>
        void BuildCodex()
        {
            codex = Overlay("Codex", 1f); var c = codex.transform;
            var t = UIKit.Label(c, "ARSENAL", 30, Pal.CyanLight, TextAnchor.MiddleCenter, true, true); t.rectTransform.Place(0.5f, 1, 0, -30, 600, 40);
            var sub = UIKit.Label(c, "Everything you can find in a run   ·   scroll with the mouse wheel, arrows or stick", 12, Pal.Dim); sub.rectTransform.Place(0.5f, 1, 0, -66, 800, 20);
            // scrolling viewport
            codexViewport = UIKit.Rect(c, "Viewport"); codexViewport.anchorMin = new Vector2(0.5f, 0); codexViewport.anchorMax = new Vector2(0.5f, 1);
            codexViewport.sizeDelta = new Vector2(1140, 0); codexViewport.offsetMin = new Vector2(-570, 80); codexViewport.offsetMax = new Vector2(570, -84);
            var vpImg = codexViewport.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.01f); // catches the mouse wheel
            codexViewport.gameObject.AddComponent<RectMask2D>();
            codexContent = UIKit.Rect(codexViewport, "Content");
            codexContent.anchorMin = new Vector2(0, 1); codexContent.anchorMax = new Vector2(1, 1); codexContent.pivot = new Vector2(0.5f, 1);
            codexContent.anchoredPosition = Vector2.zero;
            var sr = codexViewport.gameObject.AddComponent<ScrollRect>();
            sr.viewport = codexViewport; sr.content = codexContent; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40; sr.inertia = false;

            var ups = new Run(0, 0).Upgrades; // only names / descriptions are read here
            float y = 0;
            y = CodexSection(ups, "wpn", "WEAPONS — evolve at max level", Pal.CyanLight, "WEAPON", y, out CodexWeapons);
            y = CodexSection(ups, "pas", "PASSIVES — stat boosts", new Color(1f, 0.85f, 0.42f), "PASSIVE", y, out CodexPassives);
            var sh = UIKit.Label(codexContent, "CHEAT SHEET — what buffs affect what", 13, new Color(0.63f, 1f, 0.81f), TextAnchor.MiddleCenter, true);
            sh.rectTransform.Place(0.5f, 1, 0, -(y + 22), 800, 22); y += 44;
            float boxH = CheatSheet.Length * 26 + 20;
            var box = UIKit.Rect(codexContent, "Sheet").Place(0.5f, 1, 0, -y, 760, boxH);
            var bf = box.gameObject.AddComponent<Frame>(); bf.fill = new Color(0.063f, 0.094f, 0.153f, 0.9f); bf.border = Pal.CardEdge; bf.borderWidth = 1; bf.cut = 10; bf.raycastTarget = false;
            for (int i = 0; i < CheatSheet.Length; i++)
            {
                var (id, name, text) = CheatSheet[i];
                var ic = UIKit.Rect(box, "Icon").Place(0, 1, 26, -(13 + i * 26), 18, 18).gameObject.AddComponent<ShapeGraphic>(); ic.raycastTarget = false;
                var col = Icons.ColorFor(id); ic.build = b => Icons.Draw(b, id, col, 1.6f); ic.material = UIKit.GlowMat;
                var l = UIKit.Label(box, $"<b><color=#ffd86c>{name}</color></b>  <color=#9aa4ba>— {text}</color>", 12, Pal.Text, TextAnchor.MiddleLeft);
                l.rectTransform.Place(0, 1, 46, -(22 + i * 26), 690, 24); l.rectTransform.pivot = new Vector2(0, 0.5f);
            }
            y += boxH + 20;
            codexContent.sizeDelta = new Vector2(0, y);
            UIKit.Button(c, "CLOSE", 16, CloseCodex, true).rect.Place(0.5f, 0, 0, 40, 200, 46);
        }

        float CodexSection(List<UpgradeDef> ups, string kind, string title, Color col, string tag, float y, out int count)
        {
            var h = UIKit.Label(codexContent, title, 13, col, TextAnchor.MiddleCenter, true); h.rectTransform.Place(0.5f, 1, 0, -(y + 18), 800, 22);
            y += 40;
            const int perRow = 5; const float cw = 214, ch = 106, gap = 10;
            count = 0;
            foreach (var u in ups)
            {
                if (u.kind != kind) continue;
                int row = count / perRow, colI = count % perRow; count++;
                float x = (colI - (perRow - 1) / 2f) * (cw + gap);
                var card = UIKit.Rect(codexContent, "Card " + u.id).Place(0.5f, 1, x, -(y + row * (ch + gap)), cw, ch); // Place pivots on the top edge
                var f = card.gameObject.AddComponent<Frame>(); f.fill = new Color(0.063f, 0.094f, 0.153f, 0.9f); f.border = Pal.CardEdge; f.borderWidth = 1; f.cut = 10; f.raycastTarget = false;
                string id = u.id; var ic = Icons.ColorFor(id);
                var icon = UIKit.Rect(card, "Icon").Place(0, 1, 12, -8, 28, 28).gameObject.AddComponent<ShapeGraphic>(); icon.raycastTarget = false;
                icon.build = b => Icons.Draw(b, id, ic, 2.2f); icon.material = UIKit.GlowMat;
                var n = UIKit.Label(card, u.name, 14, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleLeft, true); n.rectTransform.Place(0, 1, 44, -22, 126, 22); n.rectTransform.pivot = new Vector2(0, 0.5f);
                var tg = UIKit.Label(card, tag, 9, col, TextAnchor.MiddleRight, true); tg.rectTransform.Place(1, 1, -10, -22, 60, 16); tg.rectTransform.pivot = new Vector2(1, 0.5f);
                var d = UIKit.Label(card, u.desc, 11, new Color(0.6f, 0.64f, 0.73f), TextAnchor.UpperLeft); d.rectTransform.Place(0.5f, 1, 0, -42, cw - 24, 56);
            }
            int rows = (count + perRow - 1) / perRow;
            return y + rows * (ch + gap) + 22;
        }

        public void ShowCodex()
        {
            codex.SetActive(true); codex.transform.SetAsLastSibling(); fade.transform.SetAsLastSibling();
            codexContent.anchoredPosition = Vector2.zero;
            EventSystem.current?.SetSelectedGameObject(null);
        }
        public void CloseCodex() { if (codex != null) codex.SetActive(false); }
        public bool CodexOpen => codex != null && codex.activeSelf;
        public void ScrollCodex(float dy)
        {
            if (Mathf.Abs(dy) < 0.001f) return;
            float max = Mathf.Max(0, codexContent.rect.height - codexViewport.rect.height);
            codexContent.anchoredPosition = new Vector2(0, Mathf.Clamp(codexContent.anchoredPosition.y + dy, 0, max));
        }

        void HideAll()
        {
            foreach (var g in new[] { hub, levelup, pause, over, win, settings, codex }) g.SetActive(false);
        }
    }
}
