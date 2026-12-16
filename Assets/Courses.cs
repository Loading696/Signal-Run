using UnityEngine;

namespace SignalRun
{
    public readonly struct TrapTarget
    {
        public readonly Rect Area;
        public readonly int WarningSteps;

        public TrapTarget(Rect area, int warningSteps)
        {
            Area = area;
            WarningSteps = warningSteps;
        }
    }

    public enum TrapKind { Beam, Mine, Pulse }

    public interface ITrapPattern
    {
        TrapKind Kind { get; }
        float ActiveTime { get; }
        float Cooldown { get; }
        bool TryTarget(RunnerState runner, Vector2[] trail, Rect[] platforms, out TrapTarget target);
    }

    public sealed class VerticalBeamPattern : ITrapPattern
    {
        public TrapKind Kind => TrapKind.Beam;
        public float ActiveTime => 0.19f;
        public float Cooldown => 1.32f;

        public bool TryTarget(RunnerState runner, Vector2[] trail, Rect[] platforms, out TrapTarget target)
        {
            float x = Mathf.Clamp(Mathf.Round(trail[trail.Length - 1].x), 10, Course.WorldLimit - 10);
            target = new TrapTarget(new Rect(x - 9, -200, 18, 600), trail.Length);
            return true;
        }
    }

    public sealed class LandingMinePattern : ITrapPattern
    {
        public TrapKind Kind => TrapKind.Mine;
        public float ActiveTime => 0.27f;
        public float Cooldown => 1.18f;

        public bool TryTarget(RunnerState runner, Vector2[] trail, Rect[] platforms, out TrapTarget target)
        {
            if (runner.Grounded)
                return TryGroundTarget(runner, trail, platforms, out target);
            target = default;

            const int minimumWarningSteps = 34;
            const int fuseAfterLandingSteps = 18;
            Vector2 previous = runner.Position;
            for (int step = 0; step < trail.Length; step++)
            {
                Vector2 next = trail[step];
                foreach (Rect platform in platforms)
                {
                    if (next.y <= previous.y || previous.y >= platform.yMin || next.y < platform.yMin)
                        continue;

                    float fraction = (platform.yMin - previous.y) / (next.y - previous.y);
                    float x = Mathf.Lerp(previous.x, next.x, fraction);
                    if (x + 5 <= platform.xMin || x - 5 >= platform.xMax)
                        continue;

                    target = CreateTarget(platform, x, Mathf.Max(step + 1 + fuseAfterLandingSteps, minimumWarningSteps));
                    return true;
                }

                if (runner.Factory != null && next.y >= previous.y)
                {
                    int tick = runner.WorldTick + step + 1;
                    foreach (FactoryMachine machine in runner.Factory.Machines)
                    {
                        if (machine.Kind != MachineKind.Rail || !runner.Factory.Available(machine, tick))
                            continue;
                        Rect platform = machine.PlatformAt(tick);
                        if (!Supports(platform, next) || Supports(machine.PlatformAt(tick - 1), previous))
                            continue;
                        int fuse = Mathf.Max(step + 1 + fuseAfterLandingSteps, minimumWarningSteps);
                        Rect atFire = machine.PlatformAt(runner.WorldTick + fuse);
                        target = CreateTarget(atFire, next.x + atFire.xMin - platform.xMin, fuse);
                        return true;
                    }
                }
                previous = next;
            }

            return false;
        }

        private static bool TryGroundTarget(RunnerState runner, Vector2[] trail, Rect[] platforms, out TrapTarget target)
        {
            int warningSteps = Mathf.RoundToInt(0.60f / RunnerMotor.StepTime);
            // Prefer the latest supported forecast. If it leaves the ledge, use the last supported point.
            for (int step = trail.Length - 1; step >= -1; step--)
            {
                Vector2 feet = step >= 0 ? trail[step] : runner.Position;
                foreach (Rect platform in platforms)
                {
                    if (Mathf.Abs(feet.y - platform.yMin) < 0.1f &&
                        feet.x + 5 > platform.xMin && feet.x - 5 < platform.xMax)
                    {
                        target = CreateTarget(platform, feet.x, warningSteps);
                        return true;
                    }
                }
                if (runner.Factory != null)
                {
                    int tick = runner.WorldTick + step + 1;
                    foreach (FactoryMachine machine in runner.Factory.Machines)
                    {
                        if (machine.Kind != MachineKind.Rail || !runner.Factory.Available(machine, tick))
                            continue;
                        Rect platform = machine.PlatformAt(tick);
                        if (!Supports(platform, feet))
                            continue;
                        Rect atFire = machine.PlatformAt(runner.WorldTick + warningSteps);
                        target = CreateTarget(atFire, feet.x + atFire.xMin - platform.xMin, warningSteps);
                        return true;
                    }
                }
            }

            target = default;
            return false;
        }

        private static bool Supports(Rect platform, Vector2 feet) =>
            Mathf.Abs(feet.y - platform.yMin) < 0.1f && feet.x + 5 > platform.xMin && feet.x - 5 < platform.xMax;

        private static TrapTarget CreateTarget(Rect platform, float x, int warningSteps)
        {
            const float halfWidth = 10;
            x = Mathf.Round(Mathf.Clamp(x, platform.xMin + halfWidth + 4, platform.xMax - halfWidth - 4));
            return new TrapTarget(new Rect(x - halfWidth, platform.yMin - 18, halfWidth * 2, 20), warningSteps);
        }
    }

    public sealed class HorizontalPulsePattern : ITrapPattern
    {
        public TrapKind Kind => TrapKind.Pulse;
        public float ActiveTime => 0.19f;
        public float Cooldown => 1.23f;

        public bool TryTarget(RunnerState runner, Vector2[] trail, Rect[] platforms, out TrapTarget target)
        {
            float y = Mathf.Clamp(Mathf.Round(trail[trail.Length - 1].y - 7), 36, 155);
            target = new TrapTarget(new Rect(0, y - 6, Course.WorldLimit, 12), trail.Length);
            return true;
        }
    }

    public readonly struct TrapSector
    {
        public readonly int StartX;
        private readonly ITrapPattern[] rotation;
        public readonly bool HasMines;

        public TrapSector(int startX, params ITrapPattern[] rotation)
        {
            StartX = startX;
            this.rotation = rotation;
            HasMines = false;
            foreach (ITrapPattern pattern in rotation)
                HasMines |= pattern.Kind == TrapKind.Mine;
        }

        public int Count => rotation.Length;
        public ITrapPattern PatternAt(int shot) => rotation[shot % Count];
    }

    public sealed class CourseDefinition
    {
        public readonly string Name;
        public readonly Rect[] Platforms;
        public readonly float Width;
        public readonly Rect Exit;
        public readonly Vector2 Spawn;
        public readonly Vector2[] Checkpoints;
        public SurvivalDefinition Survival { get; internal set; }
        public BossLayoutData Boss { get; internal set; }
        internal DispatcherLayout Dispatcher { get; set; }
        internal FactoryLayout Factory { get; set; }
        internal ConveyorRoom Conveyor { get; set; }
        public int Index { get; internal set; }
        public float PracticeEnd { get; internal set; }
        public Vector2 UpperSign { get; internal set; }
        public Vector2 StairSign { get; internal set; }
        private readonly TrapSector[] sectors;

        public CourseDefinition(string name, Rect[] platforms, Rect exit, Vector2 spawn,
            Vector2[] checkpoints, params TrapSector[] sectors)
        {
            Name = name;
            Platforms = platforms;
            foreach (Rect platform in platforms)
                Width = Mathf.Max(Width, platform.xMax);
            Exit = exit;
            Spawn = spawn;
            Checkpoints = checkpoints;
            this.sectors = sectors;
        }

        public TrapSector SectorAt(float x)
        {
            for (int i = sectors.Length - 1; i > 0; i--)
            {
                if (x >= sectors[i].StartX)
                    return sectors[i];
            }

            return sectors[0];
        }
    }

    public static class Course
    {
        public const int WorldLimit = 2220;

        public const int SurvivalIndex = 4;
        public const int ChapterSize = 6;
        public const int Count = ChapterSize * 2;
        public const int ConveyorIndex = Count;
        public const int SortingIndex = 10;
        public const int DispatcherIndex = 11;
        public static bool IsFoundry(int index) => index >= ChapterSize && index < Count;
        private static readonly string[] SceneNames = { "Scanner", "LandingMines", "Pulse", "Relay", "Survival", "Core", "Beltworks", "Freight", "Liftshaft", "Transfer", "Sorting", "Dispatcher", "ConveyorLab" };
        private static readonly string[] Titles = { "SCANNER", "LANDING MINES", "PULSE", "RELAY", "SURVIVAL", "CORE", "BELTWORKS", "FREIGHT", "LIFTSHAFT", "TRANSFER", "SORTING", "DISPATCHER", "CONVEYOR LAB" };

        public static string SceneName(int index) => SceneNames[index];
        public static string ScenePath(int index) => $"Assets/{SceneName(index)}.unity";
        public static string DisplayName(int index) => Titles[index];

    }
}





















