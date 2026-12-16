using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SignalRun.Editor
{
    public static class BuildGame
    {
        private const string ScenePath = "Assets/SignalRun.unity";

        public static void Build()
        {
            bool replayStockMaps = Environment.GetEnvironmentVariable("SIGNAL_RUN_VERIFY_DEFAULT_ARENA") == "1";
            string[] paths = new[] { ScenePath }.Concat(Enumerable.Range(0, Course.Count + 1).Select(Course.ScenePath)).ToArray();
            authored = new CourseDefinition[Course.Count + 1];
            for (int index = 0; index < authored.Length; index++)
                authored[index] = ReadScene(index, replayStockMaps);

            if (replayStockMaps)
            {
                VerifySimulation();
                VerifyConveyor(authored[Course.ConveyorIndex]);
                FoundryChecks.Verify(authored);
                EncounterChecks.VerifyArena(authored[Course.SurvivalIndex]);
            }
            EditorBuildSettings.scenes = paths.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SignalIcon.png");
            Require(icon != null, "Signal Run needs its application icon.");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            PlayerSettings.productName = "Signal Run";
            PlayerSettings.companyName = "Signal Run";
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 540;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            AssetDatabase.SaveAssets();

            string executable = Environment.GetEnvironmentVariable("SIGNAL_RUN_BUILD_PATH");
            if (string.IsNullOrEmpty(executable))
                return;
            var report = BuildPipeline.BuildPlayer(paths, executable,
                BuildTarget.StandaloneWindows64, BuildOptions.StrictMode);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build failed: {report.summary.result}");
        }

        private static CourseDefinition[] authored;

        private static CourseDefinition ReadScene(int index, bool verifyEdit)
        {
            string path = Course.ScenePath(index);
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var player = roots.Select(item => item.GetComponent<SignalGame>()).Single(item => item != null);
                var bank = new SerializedObject(player).FindProperty("soundBank").objectReferenceValue as SignalSoundBank;
                Require(bank != null, $"{path} needs a Sound Bank assigned on Signal Run.");
                if (verifyEdit && index < Course.Count)
                {
                    Require(bank.ambience.Length > index && bank.ambience[index].clip != null,
                        $"{path} is missing its ambient loop.");
                    Require(bank.bootA.clip && bank.bootB.clip && bank.landing.clip,
                        $"{path} is missing a movement sound.");
                }
                CourseDefinition level;
                if (index == Course.SurvivalIndex)
                {
                    var layout = roots.Select(item => item.GetComponent<SurvivalLayout>()).Single(item => item != null);
                    level = layout.ReadCourse();
                }
                else
                {
                    var layout = roots.Select(item => item.GetComponent<CourseLayout>()).Single(item => item != null);
                    level = layout.ReadCourse();
                    if (verifyEdit && index == 0)
                        VerifyPlatformEdit(layout);
                }
                Require(level.Index == index, $"{path} has the wrong level index.");
                Debug.Log($"SCENE {level.Name}: {level.Platforms.Length} platform and wall markers loaded.");
                return level;
            }
            finally
            {
                if (!alreadyOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void VerifyConveyor(CourseDefinition level)
        {
            ConveyorRoom room = level.Conveyor;
            Require(room != null && room.Belt.width > 0 && room.Press.Overlaps(room.Belt) == false &&
                Mathf.Approximately(room.Press.yMax, room.Belt.yMin), "Conveyor lab markers must meet at the belt surface.");

            var actual = new RunnerState
            {
                Position = new Vector2(room.Belt.xMin + 25, room.Belt.yMin),
                Grounded = true,
                Conveyor = room,
                WorldTick = ConveyorRoom.HalfCycle - 18
            };
            var trail = new Vector2[TrapController.WarningSteps];
            new SimulationPredictor().Predict(actual, 0, level.Platforms, trail);
            float start = actual.Position.x;
            RunnerMotor.Step(ref actual, new Control(0, false), level.Platforms);
            Require(actual.Position.x > start && room.Reversing(actual.WorldTick), "A slowing belt must still carry the runner.");
            for (int step = 1; step < trail.Length; step++)
                RunnerMotor.Step(ref actual, new Control(0, false), level.Platforms);
            Require(actual.Position == trail[trail.Length - 1] && actual.Position.x < start,
                "The beam forecast must follow transport through the reversal.");
            Require(room.PressPhase(130) == TrapPhase.Warning && room.PressPhase(180) == TrapPhase.Active &&
                room.PressPhase(215) == TrapPhase.Scanning, "The press must warn, strike and retract in order.");
            Debug.Log("CONVEYOR CHECK: scene markers, carry, reversal forecast and press timing passed.");
        }

        private static void VerifyPlatformEdit(CourseLayout layout)
        {
            var editor = new SerializedObject(layout);
            var marker = (Transform)editor.FindProperty("platforms").GetArrayElementAtIndex(0).objectReferenceValue;
            Vector3 position = marker.localPosition;
            try
            {
                marker.localPosition += Vector3.down;
                CourseDefinition course = layout.ReadCourse();
                Rect platform = course.Platforms[0];
                var runner = new RunnerState { Position = new Vector2(platform.center.x, platform.yMin - 10) };
                for (int tick = 0; tick < 100 && !runner.Grounded; tick++)
                    RunnerMotor.Step(ref runner, new Control(0, false), course.Platforms);
                var trail = new Vector2[TrapController.WarningSteps];
                var sample = new RunnerState { Position = new Vector2(platform.center.x, platform.yMin - 10) };
                new SimulationPredictor().Predict(sample, 0, course.Platforms, trail);
                Require(platform.yMin == 163 && runner.Grounded && runner.Position.y == platform.yMin &&
                    trail[trail.Length - 1].y == platform.yMin,
                    "Moving a scene platform must change its simulation and prediction geometry.");
                Debug.Log("SCANNER AUTHORING: scene edit updated both collision and prediction.");
            }
            finally
            {
                marker.localPosition = position;
            }
        }

        private static void VerifySimulation()
        {
            var run = new LevelRun(level: authored[0]);
            for (int i = 0; i < 135; i++)
                run.Step(new Control(0, false));
            Require(run.Attempts == 1 && run.Trap.PracticeShot,
                "The first beam on the practice deck must be harmless.");
            Require(run.Elapsed == 1.125f, "The timer must count simulation steps without drift.");
            bool sawLiveBeam = false;
            for (int i = 0; i < 400; i++)
            {
                run.Step(new Control(0, false));
                if (run.Trap.Phase == TrapPhase.Warning && !run.Trap.PracticeShot)
                {
                    Require(!run.Trap.PracticePendingOrLive, "A live beam must not display the practice hint.");
                    sawLiveBeam = true;
                }
            }
            Require(sawLiveBeam, "Expected a live warning after the practice beam.");
            Require(run.Attempts > 1, "A stationary runner must be hit.");

            var trap = new TrapController(new SimulationPredictor(), authored[0]);
            var sample = new RunnerState { Position = new Vector2(30, 147), Grounded = true };
            trap.Reset();
            while (trap.Phase == TrapPhase.Scanning)
                trap.Step(sample, 1, authored[0].Platforms);
            float target = trap.TargetX;
            trap.Predictor = new VelocityPredictor();
            while (trap.Phase == TrapPhase.Warning)
                trap.Step(sample, -1, authored[0].Platforms);
            Require(target > sample.Position.x + 20 && target == trap.TargetX,
                "The lock must lead motion and stay fixed when the runner changes direction.");
            Require(trap.Hits(RunnerMotor.BodyAt(new Vector2(target, 147))) && !trap.Hits(sample.Bounds),
                "A locked target must be dangerous only within the marked column.");
            Require(trap.LockedPredictor == "SIMULATION" && trap.PositionAtFire == sample.Position,
                "Switching strategy must leave the current lock intact and record the actual position.");
            do
            {
                trap.Step(sample, 1, authored[0].Platforms);
            } while (trap.Phase != TrapPhase.Warning);
            Require(trap.LockedPredictor == "VELOCITY" && trap.TargetX == sample.Position.x &&
                !trap.PositionAtFire.HasValue, "The next lock must use the newly selected strategy.");

            var upperGhost = VerifyWinningRun(true, 37,
                new[] { 93, 194, 340, 446, 551, 656, 768, 859 }, new[] { 0, 67, 65, 59, 37, 40 });
            var lowerGhost = VerifyWinningRun(false, 0,
                new[] { 93, 194, 340, 446, 551, 656, 1021, 1062 }, new[] { 0, 42, 40, 44, 66, 58, 50 });
            VerifyGhosts(upperGhost, lowerGhost);
            VerifyMines();
            VerifyPulseAndRelay();
            VerifyVariableJump();
            VerifyRespawn();
            EncounterChecks.Run(authored[5]);
            var results = PredictionBenchmark.Run(new VelocityPredictor(), new SimulationPredictor());
            Require(results[0].VelocityError > 10 && results[0].SimulationError < 0.01f,
                "The simulator must account for acceleration in the start recording.");
            Require(results[1].VelocityError > 10 && results[1].SimulationError > 10,
                "Both strategies must miss when the runner brakes after lock.");
            Require(results[3].VelocityError > 10 && results[3].SimulationError < 0.01f,
                "The simulator must account for the platform collision.");
            foreach (var result in results)
                Debug.Log($"BENCHMARK {result.Name}: velocity={result.VelocityError:F2}, simulation={result.SimulationError:F2}");
            Debug.Log("Signal Run: prediction, trap lock, damage, checkpoint and full winning run checks passed.");
        }

        private static GhostReplay VerifyWinningRun(bool upper, int wait, int[] edges, int[] holds)
        {
            int holdIndex = 0;
            int jumpIndex = 0;
            bool upperLanding = false;
            bool stairLanding = false;
            var run = new LevelRun(level: authored[0]);
            var recorder = new GhostRecorder(run);
            for (int tick = 0; tick < 2000 && run.Attempts == 1 && !run.Finished; tick++)
            {
                var runner = run.Runner;
                bool onUpper = runner.Grounded && Mathf.Abs(runner.Position.y - 113) < 1;
                bool onStair = runner.Grounded && Mathf.Abs(runner.Position.y - 124) < 1;
                upperLanding |= onUpper;
                stairLanding |= onStair;
                bool advancing = wait-- <= 0;
                bool onJumpingSurface = jumpIndex < edges.Length - 1 || (upper ? onUpper : onStair);
                bool jump = advancing && onJumpingSurface && runner.Grounded &&
                    jumpIndex < edges.Length && runner.Position.x >= edges[jumpIndex];
                if (jump)
                    jumpIndex++;

                int direction = !upper && jumpIndex == edges.Length ? -1 : 1;
                var previousPhase = run.Trap.Phase;
                run.Step(new Control(advancing ? direction : 0, jump));
                recorder.Step(run);
                if (previousPhase == TrapPhase.Scanning && run.Trap.Phase == TrapPhase.Warning &&
                    holdIndex < holds.Length)
                    wait = holds[holdIndex++];
            }

            string route = upper ? "UPPER SHORTCUT" : "LOWER WALKWAY";
            Require(run.Finished && run.Checkpoint.Reached && run.FinalCheckpoint.Reached &&
                run.Deaths == 0 &&
                (upper ? upperLanding && !stairLanding : stairLanding && !upperLanding),
                $"The {route} replay must finish along its own route without respawning.");
            Debug.Log($"ROUTE {route}: {run.Elapsed:F2}s, both checkpoints, one attempt.");
            return recorder.Complete(1, run);
        }
        private static void VerifyMines()
        {
            var predictor = new SimulationPredictor();
            var pattern = new LandingMinePattern();
            var trail = new Vector2[TrapController.WarningSteps];
            var sample = new RunnerState { Position = new Vector2(30, 147), Grounded = true };
            predictor.Predict(sample, 1, authored[1].Platforms, trail);
            VerifyGroundMines();
            sample = new RunnerState { Position = new Vector2(144, 105), Velocity = new Vector2(100, 54) };
            predictor.Predict(sample, 1, authored[1].Platforms, trail);
            Require(pattern.TryTarget(sample, trail, authored[1].Platforms, out var target) &&
                Mathf.Approximately(target.Area.yMax - 2, 117), "The mine must pick the first predicted landing.");
            var feet = new Vector2(target.Area.center.x, 117);
            Require(target.Area.Overlaps(RunnerMotor.BodyAt(feet)) &&
                !target.Area.Overlaps(RunnerMotor.BodyAt(feet - new Vector2(0, 30))) &&
                !target.Area.Overlaps(RunnerMotor.BodyAt(feet + new Vector2(26, 0))),
                "A mine must have a local hit area.");

            VerifyMineRoute(117, new[] { 117, 202, 351, 437, 594 }, new[] { 0, 0, 0 });
            VerifyMineRoute(154, new[] { 93, 223, 352, 438, 589 }, new[] { 12, 0, 2 });
        }

        private static void VerifyGroundMines()
        {
            var run = new LevelRun(level: authored[1]);
            int steps = Mathf.RoundToInt(TrapController.GroundMineInterval / RunnerMotor.StepTime);
            for (int tick = 0; tick < steps - 1; tick++)
                run.Step(new Control(0, false));
            Require(run.Deaths == 0 && run.Trap.Phase == TrapPhase.Scanning,
                "Ground mines must wait until the slower ground interval.");

            for (int tick = 0; tick < 120 && run.Deaths == 0; tick++)
                run.Step(new Control(0, false));
            Require(run.Deaths == 1 && run.Trap.GroundMine && run.Trap.HitAtFire,
                "A player standing still must be targeted by a ground mine.");
            while (run.RespawnDelay > 0)
                run.Step(new Control(0, false));
            Require(run.Trap.GroundMine && run.Trap.HitAtFire,
                "The last-shot diagnostic must keep the ground lock label after respawn.");

            run = new LevelRun(level: authored[1]);
            for (int tick = 0; tick < steps - 32; tick++)
                run.Step(new Control(0, false));
            for (int tick = 0; tick < 48 && run.Trap.Phase == TrapPhase.Scanning; tick++)
                run.Step(new Control(1, false));
            Require(run.Trap.Phase == TrapPhase.Warning && run.Trap.GroundMine &&
                run.Runner.Grounded && run.Trap.TargetX > run.Runner.Position.x + 15,
                "A ground mine must lead a moving runner instead of marking the current feet.");
            Debug.Log("GROUND MINES: slower interval, idle hit, and walking forecast passed.");
        }

        private static void VerifyMineRoute(float landingY, int[] jumpX, int[] holds)
        {
            var run = new LevelRun(level: authored[1]);
            bool landed = false;
            int jumpIndex = 0;
            int lockCount = 0;
            int wait = 0;
            for (int tick = 0; tick < 1400 && run.Attempts == 1 && !run.Finished; tick++)
            {
                var runner = run.Runner;
                landed |= runner.Grounded && Mathf.Abs(runner.Position.y - landingY) < 1;
                bool advancing = wait-- <= 0;
                bool jump = advancing && jumpIndex < jumpX.Length &&
                    runner.Grounded && runner.Position.x >= jumpX[jumpIndex];
                if (jump)
                    jumpIndex++;

                var previous = run.Trap.Phase;
                run.Step(new Control(advancing ? 1 : 0, jump));
                if (previous == TrapPhase.Scanning && run.Trap.Phase == TrapPhase.Warning)
                {
                    if (lockCount < holds.Length)
                        wait = holds[lockCount];
                    lockCount++;
                }
            }

            Require(run.Finished && run.Attempts == 1 && run.Checkpoint.Reached &&
                run.FinalCheckpoint.Reached && landed && lockCount > 2,
                $"The mine course must be traversable from landing platform Y={landingY}.");
            Debug.Log($"MINES ROUTE Y={landingY}: {run.Elapsed:F2}s, {lockCount} mine locks.");
        }

        private static void VerifyPulseAndRelay()
        {
            var pulse = new HorizontalPulsePattern();
            var predictor = new SimulationPredictor();
            var sample = new RunnerState { Position = new Vector2(30, 147), Grounded = true };
            var trail = new Vector2[TrapController.WarningSteps];
            predictor.Predict(sample, 0, authored[2].Platforms, trail);
            pulse.TryTarget(sample, trail, authored[2].Platforms, out TrapTarget target);
            Require(target.Area.center.y == 140 &&
                target.Area.Overlaps(RunnerMotor.BodyAt(new Vector2(500, 147))) &&
                !target.Area.Overlaps(RunnerMotor.BodyAt(new Vector2(30, 115))),
                "The horizontal pulse must use body height and can be jumped.");
            for (int i = 0; i < trail.Length; i++)
                trail[i] = new Vector2(30, 114);
            pulse.TryTarget(sample, trail, authored[2].Platforms, out target);
            Require(!target.Area.Overlaps(sample.Bounds) &&
                target.Area.Overlaps(RunnerMotor.BodyAt(new Vector2(500, 114))),
                "A high pulse must pass over the grounded runner.");

            VerifyPulseRoute(authored[2], 49, new[] { 150, 272, 428, 543, 697 },
                new[] { (22, 18, 64), (15, 26, 30), (35, 30, 37), (1, 27, 42), (0, 30, 61), (9, 29, 40) });
            VerifyPulseRoute(authored[3], 86,
                new[] { 111, 227, 387, 492, 647, 758, 935, 1038, 1219, 1321, 1501, 1600, 1732, 1851 },
                new[]
                {
                    (50, 32, 80), (55, 22, 39), (43, 19, 66), (0, 34, 64),
                    (0, 31, 30), (28, 21, 68), (22, 34, 52), (10, 18, 81),
                    (62, 19, 35), (0, 20, 44), (16, 24, 65), (46, 33, 81)
                });
        }

        private static void VerifyPulseRoute(CourseDefinition level, int wait, int[] jumpX,
            (int hold, int jumpAt, int recovery)[] inputs)
        {
            var run = new LevelRun(level: level);
            var rotatedKinds = new System.Collections.Generic.HashSet<TrapKind>();
            int jumpIndex = 0;
            int locks = 0;
            int dodges = 0;
            int recovery = 0;
            float jumpAt = 0.16f;
            for (int tick = 0; tick < 4000 && run.Attempts == 1 && !run.Finished; tick++)
            {
                var runner = run.Runner;
                bool advancing = wait-- <= 0;
                bool jump = advancing && jumpIndex < jumpX.Length &&
                    runner.Position.x >= jumpX[jumpIndex] && runner.Grounded;
                if (jump)
                    jumpIndex++;

                var trap = run.Trap;
                if (!jump && trap.Phase == TrapPhase.Warning && trap.LockedKind == TrapKind.Pulse &&
                    runner.Grounded && trap.Remaining <= jumpAt && trap.Remaining > 0.09f &&
                    runner.Bounds.Overlaps(trap.TargetArea))
                {
                    jump = true;
                    dodges++;
                    if (advancing && jumpIndex < jumpX.Length && runner.Position.x >= jumpX[jumpIndex] - 13)
                        jumpIndex++;
                    else
                    {
                        advancing = false;
                        wait = recovery;
                    }
                }

                TrapPhase before = trap.Phase;
                run.Step(new Control(advancing ? 1 : 0, jump));
                if (before == TrapPhase.Scanning && trap.Phase == TrapPhase.Warning)
                {
                    if (level.SectorAt(run.Runner.Position.x).Count > 1)
                        rotatedKinds.Add(trap.LockedKind);
                    if (locks < inputs.Length)
                    {
                        var input = inputs[locks];
                        wait = input.hold;
                        jumpAt = input.jumpAt / 120f;
                        recovery = input.recovery;
                    }
                    locks++;
                }
            }

            Require(run.Finished && run.Attempts == 1 && dodges > 0 &&
                Array.TrueForAll(run.Checkpoints, checkpoint => checkpoint.Reached),
                $"{level.Name} must finish without respawning while dodging horizontal pulses.");
            Require(level != authored[3] || rotatedKinds.Count == 3,
                "The final sector must play all three attack families in a winning run.");
            Debug.Log($"COURSE {level.Name}: {run.Elapsed:F2}s, {locks} locks, {dodges} reactive pulse jumps, {rotatedKinds.Count} rotated families.");
        }

        private static void VerifyVariableJump()
        {
            VerifyFirstLanding(authored[1], 116, false, 154);
            VerifyFirstLanding(authored[1], 116, true, 117);
            VerifyFirstLanding(authored[2], 173, false, 157);
            VerifyFirstLanding(authored[2], 165, true, 128);

            var sample = new RunnerState { Position = new Vector2(30, 147), Grounded = true };
            RunnerMotor.Step(ref sample, new Control(0, true), authored[2].Platforms);
            var held = new Vector2[24];
            var released = new Vector2[held.Length];
            var predictor = new SimulationPredictor();
            predictor.Predict(sample, 0, authored[2].Platforms, held, true);
            predictor.Predict(sample, 0, authored[2].Platforms, released, false);
            Require(held[held.Length - 1].y + 10 < released[released.Length - 1].y,
                "The simulator must carry the sampled jump hold into the forecast.");
        }

        private static void VerifyFirstLanding(CourseDefinition level, int startX, bool hold, int landingY)
        {
            const float floor = 147;
            var runner = new RunnerState
            {
                Position = new Vector2(startX, floor),
                Velocity = new Vector2(100, 0),
                Grounded = true
            };
            float apex = floor;
            for (int tick = 0; tick < 140; tick++)
            {
                RunnerMotor.Step(ref runner, new Control(1, tick == 0, hold || tick < 2), level.Platforms);
                apex = Mathf.Min(apex, runner.Position.y);
                if (tick >= 2 && runner.Grounded)
                    break;
            }

            float rise = floor - apex;
            Require(runner.Grounded && Mathf.Abs(runner.Position.y - landingY) < 0.1f &&
                (hold ? rise > 36 && rise < 38 : rise > 10 && rise < 16),
                $"{level.Name} must land at Y={landingY} with hold={hold}.");
            Debug.Log($"JUMP {level.Name}: hold={hold}, rise={rise:F1}px, landing Y={landingY}.");
        }

        private static void VerifyRespawn()
        {
            var run = new LevelRun(level: authored[1]);
            var jumps = new[] { 117, 202 };
            int index = 0;
            for (int tick = 0; tick < 650 && run.LatestCheckpoint == null && run.Deaths == 0; tick++)
            {
                bool jump = index < jumps.Length && run.Runner.Grounded && run.Runner.Position.x >= jumps[index];
                if (jump)
                    index++;
                run.Step(new Control(1, jump));
            }

            Require(run.LatestCheckpoint == run.Checkpoint,
                "The respawn replay must reach a flag on the high route.");
            for (int tick = 0; tick < 420 && run.Deaths == 0; tick++)
                run.Step(new Control(1, false));
            Require(run.Deaths == 1 && Mathf.Approximately(run.RespawnDelay, 0.2f),
                "A fall must increment deaths once and begin a 0.20s respawn.");
            for (int tick = 0; tick < 23; tick++)
                run.Step(new Control(0, false));
            Require(run.RespawnDelay > 0, "Respawn must stay pending until the 24th step.");
            run.Step(new Control(0, false));
            Require(run.RespawnDelay == 0 && run.Runner.Position == run.Checkpoint.Spawn &&
                run.Deaths == 1,
                "Respawn must restore the latest flag while keeping deaths.");
            Debug.Log("RESULTS CHECK: death count and 24-step checkpoint respawn passed.");
        }

        private static void VerifyGhosts(GhostReplay fast, GhostReplay slow)
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            string directory = Path.Combine(project, "Temp", "GhostChecks-" + Guid.NewGuid().ToString("N"));
            var store = new GhostStore(directory);
            Require(store.Load(1) == null, "Before completing a run there must be no ghost.");
            Require(store.SaveBest(slow) && store.SaveBest(fast) && !store.SaveBest(slow),
                "A faster recorded run must replace a slower one, never the reverse.");
            var reopened = new GhostStore(directory);
            var replay = reopened.Load(1);
            Require(replay != null && Mathf.Approximately(replay.duration, fast.duration) &&
                replay.TrySample(0, out var first) && first.Position == authored[0].Spawn &&
                replay.TrySample(replay.duration, out var last) && last.x >= authored[0].Exit.xMin - 5 &&
                !replay.TrySample(replay.duration + 1, out _),
                "The saved ghost must reload with its complete timeline.");
            Require(reopened.Load(2) == null, "Ghosts must be stored per course.");
            File.WriteAllText(Path.Combine(directory, "course-2.json"), "invalid json");
            Require(reopened.Load(2) == null, "A damaged ghost must be ignored.");

            var tracks = new System.Collections.Generic.List<GhostFrame>
            {
                new GhostFrame(0, new Vector2(30, 147), 1, true),
                new GhostFrame(0.1f, new Vector2(40, 147), 1, true),
                new GhostFrame(0.2f, new Vector2(50, 147), 1, false),
                new GhostFrame(0.4f, new Vector2(304, 147), 1, true)
            };
            var interrupted = new GhostReplay(1, 0.4f, tracks);
            Require(interrupted.TrySample(0.05f, out var moving) && Mathf.Approximately(moving.x, 35) &&
                !interrupted.TrySample(0.3f, out _) &&
                interrupted.TrySample(0.4f, out var spawn) && spawn.x == 304,
                "The ghost must interpolate movement and disappear during respawn.");
            Require(reopened.ClearBest(1) && reopened.Load(1) == null &&
                File.Exists(Path.Combine(directory, "course-2.json")) && reopened.ClearBest(1),
                "Clearing a best ghost must be course-specific and safe to repeat.");
            Require(reopened.SaveBest(slow), "A cleared course must accept a new personal best.");
            Debug.Log("GHOST CHECK: recording, playback, per-course storage, reset and respawn gaps passed.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}




















