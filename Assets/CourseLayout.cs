using System;
using UnityEngine;

namespace SignalRun
{
    [Serializable]
    public sealed class TrapSectorMarker
    {
        public Transform start;
        public TrapKind[] sequence;
    }

    public sealed class BossLayoutData
    {
        public Rect[] Relays;
        public Rect[] CorePositions;
        public Rect[] Boosts;
        public Vector2[] Emitters;
        public float Width;
        public int HitsToWin = 3;
    }

    [DisallowMultipleComponent]
    public sealed class CourseLayout : MonoBehaviour
    {
        [SerializeField] private int levelIndex;
        [SerializeField] private Transform[] platforms;
        [SerializeField] private Transform spawn;
        [SerializeField] private Transform exit;
        [SerializeField] private Transform[] checkpoints;
        [SerializeField] private TrapSectorMarker[] sectors;
        [SerializeField] private Transform practiceEnd;
        [SerializeField] private Transform upperSign;
        [SerializeField] private Transform stairSign;
        [SerializeField] private Transform[] relays;
        [SerializeField] private Transform[] corePositions;
        [SerializeField] private Transform[] boosts;
        [SerializeField] private Transform[] emitters;

        [SerializeField] private Transform conveyor;
        [SerializeField] private Transform press;

        [SerializeField] private MachineMarker[] machines;
        [SerializeField] private Transform[] arenaGates;
        [SerializeField] private Transform[] dispatcherStops;
        [SerializeField] private Transform[] batteries;
        [SerializeField] private Transform crusher;
        [SerializeField] private Transform batterySocket;
        [SerializeField] private DroneMarker[] arenaDrones;

        public int LevelIndex => levelIndex;

        public CourseDefinition ReadCourse()
        {
            if (platforms == null || platforms.Length == 0 || !spawn ||
                checkpoints == null || sectors == null || sectors.Length == 0 ||
                (levelIndex != 5 && levelIndex != Course.DispatcherIndex && levelIndex != Course.SortingIndex && !exit))
                throw new InvalidOperationException($"{name}: assign the scene's floor, start, exit and trap sectors.");

            var geometry = Array.ConvertAll(platforms, marker => SceneGeometry.Rectangle(transform, marker));
            var flags = Array.ConvertAll(checkpoints, marker => SceneGeometry.Point(transform, marker));
            var schedule = Array.ConvertAll(sectors, marker =>
                new TrapSector(Mathf.RoundToInt(SceneGeometry.Point(transform, marker.start).x),
                    Array.ConvertAll(marker.sequence, Pattern)));
            Array.Sort(schedule, (a, b) => a.StartX.CompareTo(b.StartX));
            var course = new CourseDefinition(Course.DisplayName(levelIndex), geometry,
                exit ? SceneGeometry.Rectangle(transform, exit) : default, SceneGeometry.Point(transform, spawn),
                levelIndex == Course.SortingIndex ? Array.Empty<Vector2>() : flags, schedule) { Index = levelIndex };
            if (levelIndex == Course.ConveyorIndex)
                course.Conveyor = new ConveyorRoom(SceneGeometry.Rectangle(transform, conveyor),
                    SceneGeometry.Rectangle(transform, press));
            if (levelIndex == 0)
            {
                course.PracticeEnd = SceneGeometry.Point(transform, practiceEnd).x;
                course.UpperSign = SceneGeometry.Point(transform, upperSign);
                course.StairSign = SceneGeometry.Point(transform, stairSign);
            }
            if (Course.IsFoundry(levelIndex))
            {
                if (machines == null || machines.Length == 0)
                    throw new InvalidOperationException($"{name}: assign the foundry machinery.");
                course.Factory = new FactoryLayout(Array.ConvertAll(machines, ReadMachine),
                    levelIndex == Course.SortingIndex ? SurvivalArena.WaveSeconds : 0);
            }
            if (levelIndex == Course.SortingIndex)
            {
                if (flags.Length != 1 || arenaGates?.Length != 2 || arenaDrones?.Length != 2)
                    throw new InvalidOperationException("Sorting requires one checkpoint, two gates and two drones.");
                course.Survival = new SurvivalDefinition(flags,
                    Array.ConvertAll(arenaGates, marker => SceneGeometry.Rectangle(transform, marker)),
                    Array.ConvertAll(arenaDrones, drone => new ArenaDroneSpawn(
                        SceneGeometry.Point(transform, drone.point), drone.flank, drone.firstAttackDelay)),
                    course.Width - 5, 20);
            }
            if (levelIndex == Course.DispatcherIndex)
            {
                if (dispatcherStops?.Length != 3 || batteries?.Length != 2 || !crusher || !batterySocket)
                    throw new InvalidOperationException("Dispatcher needs three stops, two battery drops and the crusher.");
                course.Dispatcher = new DispatcherLayout(
                    Array.ConvertAll(dispatcherStops, marker => SceneGeometry.Point(transform, marker)),
                    Array.ConvertAll(batteries, marker => SceneGeometry.Point(transform, marker)),
                    SceneGeometry.Rectangle(transform, crusher), SceneGeometry.Point(transform, batterySocket));
            }
            if (levelIndex == 5)
            {
                if (relays?.Length != 3 || corePositions?.Length != 3 || boosts?.Length < 2 || emitters?.Length != 2)
                    throw new InvalidOperationException("Core needs three relays, three core positions, at least two boosts and two emitters.");
                course.Boss = new BossLayoutData
                {
                    Relays = Array.ConvertAll(relays, marker => SceneGeometry.Rectangle(transform, marker)),
                    CorePositions = Array.ConvertAll(corePositions, marker => SceneGeometry.Rectangle(transform, marker)),
                    Boosts = Array.ConvertAll(boosts, marker => SceneGeometry.Rectangle(transform, marker)),
                    Emitters = Array.ConvertAll(emitters, marker => SceneGeometry.Point(transform, marker)),
                    Width = course.Width - 8
                };
            }
            return course;
        }

        private FactoryMachine ReadMachine(MachineMarker machine)
        {
            Rect area = SceneGeometry.Rectangle(transform, machine.area);
            Vector2 travel = machine.destination ? SceneGeometry.Point(transform, machine.destination) - area.center : Vector2.zero;
            return new FactoryMachine(machine.kind, area, travel, machine.period, machine.offset, machine.speed, machine.wave);
        }

        private static ITrapPattern Pattern(TrapKind kind) => kind switch
        {
            TrapKind.Mine => new LandingMinePattern(),
            TrapKind.Pulse => new HorizontalPulsePattern(),
            _ => new VerticalBeamPattern()
        };

        private void OnDrawGizmos()
        {
            SceneGeometry.Box(conveyor, Color.yellow);
            SceneGeometry.Box(press, Color.red);
            if (machines != null)
                foreach (MachineMarker machine in machines)
                {
                    if (machine == null)
                        continue;
                    SceneGeometry.Box(machine.area, machine.kind == MachineKind.Field ? Color.magenta : Color.yellow);
                    if (machine.area && machine.destination)
                    {
                        Gizmos.color = Color.yellow;
                        Gizmos.DrawLine(machine.area.position, machine.destination.position);
                    }
                }
            SceneGeometry.Boxes(arenaGates, Color.yellow);
            SceneGeometry.Points(dispatcherStops, Color.magenta);
            SceneGeometry.Points(batteries, Color.yellow);
            SceneGeometry.Box(crusher, Color.red);
            SceneGeometry.Mark(batterySocket, Color.green);
            SceneGeometry.Boxes(platforms, new Color(0.25f, 0.82f, 0.86f));
            SceneGeometry.Box(exit, new Color(1f, 0.72f, 0.29f));
            SceneGeometry.Points(checkpoints, new Color(0.32f, 1f, 0.56f));
            SceneGeometry.Mark(spawn, Color.white);
            SceneGeometry.Mark(practiceEnd, Color.cyan);
            SceneGeometry.Mark(upperSign, Color.yellow);
            SceneGeometry.Mark(stairSign, Color.yellow);
            if (sectors != null)
                foreach (TrapSectorMarker sector in sectors)
                    if (sector != null)
                        SceneGeometry.Mark(sector.start, new Color(0.79f, 0.48f, 1f));
            SceneGeometry.Boxes(relays, Color.magenta);
            SceneGeometry.Boxes(corePositions, new Color(1f, 0.38f, 0.49f));
            SceneGeometry.Boxes(boosts, Color.yellow);
            SceneGeometry.Points(emitters, new Color(1f, 0.55f, 0.22f));
        }
    }

    internal static class SceneGeometry
    {
        public const float PixelsPerUnit = 16;

        public static Vector2 Point(Transform root, Transform marker)
        {
            if (!marker)
                throw new InvalidOperationException($"{root.name}: an authoring marker is unassigned.");
            Vector3 local = root.InverseTransformPoint(marker.position);
            return new Vector2(Mathf.Round(local.x * PixelsPerUnit), Mathf.Round(-local.y * PixelsPerUnit));
        }

        public static Rect Rectangle(Transform root, Transform marker)
        {
            if (!marker)
                throw new InvalidOperationException($"{root.name}: a rectangle marker is unassigned.");
            Vector3 a = root.InverseTransformPoint(marker.TransformPoint(new Vector3(-0.5f, -0.5f)));
            Vector3 b = root.InverseTransformPoint(marker.TransformPoint(new Vector3(0.5f, 0.5f)));
            return Rect.MinMaxRect(Mathf.Round(Mathf.Min(a.x, b.x) * PixelsPerUnit),
                Mathf.Round(-Mathf.Max(a.y, b.y) * PixelsPerUnit),
                Mathf.Round(Mathf.Max(a.x, b.x) * PixelsPerUnit),
                Mathf.Round(-Mathf.Min(a.y, b.y) * PixelsPerUnit));
        }

        public static void Boxes(Transform[] items, Color color)
        {
            if (items == null)
                return;
            foreach (Transform item in items)
                Box(item, color);
        }

        public static void Points(Transform[] items, Color color)
        {
            if (items == null)
                return;
            foreach (Transform item in items)
                Mark(item, color);
        }

        public static void Box(Transform marker, Color color)
        {
            if (!marker)
                return;
            Gizmos.matrix = marker.localToWorldMatrix;
            Gizmos.color = new Color(color.r, color.g, color.b, 0.24f);
            Gizmos.DrawCube(Vector3.zero, new Vector3(1, 1, 0.03f));
            Gizmos.color = color;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(1, 1, 0.03f));
            Gizmos.matrix = Matrix4x4.identity;
        }

        public static void Mark(Transform marker, Color color)
        {
            if (!marker)
                return;
            Gizmos.color = color;
            Gizmos.DrawWireSphere(marker.position, 0.30f);
            Gizmos.DrawLine(marker.position, marker.position + Vector3.up * 0.72f);
        }
    }
}
