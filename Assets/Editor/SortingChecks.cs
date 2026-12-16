using UnityEngine;

namespace SignalRun.Editor
{
    internal static class SortingChecks
    {
        public static void Replay(CourseDefinition course)
        {
            for (int seed = 0; seed < 12; seed++)
                if (TryReplay(course, seed))
                    return;
            throw new System.InvalidOperationException("Sorting replay did not reach the far gate.");
        }

        private static bool TryReplay(CourseDefinition course, int seed)
        {
            var run = new LevelRun(level: course);
            int target = seed % 2 == 0 ? 730 : 35;
            int actionTicks = 0;
            Control action = default;
            int previousDeaths = 0;
            for (int step = 0; step < 19000 && !run.Finished; step++)
            {
                if (run.Deaths != previousDeaths)
                {
                    previousDeaths = run.Deaths;
                    target = run.Runner.Position.x < course.Width / 2 ? 730 : 35;
                    actionTicks = 0;
                }
                float x = run.Runner.Position.x;
                if (run.Survival.Escaping)
                    target = Mathf.RoundToInt(run.Exit.center.x);
                else if (Mathf.Abs(target - x) < 30)
                    target = target > 400 ? 37 + seed * 5 : 735 - seed * 5;

                if (actionTicks == 0)
                {
                    action = Choose(run, target, seed + previousDeaths);
                    actionTicks = 6;
                    run.Step(action);
                }
                else
                    run.Step(new Control(action.Direction, false, action.HoldJump));
                actionTicks--;
            }
            Debug.Log($"FOUNDRY SORTING REPLAY {seed}: {run.Elapsed:0.00}s, wave {run.Survival.Wave + 1}, deaths {run.Deaths}, escaped {run.Finished}, gate {run.Survival.Escaping} ({run.Exit.center.x}), runner {run.Runner.Position}.");
            return run.Finished;
        }

        private static Control Choose(LevelRun run, int target, int seed)
        {
            float best = float.MinValue;
            Control selected = default;
            for (int option = 0; option < 18; option++)
            {
                int direction = option % 3 - 1;
                bool jump = option >= 6;
                bool drop = option >= 12;
                bool hold = option % 6 >= 3;
                if (jump && !run.Runner.Grounded)
                    continue;
                RunnerState projected = run.Runner;
                float hazard = 0;
                int horizon = run.Survival.Escaping ? 30 : 55;
                for (int tick = 1; tick <= horizon; tick++)
                {
                    bool first = tick == 1;
                    RunnerMotor.Step(ref projected, new Control(direction, first && jump, hold, first && drop), run.Level.Platforms);
                    for (int i = 0; i < run.Level.Factory.Machines.Length; i++)
                    {
                        FactoryMachine machine = run.Level.Factory.Machines[i];
                        if (!run.Level.Factory.Available(machine, projected.WorldTick))
                            continue;
                        if (machine.Kind == MachineKind.Press && machine.Hits(projected.Bounds, projected.WorldTick) ||
                            machine.Kind == MachineKind.Field && run.Fields.Phase(i, projected.WorldTick) == TrapPhase.Active &&
                            machine.InField(projected.Bounds))
                            hazard += 7 * (56 - tick);
                    }
                    for (int index = 0; index < 2; index++)
                    {
                        ArenaDrone drone = run.Survival.Drones[index];
                        int movingTicks = drone.Phase == TrapPhase.Active ? tick :
                            drone.Phase == TrapPhase.Warning ? tick - drone.ChargeTicks : -1;
                        if (movingTicks <= 0)
                            continue;
                        Vector2 droneAt = Vector2.MoveTowards(drone.Position, drone.Target, movingTicks * 195f / 120);
                        if (Vector2.Distance(droneAt, drone.Target) < 0.01f && movingTicks * 195f / 120 >
                            Vector2.Distance(drone.Position, drone.Target) + 10)
                            continue;
                        if (new Rect(droneAt.x - 7, droneAt.y - 5, 14, 10).Overlaps(projected.Bounds))
                            hazard += 10 * (56 - tick);
                    }
                }
                float score = -Mathf.Abs(projected.Position.x - target) - hazard + (jump ? -3 : 0) +
                    (seed % 2 == 0 ? -1 : 1) * projected.Position.y * 0.055f;
                if (run.Survival.Escaping)
                    score -= Mathf.Abs(projected.Position.y - 147) * 0.35f;
                if (score > best)
                {
                    best = score;
                    selected = new Control(direction, jump, hold, drop);
                }
            }
            return selected;
        }
    }
}
