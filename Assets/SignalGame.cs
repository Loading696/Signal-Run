using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame : MonoBehaviour
    {
        private enum ScreenMode { Briefing, Introduction, Running, Paused }
        private const string ScannerBestKey = "signal-run.best-time-course-1.3";
        private const string MinesBestKey = "signal-run.best-time-landing-mines";
        private string BestTimeKey => BestTimeKeyFor(levelIndex);
        private static string BestTimeKeyFor(int index) => index switch
        {
            0 => ScannerBestKey,
            1 => MinesBestKey,
            2 => "signal-run.best-time-pulse",
            3 => "signal-run.best-time-relay",
            4 => "signal-run.best-time-survival-60",
            Course.ConveyorIndex => "signal-run.best-time-conveyor-lab",
            5 => "signal-run.best-time-core",
            _ => $"signal-run.best-time-foundry-21-{index}"
        };
        private bool HasNextLevel => levelIndex < Course.Count - 1;
        private int GhostCourseId => GhostCourseIdFor(levelIndex);
        private static int GhostCourseIdFor(int index) => index == Course.SurvivalIndex ? 105 :
            index == Course.ConveyorIndex ? 7 : Course.IsFoundry(index) ? 200 + index : index + 1;
        private const string GhostVisibleKey = "signal-run.ghost-visible";
        private const string MutedKey = "signal-run.muted";
        private const int Width = 320;
        private const int Height = 180;
        private static readonly Color32 Ink = new Color32(9, 15, 26, 255);
        private static readonly Color32 Teal = new Color32(97, 240, 218, 255);
        private static readonly Color32 Pink = new Color32(255, 91, 128, 255);
        private static readonly Color32 Gold = new Color32(255, 204, 123, 255);
        private readonly Color32[] pixels = new Color32[Width * Height];
        private Texture2D texture;
        private LevelRun run;
        private int levelIndex;
        [SerializeField] private SurvivalLayout survivalLayout;
        [SerializeField] private CourseLayout courseLayout;
        [SerializeField] private SignalSoundBank soundBank;
        private CourseDefinition authoredCourse;
        private static bool openMenuOnLoad;
        private static bool carryVelocityPredictor;
        private static bool carryPredictionTrace;
        private readonly IMovementPredictor velocityPredictor = new VelocityPredictor();
        private readonly IMovementPredictor simulationPredictor = new SimulationPredictor();
        private IMovementPredictor selectedPredictor;
        private BenchmarkResult[] benchmark;
        private bool showPrediction;
        private bool showBenchmark;
        private ScreenMode mode;
        private SignalAudio audio;
        private float bestTime;
        private GhostStore ghostStore;
        private GhostReplay ghost;
        private GhostRecorder ghostRecorder;
        private bool ghostVisible;
        private bool newRecord;
        private float respawnMarkerUntil;
        private const float RespawnMarkerDuration = 0.24f;
        private float accumulator;
        private bool queuedJump;
        private bool queuedActivate;
        private float cameraX;
        private int scroll;
        private GUIStyle label;
        private GUIStyle heading;
        private GUIStyle right;
        private GUIStyle center;

        private void Awake()
        {
            InitializeDisplay();
            if (!survivalLayout && !courseLayout)
            {
                openMenuOnLoad = true;
                enabled = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(Course.SceneName(0));
                return;
            }

            authoredCourse = survivalLayout ? survivalLayout.ReadCourse() : courseLayout.ReadCourse();
            levelIndex = authoredCourse.Index;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            ghostStore = new GhostStore(System.IO.Path.Combine(Application.persistentDataPath, "Ghosts"));
            ghostVisible = PlayerPrefs.GetInt(GhostVisibleKey, 1) != 0;
            audio = new SignalAudio(gameObject, soundBank)
            {
                Muted = PlayerPrefs.GetInt(MutedKey) == 1,
                MusicGain = PlayerPrefs.GetFloat(MusicGainKey, 1),
                EffectsGain = PlayerPrefs.GetFloat(EffectsGainKey, 1)
            };
            selectedPredictor = carryVelocityPredictor ? velocityPredictor : simulationPredictor;
            showPrediction = carryPredictionTrace;
            carryVelocityPredictor = false;
            carryPredictionTrace = false;
            benchmark = PredictionBenchmark.Run(velocityPredictor, simulationPredictor);
            bool showMenu = openMenuOnLoad;
            openMenuOnLoad = false;
            Restart(showMenu ? ScreenMode.Briefing : ScreenMode.Introduction);
        }

        private void Restart(ScreenMode nextMode)
        {
            if (levelIndex != authoredCourse.Index)
            {
                carryVelocityPredictor = selectedPredictor == velocityPredictor;
                carryPredictionTrace = showPrediction;
                UnityEngine.SceneManagement.SceneManager.LoadScene(Course.SceneName(levelIndex));
                return;
            }

            bestTime = PlayerPrefs.GetFloat(BestTimeKey);
            run = new LevelRun(selectedPredictor, authoredCourse);
            ghost = ghostStore.Load(GhostCourseId);
            ghostRecorder = new GhostRecorder(run);
            mode = nextMode;
            developerMenu = false;
            settingsPage = SettingsPage.Closed;
            creditsOpen = false;
            bossIntroStartedAt = bossOutroStartedAt = -1;
            usedDeveloperTools = false;
            introductionStartedAt = Time.unscaledTime;
            if (mode == ScreenMode.Briefing)
                PrepareMenu();
            accumulator = 0;
            cameraX = 0;
            chaseCameraAnchor = 117;
            displayedObjective = null;
            scroll = 0;
            queuedJump = queuedActivate = false;
            newRecord = false;
            respawnMarkerUntil = RespawnMarkerDuration;
            fatalArea = null;
            shieldFlashUntil = 0;
            landingEffectUntil = 0;
            strideDistance = 0;
            audio.Stop();
            audio.SelectMusic(mode == ScreenMode.Briefing, run.Boss != null || run.Dispatcher != null, Course.IsFoundry(levelIndex));
            audio.DuckMusic(false);
            Paint();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && run != null && !showBenchmark && mode == ScreenMode.Running && !run.Finished)
                SetPaused(true);
        }

        private void SetPaused(bool paused)
        {
            mode = paused ? ScreenMode.Paused : ScreenMode.Running;
            accumulator = 0;
            queuedJump = queuedActivate = false;
            audio.DuckMusic(paused);
            if (paused)
            {
                modalOpenedAt = Time.unscaledTime;
                audio.Stop();
            }
            else
                ResumeWarning();
            Paint();
        }

        private void Update()
        {
            bool isEscape = Input.GetKeyDown(KeyCode.Escape);
            bool isEnter = Input.GetKeyDown(KeyCode.Return);
            if (UpdateCredits(isEscape || isEnter) || UpdateBossShot(isEscape || isEnter))
                return;
            if (UpdateDeveloperMenu())
                return;
            UpdateVolumeSliders();
            if (UpdateSettings(isEscape))
                return;
            if (Input.GetKeyDown(KeyCode.F11))
                ToggleDisplay();

            if (Input.GetKeyDown(KeyCode.M))
                ToggleMute();

            if (Input.GetKeyDown(KeyCode.G))
            {
                ghostVisible = !ghostVisible;
                PlayerPrefs.SetInt(GhostVisibleKey, ghostVisible ? 1 : 0);
                PlayerPrefs.Save();
                Paint();
            }

            bool enter = Input.GetKeyDown(KeyCode.Return);
            bool escape = Input.GetKeyDown(KeyCode.Escape);

            if (Input.GetKeyDown(KeyCode.F1))
            {
                showPrediction = !showPrediction;
                Paint();
            }

            if (Input.GetKeyDown(KeyCode.F2))
            {
                selectedPredictor = selectedPredictor == simulationPredictor ? velocityPredictor : simulationPredictor;
                run.Trap.Predictor = selectedPredictor;
                showPrediction = true;
                Paint();
            }

            if (Input.GetKeyDown(KeyCode.F3) || (showBenchmark && escape))
            {
                showBenchmark = !showBenchmark;
                accumulator = 0;
                queuedJump = queuedActivate = false;
                if (showBenchmark)
                    audio.Stop();
                else
                    ResumeWarning();
                Paint();
                return;
            }

            if (showBenchmark)
                return;
            if (mode == ScreenMode.Briefing)
            {
                UpdateLevelMenu(enter, escape);
                return;
            }

            if (mode == ScreenMode.Introduction)
            {
                UpdateIntroduction(enter, escape);
                return;
            }

            if (mode == ScreenMode.Paused || run.Finished)
            {
                ModalAction click = Input.GetMouseButtonDown(0) ? ModalHover() : ModalAction.None;
                if (click == ModalAction.Menu || (run.Finished ? escape : Input.GetKeyDown(KeyCode.Q)))
                    Restart(ScreenMode.Briefing);
                else if (ShowChapterVictory && run.Dispatcher != null && (click == ModalAction.Primary || enter))
                    OpenCredits();
                else if (click == ModalAction.Retry || Input.GetKeyDown(KeyCode.R) || (run.Finished && enter))
                    Restart(ScreenMode.Running);
                else if (run.Finished && HasNextLevel &&
                    (click == ModalAction.Primary || Input.GetKeyDown(KeyCode.N)))
                {
                    levelIndex++;
                    Restart(ScreenMode.Introduction);
                }
                else if (!run.Finished && (click == ModalAction.Primary || enter || escape))
                    SetPaused(false);
                else
                    Paint();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart(ScreenMode.Running);
                return;
            }

            if (escape)
            {
                SetPaused(true);
                return;
            }

            int direction = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0) -
                (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
            queuedJump |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.UpArrow);
            bool holdJump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) ||
                Input.GetKey(KeyCode.UpArrow);
            accumulator += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            queuedActivate |= Input.GetKeyDown(KeyCode.E);
            bool drop = (run.Survival != null || run.Level.Factory != null) && (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S));
            while (accumulator >= RunnerMotor.StepTime && !run.Finished)
            {
                StepRun(new Control(direction, queuedJump, holdJump, drop && queuedJump, queuedActivate));
                queuedJump = false;
                queuedActivate = false;
                accumulator -= RunnerMotor.StepTime;
            }
            float target = Mathf.Clamp(run.Runner.Position.x - UpdateCameraAnchor(), 0, run.Level.Width - Width);
            if (Mathf.Abs(target - cameraX) > 160)
                cameraX = target;
            cameraX = Mathf.MoveTowards(cameraX, target, 240 * Time.unscaledDeltaTime);
            scroll = Mathf.RoundToInt(cameraX);
            Paint();
        }

        private static int MenuChoice()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 3;
            if (Input.GetKeyDown(KeyCode.Alpha5)) return 4;
            if (Input.GetKeyDown(KeyCode.Alpha6)) return 5;
            if (Input.GetKeyDown(KeyCode.Alpha7)) return Course.ChapterSize;
            return -1;
        }

        private void ResumeWarning()
        {
            if (mode != ScreenMode.Running || showBenchmark || run.Finished || run.RespawnDelay > 0)
                return;
            if (run.Boss is BossEncounter boss)
            {
                if (boss.Phase == TrapPhase.Warning)
                    audio.Warn(boss.ShotKind, boss.WarningDuration, boss.ChargeRemaining);
                return;
            }
            if (run.Survival?.Escaping == true)
                return;

            var trap = run.Trap;
            if (trap.Phase == TrapPhase.Warning)
                audio.Warn(trap.LockedKind, trap.WarningDuration, trap.Remaining);
        }

        private int DroneDashMask()
        {
            if (run.Survival == null)
                return 0;
            int mask = 0;
            int bit = 1;
            foreach (ArenaDrone drone in run.Survival.Drones)
            {
                if (drone.Phase == TrapPhase.Active)
                    mask |= bit;
                bit <<= 1;
            }
            return mask;
        }

        private void StepRun(Control control)
        {
            TrapPhase previousPhase = run.Trap.Phase;
            var dispatcher = run.Dispatcher;
            TrapPhase previousChase = dispatcher?.Phase ?? TrapPhase.Scanning;
            int previousCells = dispatcher == null ? 0 : dispatcher.Carried + dispatcher.Inserted;
            bool pressArmed = dispatcher?.PressArmed == true;
            BossEncounter boss = run.Boss;
            TrapPhase previousBossPhase = boss?.Phase ?? TrapPhase.Scanning;
            int previousRelays = boss?.RemainingRelays ?? 0;
            int previousDashes = DroneDashMask();
            int previousShot = boss?.ShotId ?? 0;
            bool wasExposed = boss?.Exposed == true;
            bool escaping = run.Survival?.Escaping == true;
            int previousWave = run.Survival?.Wave ?? 0;
            int deaths = run.Deaths;
            bool respawning = run.RespawnDelay > 0;
            Checkpoint previousCheckpoint = run.LatestCheckpoint;
            float previousVerticalSpeed = run.Runner.Velocity.y;
            bool wasGrounded = run.Runner.Grounded;
            int previousWorldTick = run.WorldTick;
            run.Step(control);
            PlayFactoryCues(previousWorldTick);
            if (dispatcher != null)
            {
                if (previousChase != dispatcher.Phase && dispatcher.Phase == TrapPhase.Warning)
                    audio.MachineCue(MachineKind.Field, TrapPhase.Warning);
                if (previousChase != dispatcher.Phase && dispatcher.Phase == TrapPhase.Active)
                    audio.Release(TrapKind.Beam, false);
                if (dispatcher.Carried + dispatcher.Inserted > previousCells || (!pressArmed && dispatcher.PressArmed))
                    audio.Checkpoint();
            }
            if (run.Deaths == deaths && (DroneDashMask() & ~previousDashes) != 0)
                audio.DroneDash();
            if (boss != null && boss.RemainingRelays < previousRelays)
                audio.RelayBreak();
            if (!wasGrounded && run.Runner.Grounded && run.Deaths == deaths && !respawning)
                landingEffectUntil = run.Elapsed + 0.18f;
            if (run.RespawnDelay > 0 || !run.Runner.Grounded || Mathf.Abs(run.Runner.Velocity.x) <= 20)
                strideDistance = 0;
            else
                strideDistance = Mathf.Repeat(strideDistance + Mathf.Abs(run.Runner.Velocity.x) * RunnerMotor.StepTime, 32);
            ghostRecorder.Step(run);
            if (!wasExposed && boss?.Exposed == true)
                shieldFlashUntil = run.Elapsed + 0.85f;

            if (respawning && run.RespawnDelay <= 0)
                respawnMarkerUntil = run.Elapsed + RespawnMarkerDuration;

            if (run.Deaths > deaths)
            {
                CaptureFatalArea();
                audio.StopWarning();
                audio.Hit();
            }
            else if (!respawning && run.Runner.Velocity.y < 0 && run.Runner.Velocity.y < previousVerticalSpeed - 100)
                audio.Jump();

            if (!escaping && run.Survival?.Escaping == true)
            {
                gateOpenedAt = run.Elapsed;
                audio.StopWarning();
            }
            if (boss != null)
            {
                if (boss.ShotId != previousShot)
                    ResumeWarning();
                if (boss.Phase == TrapPhase.Active && previousBossPhase != TrapPhase.Active)
                {
                    hazardActivatedAt = run.Elapsed;
                    audio.Release(boss.ShotKind, false);
                }
            }
            else if (previousPhase != run.Trap.Phase)
            {
                if (run.Trap.Phase == TrapPhase.Warning)
                    ResumeWarning();
                if (run.Trap.Phase == TrapPhase.Active)
                {
                    hazardActivatedAt = run.Elapsed;
                    audio.Release(run.Trap.LockedKind, run.Trap.PracticeShot);
                }
            }

            if (run.RespawnDelay <= 0 && run.Survival?.Escaping != true &&
                (boss?.Phase ?? run.Trap.Phase) == TrapPhase.Warning)
                audio.AdvanceWarning(boss?.ChargeRemaining ?? run.Trap.Remaining);

            if (run.LatestCheckpoint != previousCheckpoint || run.Survival?.Wave > previousWave)
                audio.Checkpoint();

            if (!run.Finished)
                return;

            audio.StopWarning();
            modalOpenedAt = Time.unscaledTime;
            audio.DuckMusic(true);
            BeginBossOutro();
            audio.Finish();
            if (!usedDeveloperTools)
            {
                ghostStore.SaveBest(ghostRecorder.Complete(GhostCourseId, run));
                SaveResults();
            }
        }

        private void SaveResults()
        {
            newRecord = bestTime <= 0 || run.Elapsed < bestTime;
            if (newRecord)
            {
                bestTime = run.Elapsed;
                PlayerPrefs.SetFloat(BestTimeKey, bestTime);
            }

            if (newRecord)
                PlayerPrefs.Save();
        }

        private void Paint()
        {
            if (creditsOpen)
            {
                PaintCredits();
                UploadFrame();
                return;
            }
            if (mode == ScreenMode.Briefing && !showBenchmark)
            {
                PaintMenu();
                if (controlsOpen)
                    PaintControlsPanel();
                if (developerMenu)
                    PaintDeveloperMenu();
                UploadFrame();
                return;
            }

            PaintEnvironment();

            PaintLowerScenery();
            if (levelIndex == 0)
            {
                PaintRouteSign(run.Level.UpperSign, 1);
                PaintRouteSign(run.Level.StairSign, -1);
            }

            if (run.Boss != null)
                PaintCoreCables(run.Boss);

            foreach (Rect platform in run.Level.Platforms)
                Platform(platform);

            if (run.Level.Factory != null)
                PaintFactory(run.Level.Factory);
            if (run.Level.Conveyor != null)
                PaintConveyorRoom(run.Level.Conveyor);

            foreach (Checkpoint checkpoint in run.Checkpoints)
                PaintCheckpoint(checkpoint);

            if (run.Survival is SurvivalArena arena)
                PaintArena(arena);
            else if (run.Dispatcher is DispatcherChase dispatcher)
                PaintDispatcher(dispatcher);
            else if (run.Boss is BossEncounter boss)
                PaintBoss(boss);
            else
                PaintExit(run.Exit);

            PaintGhost();
            if (run.RespawnDelay <= 0 && run.Boss == null && run.Dispatcher == null && run.Survival?.Escaping != true)
                PaintTrap();
            PaintFatalArea();
            PaintRunner();
            if (showPrediction && run.Trap.LockedPredictor != null)
                PaintPrediction();

            if (BossShotActive)
            {
                PaintBossShotBars();
                UploadFrame();
                return;
            }

            if (ShowChapterVictory)
            {
                PaintChapterVictory();
                if (developerMenu)
                    PaintDeveloperMenu();
                UploadFrame();
                return;
            }

            if (mode == ScreenMode.Running && !showBenchmark && !run.Finished)
            {
                if (showPrediction && run.Boss == null && run.Dispatcher == null && run.Survival == null)
                    PaintPredictionCard();
                else
                    PaintCourseGuidance();
            }

            if (run.Survival is SurvivalArena survivalHud)
                PaintSurvivalHud(survivalHud);
            else
                PaintLevelHud();

            if (showBenchmark)
            {
                Box(12, 31, 296, 130, Teal);
                Box(13, 32, 294, 128, Ink);
                Box(22, 68, 276, 1, new Color32(46, 70, 89, 255));
                for (int i = 0; i < benchmark.Length; i += 2)
                    Box(22, 71 + i * 14, 276, 14, new Color32(23, 38, 53, 255));
            }
            else if (mode == ScreenMode.Introduction)
                PaintIntroduction();
            else if (run.Finished || mode == ScreenMode.Paused)
                PaintGameModal();

            if (controlsOpen)
                PaintControlsPanel();
            if (developerMenu)
                PaintDeveloperMenu();
            UploadFrame();
        }

        private void UploadFrame()
        {
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private void PaintArena(SurvivalArena arena)
        {
            int flag = Mathf.RoundToInt(arena.CheckpointSpawn.x) - scroll;
            DrawCheckpointBeacon(flag, Mathf.RoundToInt(arena.CheckpointSpawn.y), true);
            foreach (Rect gate in arena.Gates)
                PaintSurvivalGate(gate, arena.Escaping && gate == arena.Exit);

            foreach (ArenaDrone drone in arena.Drones)
            {
                var body = drone.Body;
                int x = Mathf.RoundToInt(body.x) - scroll;
                int y = Mathf.RoundToInt(body.y);
                if (drone.Phase == TrapPhase.Warning)
                {
                    Vector2 from = drone.Position - new Vector2(scroll, 0);
                    Vector2 to = drone.Target - new Vector2(scroll, 0);
                    Vector2 heading = (to - from).normalized;
                    float length = Vector2.Distance(from, to);
                    for (int step = Wrap(Mathf.FloorToInt(run.Elapsed * 35), 6); step < length; step += 6)
                    {
                        Vector2 mark = from + heading * step;
                        Box(Mathf.RoundToInt(mark.x), Mathf.RoundToInt(mark.y), 2, 2, Gold);
                    }

                    Vector2 wing = new Vector2(-heading.y, heading.x);
                    for (int step = 0; step < 6; step++)
                    {
                        Vector2 tip = to - heading * step;
                        Vector2 left = tip + wing * (step * 0.5f);
                        Vector2 right = tip - wing * (step * 0.5f);
                        Box(Mathf.RoundToInt(left.x), Mathf.RoundToInt(left.y), 2, 2, Gold);
                        Box(Mathf.RoundToInt(right.x), Mathf.RoundToInt(right.y), 2, 2, Gold);
                    }
                }
                DrawDroneSprite(drone, x, y);
            }
        }

        private void PaintBoss(BossEncounter boss)
        {
            for (int i = 0; i < boss.RelayCount; i++)
            {
                Rect relay = boss.Relay(i);
                int x = Mathf.RoundToInt(relay.x) - scroll;
                int y = Mathf.RoundToInt(relay.y);
                bool online = boss.RelayOnline(i);
                bool targeted = online && boss.Phase == TrapPhase.Warning && !boss.CounterAttack &&
                    i == 3 - boss.RemainingRelays && boss.Beam.Overlaps(relay);
                PaintRelay(x, y, i, online, online && boss.RelayPrimed(i), targeted);
            }

            if (boss.PickupReady || boss.PickupIncoming)
            {
                int x = Mathf.RoundToInt(boss.Pickup.center.x) - scroll;
                int y = Mathf.RoundToInt(boss.Pickup.y);
                if (boss.PickupIncoming)
                {
                    int pulse = Mathf.RoundToInt(Mathf.PingPong(run.Elapsed * 13, 5));
                    Color32 beacon = Color32.Lerp(Structural[5], Gold, 0.65f);
                    Box(x - 7, y + 11, 15, 1, beacon);
                    Box(x, y - 10 - pulse, 2, 17 + pulse, beacon);
                    Box(x - 3, y - 9 - pulse, 8, 1, beacon);
                }
                else
                {
                    int hover = Mathf.RoundToInt(Mathf.PingPong(run.Elapsed * 6, 3));
                    Disc(x, y + 1 - hover, 8, new Color32(92, 63, 66, 255));
                    for (int i = 0; i < 2; i++)
                    {
                        Box(x - 1, y - 3 - hover + 5 * i, 3, 2, Gold);
                        Box(x - 4, y - 1 - hover + 5 * i, 9, 2, Gold);
                    }
                }
            }

            if (run.RespawnDelay <= 0 && !run.Finished && boss.Phase != TrapPhase.Scanning)
                PaintBossBeam(boss);

            Color32 shell = boss.Defeated ? Steel :
                boss.Phase == TrapPhase.Warning && boss.AimingAtBoss ? Gold : Pink;
            if (!BossFallingApart || BossOutroProgress < 0.26f)
                PaintCoreBody(boss, shell);
            if (BossFallingApart)
                DrawBossFragments(Mathf.RoundToInt(boss.Core.center.x) - scroll, Mathf.RoundToInt(boss.Core.center.y), false);
        }

        private void PaintBossBeam(BossEncounter boss)
        {
            Rect beam = boss.Beam;
            Color32 color = boss.AimingAtBoss ? Gold : boss.ShotKind == TrapKind.Pulse ? Blue : Pink;
            float charge = 1 - boss.ChargeRemaining / boss.WarningDuration;
            if (boss.ShotKind == TrapKind.Mine)
                PaintMine(beam, boss.Phase == TrapPhase.Warning, charge, 0.17f);
            else
                DrawEnergyHazard(beam, boss.ShotKind, boss.Phase == TrapPhase.Warning, charge, color);
            if (boss.ShotKind == TrapKind.Pulse)
            {
                int x = Mathf.RoundToInt(boss.EmitterX) - scroll;
                int y = Mathf.RoundToInt(beam.center.y);
                Box(x - 5, y - 6, 11, 12, Ink);
                Box(x - 3, y - 5, 7, 10, Steel);
                Box(x - 2, y - 2, 5, 4, color);
            }
        }

        private void PaintExit(Rect exit)
        {
            int x = Mathf.RoundToInt(exit.xMin) - scroll;
            int y = Mathf.RoundToInt(exit.yMin);
            int width = Mathf.RoundToInt(exit.width);
            int height = Mathf.RoundToInt(exit.height);
            const int frame = 3;

            Box(x, y, width, height, Ink);
            Box(x, y, width, frame, Teal);
            Box(x, y, frame, height, Teal);
            Box(x + width - frame, y, frame, height, Teal);
            Box(x + 2 * frame, y + 2 * frame, width - 4 * frame, height - 2 * frame,
                new Color32(30, 95, 98, 255));
            int tick = Mathf.FloorToInt(run.Elapsed * 24);
            int interior = Mathf.Max(1, height - 8);
            for (int line = 0; line < interior; line++)
                if (Wrap(line + tick, 8) == 0)
                    Box(x + frame + 1, y + 6 + line, width - 2 * frame - 2, 1, Steel);
            int arrow = x + width / 2;
            int centerY = y + height / 2 + 1;
            for (int i = 0; i < 4; i++)
            {
                Box(arrow - 2 + i, centerY - 3 + i, 1, 1, White);
                Box(arrow - 2 + i, centerY + 3 - i, 1, 1, White);
            }
        }

        private void PaintRouteSign(Vector2 marker, int direction)
        {
            int x = Mathf.RoundToInt(marker.x) - scroll;
            int y = Mathf.RoundToInt(marker.y);
            Box(x - 8, y - 6, 17, 13, Steel);
            Box(x - 7, y - 5, 15, 11, Ink);
            for (int i = 0; i < 2; i++)
            {
                int tip = x + direction * (i * 5);
                Line(tip - direction * 3, y + 3, tip, y - 3, Teal);
                Box(tip - (direction > 0 ? 3 : 0), y - 3, 4, 1, Teal);
                Box(tip, y - 3, 1, 4, Teal);
            }
        }

        private void PaintCheckpoint(Checkpoint checkpoint)
        {
            int x = Mathf.RoundToInt(checkpoint.Spawn.x) - scroll;
            int y = Mathf.RoundToInt(checkpoint.Spawn.y);
            DrawCheckpointBeacon(x, y, checkpoint.Reached);
        }

        private void Platform(Rect rect)
        {
            int x = (int)rect.x - scroll;
            int y = (int)rect.y;
            int width = (int)rect.width;
            int height = (int)rect.height;
            if (run.Survival != null)
            {
                PaintFloorFoundation(x, y, width, height);
                PaintSurvivalPlatform(x, y, width, height);
                return;
            }

            PaintFloorFoundation(x, y, width, height);
            PaintThemedPlatform(x, y, width, height, EnvironmentAccent(rect.xMin));
        }

        private void PaintTrap()
        {
            if (run.Trap.Phase == TrapPhase.Scanning)
                return;
            if (run.Trap.LockedKind == TrapKind.Mine)
            {
                PaintMine(run.Trap.TargetArea, run.Trap.Phase == TrapPhase.Warning,
                    1 - run.Trap.Remaining / run.Trap.WarningDuration, 0.27f);
                return;
            }

            Color32 accent = run.Trap.PracticeShot ? Teal : run.Trap.LockedKind == TrapKind.Pulse ? Blue : Pink;
            DrawEnergyHazard(run.Trap.TargetArea, run.Trap.LockedKind, run.Trap.Phase == TrapPhase.Warning,
                1 - run.Trap.Remaining / run.Trap.WarningDuration, accent);
        }

        private void PaintMine(Rect area, bool warning, float progress, float activeTime)
        {
            int x = Mathf.RoundToInt(area.xMin) - scroll;
            int y = Mathf.RoundToInt(area.yMin);
            int width = Mathf.RoundToInt(area.width);
            int height = Mathf.RoundToInt(area.height);
            int floor = y + height - 2;
            if (warning)
            {
                bool tickFlash = false;
                float spacing = (float)(width - 4) / Mathf.Max(1, soundBank.mineWarnings.Length);
                for (int tick = 0; tick < soundBank.mineWarnings.Length; tick++)
                {
                    float sinceTick = progress - soundBank.mineWarnings[tick].time;
                    tickFlash |= sinceTick >= 0 && sinceTick < 0.1f;
                    Color32 pip = sinceTick >= 0 ? new Color32(100, 79, 68, 255) : Gold;
                    Box(x + 2 + Mathf.RoundToInt(tick * spacing), y - 4, Mathf.Max(1, Mathf.FloorToInt(spacing) - 1), 2, pip);
                }

                Color32 border = tickFlash ? new Color32(255, 242, 197, 255) : Gold;
                for (int offset = 0; offset < width; offset += 4)
                {
                    Box(x + offset, y, 2, 1, border);
                    Box(x + offset, y + height - 1, 2, 1, border);
                }
                Box(x, y, 1, height, border);
                Box(x + width - 1, y, 1, height, border);
                int centerX = x + width / 2;
                Box(centerX - 6, floor - 3, 13, 5, Ink);
                Box(centerX - 4, floor - 5, 9, 3, Steel);
                Box(centerX - 2, floor - 5, 5, 2, tickFlash ? White : border);
                Box(centerX - 4, floor, 2, 1, Gold);
                Box(centerX + 3, floor, 2, 1, Gold);
                return;
            }

            DrawMineBurst(x + width / 2, floor, width,
                Mathf.Clamp01((run.Elapsed - hazardActivatedAt) / activeTime));
        }

        private void PaintPrediction()
        {
            var trail = run.Trap.Trail;
            for (int i = 3; i < trail.Count; i += 4)
            {
                var point = trail[i];
                Box(Mathf.RoundToInt(point.x) - scroll - 1, Mathf.RoundToInt(point.y) - 8, 2, 2, Teal);
            }

            if (run.Trap.PositionAtFire.HasValue)
            {
                var actual = run.Trap.PositionAtFire.Value;
                int x = Mathf.RoundToInt(actual.x) - scroll;
                int y = Mathf.RoundToInt(actual.y) - 7;
                Box(x - 4, y, 9, 1, Gold);
                Box(x, y - 4, 1, 9, Gold);
            }
        }

        private void PaintGhost()
        {
            if (!ghostVisible || ghost == null || mode == ScreenMode.Briefing || run.Finished ||
                !ghost.TrySample(run.Elapsed, out GhostFrame pose))
                return;

            int x = Mathf.RoundToInt(pose.x) - scroll;
            int y = Mathf.RoundToInt(pose.y);
            int stride = 0;
            float verticalSpeed = 0;
            for (int i = 3; i >= 1; i--)
            {
                float interval = 0.04f * i;
                if (!ghost.TrySample(run.Elapsed - interval, out GhostFrame previous))
                    continue;
                Vector2 delta = pose.Position - previous.Position;
                if (delta.sqrMagnitude > 400 || delta.sqrMagnitude < 3)
                    continue;
                if (i == 1)
                {
                    verticalSpeed = delta.y / interval;
                    if (Mathf.Abs(delta.x) > 0.8f)
                        stride = 1 + Mathf.FloorToInt(run.Elapsed * 25) % 8;
                }
                else
                    BlendPixels(Mathf.RoundToInt(previous.x) - scroll, Mathf.RoundToInt(previous.y) - 7,
                        3, 1, Blue, i == 2 ? 0.48f : 0.25f);
            }
            DrawPlayerSprite(x, y, pose.facing, stride, Mathf.Abs(verticalSpeed) < 16,
                verticalSpeed, ghostOpacity: 0.62f);
        }

        private void PaintRunner()
        {
            int x = Mathf.RoundToInt(run.Runner.Position.x) - scroll;
            int y = Mathf.RoundToInt(run.Runner.Position.y);
            if (run.RespawnDelay > 0)
            {
                DrawDeathBurst(x, y - 8, 1 - run.RespawnDelay / LevelRun.RespawnDuration);
                return;
            }

            float materialize = Mathf.Clamp01((respawnMarkerUntil - run.Elapsed) / RespawnMarkerDuration);
            if (materialize > 0)
                DrawSpawnEffect(x, y, materialize);

            int stride = run.Runner.Grounded && Mathf.Abs(run.Runner.Velocity.x) > 20
                ? 1 + Mathf.FloorToInt(strideDistance / 4) : 0;
            float landing = Mathf.Clamp01((landingEffectUntil - run.Elapsed) / 0.18f);
            if (landing > 0 && run.Runner.Grounded)
            {
                int spread = Mathf.RoundToInt(Mathf.Lerp(15, 5, landing));
                Box(x - spread, y - 2, 3, 1, MutedText);
                Box(x + spread - 2, y - 2, 3, 1, MutedText);
            }
            DrawPlayerSprite(x, y, run.Facing, stride, run.Runner.Grounded, run.Runner.Velocity.y, landing, reveal: Mathf.Lerp(1, 0.2f, materialize));
        }

        private static int Wrap(int number, int modulus) => (number % modulus + modulus) % modulus;

        private void Box(int x, int y, int width, int height, Color32 color)
        {
            int rightEdge = Mathf.Min(x + width, Width);
            int bottom = Mathf.Min(y + height, Height);
            for (int row = Mathf.Max(0, y); row < bottom; row++)
            {
                int index = (Height - 1 - row) * Width;
                for (int column = Mathf.Max(0, x); column < rightEdge; column++)
                    pixels[index + column] = color;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || texture == null)
                return;

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 7, alignment = TextAnchor.MiddleLeft };
                heading = new GUIStyle(label) { fontSize = 9, fontStyle = FontStyle.Bold };
                right = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
                center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
                menuTitle = new GUIStyle(heading) { fontSize = 19 };
                menuLevelName = new GUIStyle(heading) { fontSize = 8, padding = new RectOffset(0, 0, 0, 0) };
                cardTitle = new GUIStyle(heading) { fontSize = 7 };
                timerStyle = new GUIStyle(center) { fontSize = 16, fontStyle = FontStyle.Bold };
                smallText = new GUIStyle(label) { fontSize = 7, padding = new RectOffset(0, 0, 0, 0) };
            }

            float scale = ScreenScale();
            Vector2 origin = ScreenOrigin(scale);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.DrawTexture(new Rect(0, 0, Width, Height), texture);
            if (creditsOpen)
            {
                DrawCredits();
                GUI.matrix = original;
                return;
            }
            if (mode == ScreenMode.Briefing && !showBenchmark)
            {
                if (controlsOpen)
                    DrawControlsPanel();
                else
                    DrawLevelMenu();
                if (developerMenu)
                    DrawDeveloperMenu();
                GUI.matrix = original;
                return;
            }

            if (BossShotActive)
            {
                DrawBossShotCaption();
                GUI.matrix = original;
                return;
            }

            if (controlsOpen)
            {
                DrawControlsPanel();
                GUI.matrix = original;
                return;
            }

            if (ShowChapterVictory)
            {
                DrawChapterVictory();
                if (developerMenu)
                    DrawDeveloperMenu();
                GUI.matrix = original;
                return;
            }

            if (run.Survival != null)
                DrawSurvivalHud(run.Survival);
            else
                DrawLevelHud();
            if (!showBenchmark && mode == ScreenMode.Running && !run.Finished)
            {
                if (showPrediction && run.Boss == null && run.Dispatcher == null && run.Survival == null)
                    DrawPredictionLabels();
                else
                    DrawCourseGuidance();
            }

            if (showBenchmark)
            {
                DrawBenchmark();
            }
            else if (mode == ScreenMode.Introduction)
                DrawIntroduction();
            else if (mode == ScreenMode.Paused || run.Finished)
                DrawGameModal();
            if (developerMenu)
                DrawDeveloperMenu();
            GUI.matrix = original;
        }

        private string TrapStatus()
        {
            var trap = run.Trap;
            if (trap.Phase == TrapPhase.Scanning)
                return "SCANNING";
            if (trap.PracticeShot)
                return "PRACTICE BEAM";

            bool warning = trap.Phase == TrapPhase.Warning;
            return trap.LockedKind switch
            {
                TrapKind.Mine => warning ? "MINE ARMED" : "DETONATING",
                TrapKind.Pulse => warning ? "PULSE CHARGING" : "PULSE",
                _ => warning ? "TARGET LOCKED" : "FIRING"
            };
        }

        private void PaintPredictionCard()
        {
            Box(9, 30, 240, 26, Steel);
            Box(10, 31, 238, 24, Ink);
            Box(9, 30, 2, 26, Teal);
        }

        private void DrawPredictionLabels()
        {
            var trap = run.Trap;
            string detail = trap.LockedPredictor == null ? "WAITING FOR LOCK" :
                trap.LockedKind switch
                {
                    TrapKind.Mine => $"{trap.LockedPredictor} {(trap.GroundMine ? "GROUND" : "LAND")} X {trap.TargetX:0} Y {trap.TargetArea.yMax - 2:0}",
                    TrapKind.Pulse => $"{trap.LockedPredictor} PULSE Y {trap.TargetArea.center.y:0}",
                    _ => $"{trap.LockedPredictor} LOCK X {trap.TargetX:0}"
                };
            if (trap.PositionAtFire is Vector2 actual)
            {
                string outcome = trap.PracticeShot ? "PRACTICE" : trap.HitAtFire ? "HIT" : "MISS";
                detail += trap.LockedKind switch
                {
                    TrapKind.Mine => $"    FIRE X {actual.x:0} Y {actual.y:0}    {outcome}",
                    TrapKind.Pulse => $"    BODY Y {actual.y - 7:0}    ERROR {Mathf.Abs(actual.y - 7 - trap.TargetArea.center.y):0.0} PX    {outcome}",
                    _ => $"    FIRE X {actual.x:0.0}    ERROR {Mathf.Abs(actual.x - trap.TargetX):0.0} PX    {outcome}"
                };
            }
            GUI.contentColor = Teal;
            GUI.Label(new Rect(15, 31, 227, 11), $"PREDICTION   {selectedPredictor.Name}", label);
            GUI.Label(new Rect(15, 42, 227, 11), detail, label);
            GUI.contentColor = Color.white;
        }

        private void DrawBenchmark()
        {
            GUI.Label(new Rect(22, 37, 276, 13), "PREDICTOR BENCHMARK", heading);
            GUI.Label(new Rect(22, 48, 276, 12), "SCANNER REPLAYS  /  HORIZONTAL ERROR AT FIRE (PX)", label);
            GUI.Label(new Rect(176, 58, 57, 11), "VELOCITY", right);
            GUI.Label(new Rect(236, 58, 59, 11), "SIMULATION", right);
            for (int i = 0; i < benchmark.Length; i++)
            {
                var row = benchmark[i];
                int y = 71 + i * 14;
                GUI.Label(new Rect(25, y, 145, 14), row.Name, label);
                GUI.Label(new Rect(176, y, 57, 14), $"{row.VelocityError:0.0}", right);
                GUI.contentColor = Teal;
                GUI.Label(new Rect(236, y, 59, 14), $"{row.SimulationError:0.0}", right);
                GUI.contentColor = Color.white;
            }


            GUI.Label(new Rect(22, 143, 276, 12), $"NEXT LOCK: {selectedPredictor.Name}    /    LOWER ERROR IS BETTER", label);
        }

        private void OnDestroy()
        {
            audio?.Dispose();
            if (texture != null)
                Destroy(texture);
        }
    }
}

































