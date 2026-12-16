using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignalRun.Editor
{
    internal static class FoundryChecks
    {
        private const int Block = 16;
        private const int Candidates = 96;
        private const int MaxGroups = 780;

        private sealed class Route
        {
            public readonly Route Previous;
            public readonly int Move;

            public Route(Route previous, int move)
            {
                Previous = previous;
                Move = move;
            }
        }

        public static void Verify(CourseDefinition[] courses)
        {
            for (int i = Course.ChapterSize; i < Course.SortingIndex; i++)
            {
                CourseDefinition course = courses[i];
                ReplayRoute(course, FindRoute(course));
                foreach (Vector2 flag in course.Checkpoints)
                    Require(course.Platforms.Any(p => flag.y == p.yMin && flag.x > p.xMin && flag.x < p.xMax),
                        $"{course.Name}: checkpoint at {flag} must respawn on solid ground.");
            }
            VerifyPressClearance(courses);
            VerifyLift(courses[7]);
            VerifyField(courses[9]);
            VerifySorting(courses[Course.SortingIndex]);
            VerifyDispatcherCheckpoints(courses[Course.DispatcherIndex]);
            VerifyDispatcherAttacks(courses[Course.DispatcherIndex]);
            VerifyIdleDrone(courses[Course.SurvivalIndex]);
            SortingChecks.Replay(courses[Course.SortingIndex]);

            ReplayRoute(courses[Course.DispatcherIndex], FindRoute(courses[Course.DispatcherIndex]));
        }

        private static Route FindRoute(CourseDefinition course)
        {
            Rect exit = course.Exit;
            var start = new RunnerState { Position = course.Spawn, Grounded = true, PassThroughPlatforms = true, Factory = course.Factory };
            var trap = new TrapController(new SimulationPredictor(), course);
            trap.Reset();
            var dispatcher = course.Dispatcher == null ? null : new DispatcherChase(course.Dispatcher);
            var predictor = new SimulationPredictor();
            var beam = new List<(RunnerState runner, TrapController trap, ReactiveFields fields, DispatcherChase chase, Route route)>
                { (start, trap, new ReactiveFields(course.Factory), dispatcher, null) };
            var next = new List<(RunnerState runner, TrapController trap, ReactiveFields fields, DispatcherChase chase, Route route)>(Candidates * 6);
            var unique = new HashSet<(int x, int y, int vx, int vy, int hazard, int target, int stage)>();
            float best = start.Position.x;
            for (int group = 0; group < MaxGroups && beam.Count > 0; group++)
            {
                next.Clear();
                unique.Clear();
                foreach (var branch in beam)
                {
                    for (int move = 0; move < 9; move++)
                    {
                        int direction = move % 3 - 1;
                        bool jump = move / 3 == 1;
                        bool drop = move / 3 == 2;
                        if ((jump || drop) && !branch.runner.Grounded)
                            continue;
                        RunnerState runner = branch.runner;
                        TrapController forecast = branch.trap.ForkForVerification();
                        ReactiveFields fields = branch.fields.Fork();
                        DispatcherChase chase = branch.chase?.Fork();
                        bool dead = false;
                        for (int tick = 0; tick < Block; tick++)
                        {
                            Control input = Decode(move, tick);
                            RunnerMotor.Step(ref runner, input, course.Platforms);
                            bool danger;
                            if (chase == null)
                            {
                                forecast.Step(runner, direction, course.Platforms);
                                danger = forecast.Hits(runner.Bounds);
                            }
                            else
                                danger = chase.Step(runner, input);

                            if (runner.Position.y > 174 || fields.Step(runner, input, course.Platforms, predictor).HasValue || danger)
                            {
                                dead = true;
                                break;
                            }
                            if (chase != null ? chase.Defeated : runner.Bounds.Overlaps(exit))
                                return new Route(branch.route, move);
                            best = Mathf.Max(best, runner.Position.x);
                        }
                        if (dead)
                            continue;
                        var key = (Mathf.RoundToInt(runner.Position.x / 3), Mathf.RoundToInt(runner.Position.y / 3),
                            Mathf.RoundToInt(runner.Velocity.x / 42), Mathf.RoundToInt(runner.Velocity.y / 48),
                            (int)forecast.Phase,
                            forecast.Phase == TrapPhase.Scanning ? 0 :
                                Mathf.RoundToInt((forecast.LockedKind == TrapKind.Pulse ? forecast.TargetArea.center.y : forecast.TargetX) / 8),
                            chase?.Progress ?? 0);
                        if (unique.Add(key))
                            next.Add((runner, forecast, fields, chase, new Route(branch.route, move)));
                    }
                }
                next.Sort((a, b) => Score(b.runner, exit, b.chase).CompareTo(Score(a.runner, exit, a.chase)));
                beam.Clear();
                // Keep several heights and approach speeds at each leading position.
                var density = new Dictionary<(int x, int y), int>();
                foreach (var branch in next)
                {
                    RunnerState runner = branch.runner;
                    var cell = (Mathf.FloorToInt(runner.Position.x / 12), Mathf.FloorToInt(runner.Position.y / 14));
                    density.TryGetValue(cell, out int occupied);
                    if (occupied >= 6)
                        continue;
                    density[cell] = occupied + 1;
                    beam.Add(branch);
                    if (beam.Count >= Candidates)
                        break;
                }
            }
            throw new InvalidOperationException($"{course.Name}: no route through machinery. Reached x={best:0}.");
        }

        private static Control Decode(int move, int tick) =>
            new Control(move % 3 - 1, tick == 0 && move >= 3, true, tick == 0 && move >= 6, tick == 0);

        private static void ReplayRoute(CourseDefinition course, Route route)
        {
            var moves = new Stack<int>();
            for (Route node = route; node != null; node = node.Previous)
                moves.Push(node.Move);

            var run = new LevelRun(level: course);
            foreach (int move in moves)
                for (int tick = 0; tick < Block && !run.Finished; tick++)
                    run.Step(Decode(move, tick));
            Require(run.Finished && run.Deaths == 0, $"{course.Name}: replay did not finish without deaths.");
            Debug.Log($"FOUNDRY RUN {course.Name}: {run.Elapsed:0.00}s, all hazards enabled, zero deaths.");
        }

        private static float Score(RunnerState runner, Rect exit, DispatcherChase chase) =>
            (chase?.Progress ?? 0) * 3000 - Mathf.Abs(runner.Position.x - (chase?.GoalX ?? exit.center.x)) - Mathf.Max(0, runner.Position.y - 148) * 2 +
            (runner.Grounded ? 2 : 0);

        private static void VerifyPressClearance(CourseDefinition[] courses)
        {
            foreach (CourseDefinition course in courses.Skip(Course.ChapterSize).Take(Course.ChapterSize))
            {
                foreach (FactoryMachine press in course.Factory.Machines.Where(machine => machine.Kind == MachineKind.Press))
                {
                    Require(!course.Platforms.Any(platform => press.Area.Overlaps(platform)),
                        $"{course.Name}: a press overlaps its standing floor or a ledge.");
                    foreach (FactoryMachine rail in course.Factory.Machines.Where(machine => machine.Kind == MachineKind.Rail))
                    {
                        if (press.Wave != 0 && rail.Wave != 0 && press.Wave != rail.Wave)
                            continue;
                        Rect range = Rect.MinMaxRect(rail.Area.xMin + Mathf.Min(0, rail.Travel.x),
                            rail.Area.yMin + Mathf.Min(0, rail.Travel.y),
                            rail.Area.xMax + Mathf.Max(0, rail.Travel.x), rail.Area.yMax + Mathf.Max(0, rail.Travel.y));
                        Require(!range.Overlaps(press.Area), $"{course.Name}: a moving deck crosses through a press.");
                    }
                }
            }
        }

        private static void VerifyLift(CourseDefinition course)
        {
            FactoryMachine rail = course.Factory.Machines.First(machine => machine.Kind == MachineKind.Rail);
            int tick = rail.Period / 5;
            Rect platform = rail.PlatformAt(tick);
            var runner = new RunnerState
            {
                Factory = course.Factory,
                WorldTick = tick,
                Grounded = true,
                PassThroughPlatforms = true,
                Position = new Vector2(platform.center.x, platform.yMin)
            };
            var prediction = new Vector2[TrapController.WarningSteps];
            new SimulationPredictor().Predict(runner, 0, course.Platforms, prediction);
            foreach (Vector2 expected in prediction)
            {
                RunnerMotor.Step(ref runner, new Control(0, false), course.Platforms);
                Require(runner.Position == expected, "The beam forecast must include the cargo deck movement.");
            }
            Require(Mathf.Abs(runner.Position.x - platform.center.x) > 10 && runner.Grounded,
                "A stationary runner must ride the cargo deck.");
        }

        private static void VerifyField(CourseDefinition course)
        {
            int index = Array.FindIndex(course.Factory.Machines, machine => machine.Kind == MachineKind.Field);
            FactoryMachine field = course.Factory.Machines[index];
            Rect r = field.Area;
            Require(field.InField(new Rect(r.center - Vector2.one, Vector2.one * 2)) &&
                !field.InField(new Rect(r.min, Vector2.one)), "Electric fields must have a circular hit area.");
            var fields = new ReactiveFields(course.Factory);
            var player = new RunnerState { Position = new Vector2(r.center.x, r.center.y + 7) };
            var input = new Control(0, false);
            var predictor = new VelocityPredictor();
            for (int tick = 1; tick <= ReactiveFields.ChargeTicks + 10; tick++)
            {
                player.WorldTick = tick;
                fields.Step(player, input, course.Platforms, predictor);
            }
            Require(fields.Phase(index, player.WorldTick) == TrapPhase.Active,
                "A field must fire after predicting a player in its circle.");
        }

        private static void VerifyDispatcherCheckpoints(CourseDefinition course)
        {
            var chase = new DispatcherChase(course.Dispatcher);
            var input = new Control(0, false);
            var predictor = new SimulationPredictor();
            for (int i = 0; i < 2; i++)
            {
                Vector2 battery = chase.DropPoint(i);
                var runner = new RunnerState { Position = battery, Grounded = true };
                chase.Step(runner, input);
                Require(chase.RespawnPoint == battery, "Dispatcher must checkpoint at each battery.");
                chase.Reset();
                Require(chase.Carried == i + 1 && !chase.BatteryVisible(i),
                    "A Dispatcher respawn must preserve the battery and chase progress.");
            }
        }

        private static void VerifyDispatcherAttacks(CourseDefinition course)
        {
            var chase = new DispatcherChase(course.Dispatcher);
            var predictor = new SimulationPredictor();
            var still = new Control(0, false);
            var centre = new RunnerState { Position = course.Dispatcher.Socket, Grounded = true };

            float initialWall = chase.WallX;
            var single = TraceShots(chase, centre, 550);
            Require(chase.WallX > initialWall + 170 && chase.WallDirection == 1, "The wall must advance behind the opening chase.");
            Require(single.active.Count >= 2 && single.active[1] - single.active[0] > 170 &&
                single.firstWindup >= 90, "Dispatcher must open with a readable single-shot rhythm.");

            var pickup = new RunnerState { Position = chase.DropPoint(0), Grounded = true };
            chase.Step(pickup, still);
            chase.Reset();
            var doubleShot = TraceShots(chase, centre, 760);
            Require(chase.WallDirection == -1, "The wall must drive the return trip from the other side.");
            Require(doubleShot.active.Count >= 3 && doubleShot.active[1] - doubleShot.active[0] <
                doubleShot.active[2] - doubleShot.active[1], "Dispatcher must fire twice and then reload.");

            pickup.Position = chase.DropPoint(1);
            chase.Step(pickup, still);
            chase.Reset();
            var feint = TraceShots(chase, centre, 500);
            Require(feint.cancelled && feint.active.Count > 0, "The first stage-three trail must cancel before a real shot.");
            chase.Step(centre, new Control(0, false, activate: true));
            chase.Step(centre, new Control(0, false, activate: true));
            Require(chase.Inserted == 2 && chase.PressArmed && chase.Press.Overlaps(centre.Bounds) &&
                !chase.IsBehindWall(centre.Bounds),
                "Both batteries must arm the press from under the platen.");
            DispatcherChase cleared = chase.Fork();
            bool hit = false;
            for (int tick = 0; tick < 160; tick++)
                hit |= chase.Step(centre, still);
            Require(hit && !chase.Defeated, "A runner who stays under the press must be crushed before victory.");
            Require(chase.PlayerCrushed && Mathf.Approximately(chase.PressCharge, 1),
                "A fatal hit must leave the platen fully lowered.");
            centre.Position.x = chase.Press.xMax + 14;
            chase.Step(centre, still);
            Require(!chase.Defeated, "Moving after a fatal crush must not turn it into a win.");
            chase.Reset();
            Require(chase.RespawnPoint == chase.DropPoint(1) && chase.Carried == 2 &&
                !chase.PressArmed && !chase.PlayerCrushed, "A crush must restore the latest battery checkpoint.");
            for (int tick = 0; tick < 160 && !cleared.Defeated; tick++)
                cleared.Step(centre, still);
            Require(cleared.Defeated, "Clearing the armed press must complete the encounter.");
        }

        private static (List<int> active, int firstWindup, bool cancelled) TraceShots(DispatcherChase chase,
            RunnerState runner, int ticks)
        {
            var active = new List<int>();
            int warningStart = -1;
            int firstWindup = 0;
            bool cancelled = false;
            for (int i = 0; i < ticks; i++)
            {
                TrapPhase before = chase.Phase;
                bool wasFeint = chase.IsFeint;
                Vector2 beforeAim = chase.Aim;
                chase.Step(runner, new Control(0, false));
                if (before == chase.Phase)
                {
                    if (before == TrapPhase.Warning)
                        Require(beforeAim == chase.Aim, "The Dispatcher must lock its line during the warning.");
                    continue;
                }
                if (chase.Phase == TrapPhase.Warning)
                {
                    warningStart = i;
                    Require(chase.IntersectsBeam(runner.Bounds), "Dispatcher must aim directly at the runner.");
                }
                if (chase.Phase == TrapPhase.Active)
                {
                    if (firstWindup == 0)
                        firstWindup = i - warningStart;
                    active.Add(i);
                }
                cancelled |= wasFeint && chase.Phase == TrapPhase.Scanning;
            }
            return (active, firstWindup, cancelled);
        }

        private static void VerifyIdleDrone(CourseDefinition course)
        {
            Vector2 start = course.Survival.Checkpoints[0];
            var runner = new RunnerState { Position = start, Grounded = true };
            var drone = new ArenaDrone(new ArenaDroneSpawn(start + new Vector2(17, -10), 1, 0), course.Width);
            var predictor = new SimulationPredictor();
            bool hit = false;
            for (int i = 0; i < 230; i++)
                hit |= drone.Step(runner, new Control(0, false), course.Platforms, predictor, true);
            Require(hit, "A nearby drone in the original Survival must dash at an idle runner.");
        }

        private static void VerifySorting(CourseDefinition course)
        {
            var run = new LevelRun(level: course);
            Control still = new Control(0, false);
            FactoryMachine upper = course.Factory.Machines.First(machine => machine.Kind == MachineKind.Belt && machine.Wave == 1);
            var rider = new RunnerState
            {
                Position = new Vector2(upper.Area.xMin + 12, upper.Area.yMin),
                Grounded = true,
                Factory = course.Factory
            };
            float initialX = rider.Position.x;
            for (int i = 0; i < 20; i++)
                RunnerMotor.Step(ref rider, still, course.Platforms);
            Require(rider.Grounded && Mathf.Abs(rider.Position.x - initialX) > 2,
                "The upper conveyor must support and carry a stationary runner.");
            var idle = new RunnerState { Position = course.Spawn, Grounded = true };
            var drone = new ArenaDrone(new ArenaDroneSpawn(idle.Position + new Vector2(18, -10), 1, 0), course.Width, true);
            bool hitIdle = false;
            for (int tick = 0; tick < 71; tick++)
                hitIdle |= drone.Step(idle, still, course.Platforms, new SimulationPredictor(), true);
            Require(hitIdle, "A nearby drone must attack a stationary runner.");

            var probe = new RunnerState { Position = new Vector2(26, 147), Grounded = true, Factory = course.Factory };
            for (int i = 0; i < 20 * 120 * 3; i++)
                run.Survival.Step(probe, still, course.Platforms, run.Trap);
            Require(run.Survival.Escaping && run.Exit.center.x > course.Width / 2 &&
                !course.Factory.Available(course.Factory.Machines[2], run.Survival.WorldTick) &&
                course.Factory.Available(course.Factory.Machines.Last(), run.Survival.WorldTick),
                "Sorting must progress through all shifts and open the far gate.");
            Require(run.Survival.CheckpointSpawn == course.Spawn && run.Survival.SecondsPerWave == 20,
                "Sorting must use the centre checkpoint and 20-second waves.");
        }

        private static void Require(bool ok, string error)
        {
            if (!ok)
                throw new InvalidOperationException(error);
        }
    }
}
