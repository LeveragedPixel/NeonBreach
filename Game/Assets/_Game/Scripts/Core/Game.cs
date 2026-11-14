using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonBreach
{
    /// <summary>
    /// Start-up and the flow between screens (hub → sector → level-ups → win or death → hub).
    /// The game builds itself in code from an empty scene, the same approach as the studio's other Unity projects.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Hub, Play, LevelUp, Pause, Win, Over, Transition }
        public State state = State.Hub;

        public Camera cam;
        public Neon neon;
        public Screens ui;
        public Music music;
        public Run run;
        public int levelIndex;
        float hubClock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("NEON BREACH");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            AutoTest.Prepare(); // reads -autotest before anything touches the save file
            Save.Load();
            SetupCamera();
            neon = Neon.Create(transform);
            Sfx.Init(gameObject);
            music = Music.Create(gameObject);
            ApplyAudioSettings();
            ui = Screens.Create(this, cam);
            ui.ShowHub();
            music.StartMenu();
            AutoTest.TryStart(gameObject);
        }

        void SetupCamera()
        {
            var cgo = new GameObject("Camera");
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = Tuning.ViewH / 2;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Pal.Bg;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100;
            cam.transform.position = new Vector3(Tuning.WorldW / 2, -Tuning.WorldH / 2, -10);
            cam.allowHDR = true;
            var data = cgo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            cgo.AddComponent<AudioListener>();
            // glow: a global volume with bloom (profile asset made by the build script so the shaders ship)
            var vgo = new GameObject("Glow Volume");
            vgo.transform.SetParent(transform, false);
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10;
            var prof = Resources.Load<VolumeProfile>("NeonVolume");
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); ConfigureProfile(prof); }
            vol.sharedProfile = prof;
        }

        /// <summary>Bloom settings for the neon look. Also used by the build script to make the saved profile.</summary>
        public static void ConfigureProfile(VolumeProfile prof)
        {
            if (!prof.TryGet<Bloom>(out var bloom)) bloom = prof.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(1.35f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(true);
            if (!prof.TryGet<Tonemapping>(out var tm)) tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.None);
            if (!prof.TryGet<Vignette>(out var vg)) vg = prof.Add<Vignette>(true);
            vg.intensity.Override(0.22f); vg.smoothness.Override(0.5f); vg.color.Override(Color.black);
        }

        // ======================= flow =======================
        public void StartRun()
        {
            ui.CloseCodex();
            levelIndex = 0;
            Save.Data.runs++; Save.Write();
            StartLevel(null, 0);
        }

        void StartLevel(Run prev, int cores)
        {
            run = new Run(levelIndex, cores);
            run.OnBanner = (t, c) => ui.Banner(t, c);
            run.OnObjective = t => ui.Objective(t);
            run.OnLevelUp = OpenLevelUp;
            run.OnWin = Win;
            run.OnDeath = Death;
            run.OnBossWake = () => music.ToBoss();
            run.OnBossDown = () => music.ToCalm();
            run.Reset();
            if (prev != null) run.CarryFrom(prev);
            ui.ShowHud();
            music.SetLevel(levelIndex);
            ui.Banner("SECTOR " + (levelIndex + 1) + " — " + run.LV.name.ToUpper(), run.LV.accent);
            state = State.Play;
        }

        public void OpenLevelUp()
        {
            state = State.LevelUp;
            run.rerollCount = 0;
            ui.ShowLevelUp(run, run.RollCards());
        }

        public void PickCard(int i)
        {
            if (state != State.LevelUp || i >= ui.shownCards.Count) return;
            run.Choose(ui.shownCards[i]);
            ui.HideLevelUp();
            if (run.pendingLevelUps > 0) OpenLevelUp(); else state = State.Play;
        }

        public void Reroll()
        {
            if (state != State.LevelUp) return;
            int cost = run.RerollCost;
            if (run.runCores < cost) return;
            run.runCores -= cost; run.rerollCount++;
            ui.ShowLevelUp(run, run.RollCards());
        }

        public void Pause() { if (state != State.Play) return; state = State.Pause; ui.ShowPause(true); music.Duck(true); }
        public void Resume() { if (state != State.Pause) return; state = State.Play; ui.ShowPause(false); ui.CloseSettings(); music.Duck(false); }
        public void RestartSector() { ui.ShowPause(false); music.Duck(false); StartLevel(null, run.runCores); }

        void Win()
        {
            state = State.Win;
            Save.Data.sectorsCleared++; Save.Data.bestKills = Mathf.Max(Save.Data.bestKills, run.kills); Save.Write();
            bool last = levelIndex >= Levels.All.Length - 1;
            bool canNext = !last && levelIndex + 1 < Levels.Playable;
            string stats = $"{run.LV.name} cleared  •  {run.kills} kills  •  Level {run.level}\n<color=#ffe14f>◆ {run.runCores} Data Cores this run</color>";
            if (last) Bank(); // the final sector banks the run straight away, like the browser
            ui.ShowWin(last ? "BREACH SEALED" : "SECTOR CLEARED", stats, canNext, last ? "All 10 sectors cleared. The grid is yours." : "");
        }

        /// <summary>DEV MODE (the browser's startHardMode): start at Sector 6 with 1300 cores and 25 level-ups to pick.</summary>
        public void StartHardMode()
        {
            ui.CloseCodex();
            levelIndex = 5;
            StartLevel(null, 1300);
            run.level = 26; run.xp = 0; run.xpNeeded = 200; // natural levelling continues after the granted picks
            run.pendingLevelUps = 25;
            OpenLevelUp();
        }

        /// <summary>Self-test only: start a fresh run directly in any sector.</summary>
        public void StartSectorForTest(int index)
        {
            levelIndex = index;
            StartLevel(null, 0);
        }

        void Death()
        {
            state = State.Over;
            var sb = new StringBuilder();
            int el = Mathf.FloorToInt(run.runTime);
            sb.Append($"Sector {levelIndex + 1} reached  •  Character Level {run.level}\n\n");
            sb.Append($"<size=24><b><color=#ff8f9c>{run.kills} ENEMIES SLAIN</color></b></size>\n");
            sb.Append($"<color=#8890a4>Survived {el / 60}:{el % 60:00}  •  </color><color=#ffe14f>◆ {run.runCores} Data Cores banked</color>\n\n");
            string W = "", P = "";
            foreach (var u in run.Upgrades)
                if (run.pickCounts.TryGetValue(u.id, out var n))
                {
                    string chip = $"{u.name} <color=#6fe9ff>Lv{n}</color>     ";
                    if (u.kind == "wpn") W += chip; else P += chip;
                }
            if (W.Length > 0) sb.Append("<size=12><color=#6fe9ff>WEAPONS</color></size>\n" + W + "\n\n");
            if (P.Length > 0) sb.Append("<size=12><color=#ffd86c>PASSIVES</color></size>\n" + P);
            ui.ShowOver(sb.ToString());
            Bank();
        }

        void Bank()
        {
            if (run == null) return;
            Save.Data.cores += run.runCores; run.runCores = 0;
            Save.Data.bestKills = Mathf.Max(Save.Data.bestKills, run.kills);
            Save.Write();
        }

        public void ToHub()
        {
            Bank();
            run = null; state = State.Hub;
            ui.ChestResult("");
            music.StopRun(); music.Duck(false); music.StartMenu();
            ui.ShowHub();
        }

        public void NextSector()
        {
            if (state != State.Win) return;
            StartCoroutine(NextSectorFade());
        }

        IEnumerator NextSectorFade()
        {
            state = State.Transition;
            for (float t = 0; t < 0.55f; t += Time.unscaledDeltaTime) { ui.SetFade(t / 0.55f); yield return null; }
            ui.SetFade(1);
            var prev = run; levelIndex++;
            StartLevel(prev, prev.runCores);
            yield return new WaitForSecondsRealtime(0.12f);
            for (float t = 0; t < 0.55f; t += Time.unscaledDeltaTime) { ui.SetFade(1 - t / 0.55f); yield return null; }
            ui.SetFade(0);
        }

        /// <summary>Spend 20 cores on a random permanent perk that is not maxed yet.</summary>
        public void OpenChest()
        {
            if (Save.Data.cores < Tuning.ChestCost) return;
            var avail = new System.Collections.Generic.List<PerkDef>();
            foreach (var p in Perks.Pool) if (Save.Perk(p.id) < p.max) avail.Add(p);
            if (avail.Count == 0) return;
            Save.Data.cores -= Tuning.ChestCost;
            var pick = avail[Random.Range(0, avail.Count)];
            Save.SetPerk(pick.id, Save.Perk(pick.id) + 1);
            Save.Write();
            Sfx.Play("chest");
            LastChest = pick.id;
            ui.ChestResult("◆ UNLOCKED: " + pick.name + " — " + pick.desc(Save.Perk(pick.id)));
            ui.RefreshHub();
        }
        public string LastChest;

        public void ToggleGod() { Run.GodMode = !Run.GodMode; ui.RefreshHub(); }

        // ======================= settings =======================
        void ApplyAudioSettings()
        {
            music.Vol = Save.Data.musicVol; music.Muted = Save.Data.muted;
            Sfx.Volume = Save.Data.sfxVol; Sfx.Muted = Save.Data.muted;
        }
        public void SetMusicVol(float v) { Save.Data.musicVol = v; ApplyAudioSettings(); }
        public void SetSfxVol(float v) { Save.Data.sfxVol = v; ApplyAudioSettings(); }
        public void ToggleMute() { Save.Data.muted = !Save.Data.muted; ApplyAudioSettings(); ui.RefreshSettings(); }
        public void ToggleFullscreen()
        {
            if (Screen.fullScreen) Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            StartCoroutine(RefreshSettingsSoon());
        }
        IEnumerator RefreshSettingsSoon() { yield return null; yield return null; ui.RefreshSettings(); }

        // ======================= frame =======================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (GameInput.ScreenshotPressed()) TakeScreenshot();

            if (run != null)
            {
                run.clock += Time.deltaTime;
                float aspect = cam.aspect;
                run.H = Tuning.ViewH; run.W = Tuning.ViewH * aspect;
            }

            switch (state)
            {
                case State.Play:
                    if (GameInput.PausePressed()) { Pause(); break; }
                    if (GameInput.DashPressed()) run.TryDash();
                    run.Update(dt);
                    break;
                case State.Pause:
                    if (GameInput.PausePressed()) { if (ui.SettingsOpen) ui.CloseSettings(); else Resume(); }
                    break;
                case State.LevelUp:
                    var k = Keyboard.current;
                    if (k != null && !GameInput.BotActive)
                    {
                        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) PickCard(0);
                        else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) PickCard(1);
                        else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) PickCard(2);
                        else if (k.rKey.wasPressedThisFrame) Reroll();
                    }
                    break;
                case State.Hub:
                    if (ui.SettingsOpen && GameInput.PausePressed()) ui.CloseSettings();
                    else if (ui.CodexOpen)
                    {
                        if (GameInput.PausePressed()) ui.CloseCodex();
                        else ui.ScrollCodex(GameInput.Move.y * Time.unscaledDeltaTime * 900); // arrows / stick scroll the list
                    }
                    break;
            }
        }

        void LateUpdate()
        {
            if (run != null && state != State.Hub)
            {
                // camera follows with shake (game space y is down, Unity y is up)
                float sx = (Random.value - 0.5f) * run.shake, sy = (Random.value - 0.5f) * run.shake;
                if (state != State.Play) { sx = sy = 0; }
                cam.transform.position = new Vector3(run.camX + run.W / 2 + sx, -(run.camY + run.H / 2) + sy, -10);
                cam.backgroundColor = run.LV.floor;
                run.Draw(neon);
                ui.UpdateHud(run, cam, Time.unscaledDeltaTime);
            }
            else
            {
                cam.backgroundColor = Pal.Bg;
                hubClock += Time.unscaledDeltaTime;
                neon.Begin(); neon.End();
            }
        }

        void TakeScreenshot()
        {
            string dir = Path.Combine(Application.persistentDataPath, "Screenshots");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "neonbreach_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("Screenshot: " + file);
        }
    }
}
