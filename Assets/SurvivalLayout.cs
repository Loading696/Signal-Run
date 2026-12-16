using System;
using UnityEngine;

namespace SignalRun
{
    [Serializable]
    public sealed class DroneMarker
    {
        public Transform point;
        [Range(-1, 1)] public int flank;
        [Min(0)] public float firstAttackDelay;
    }

    public readonly struct ArenaDroneSpawn
    {
        public readonly Vector2 Position;
        public readonly int Flank;
        public readonly float Delay;

        public ArenaDroneSpawn(Vector2 position, int flank, float delay)
        {
            Position = position;
            Flank = flank;
            Delay = delay;
        }
    }

    public sealed class SurvivalDefinition
    {
        public readonly Vector2[] Checkpoints;
        public readonly Rect[] Gates;
        public readonly ArenaDroneSpawn[] Drones;
        public readonly float PlayableWidth;
        public readonly int WaveSeconds;

        public SurvivalDefinition(Vector2[] checkpoints, Rect[] gates, ArenaDroneSpawn[] drones, float playableWidth, int waveSeconds = SurvivalArena.WaveSeconds)
        {
            Checkpoints = checkpoints;
            Gates = gates;
            Drones = drones;
            PlayableWidth = playableWidth;
            WaveSeconds = waveSeconds;
        }
    }

    [DisallowMultipleComponent]
    public sealed class SurvivalLayout : MonoBehaviour
    {
        public const float PixelsPerUnit = SceneGeometry.PixelsPerUnit;

        [SerializeField] private Transform[] platforms;
        [SerializeField] private Transform rightWall;
        [SerializeField] private Transform[] checkpoints;
        [SerializeField] private Transform[] gates;
        [SerializeField] private DroneMarker[] drones;

        public CourseDefinition ReadCourse()
        {
            if (platforms == null || platforms.Length == 0 || !rightWall ||
                checkpoints == null || checkpoints.Length != 3 || gates == null || gates.Length != 2 ||
                drones == null || drones.Length != 2)
                throw new InvalidOperationException("Survival needs platforms, a right wall, three flags, two gates and two drones.");

            var geometry = new Rect[platforms.Length + 1];
            for (int i = 0; i < platforms.Length; i++)
                geometry[i] = SceneGeometry.Rectangle(transform, platforms[i]);
            geometry[platforms.Length] = SceneGeometry.Rectangle(transform, rightWall);
            var positions = Array.ConvertAll(checkpoints, marker => SceneGeometry.Point(transform, marker));
            var exits = Array.ConvertAll(gates, marker => SceneGeometry.Rectangle(transform, marker));
            var starts = Array.ConvertAll(drones, drone => new ArenaDroneSpawn(
                SceneGeometry.Point(transform, drone.point), drone.flank, drone.firstAttackDelay));
            var arena = new SurvivalDefinition(positions, exits, starts, geometry[platforms.Length].xMin);
            return new CourseDefinition("SURVIVAL", geometry, default, positions[0], Array.Empty<Vector2>(),
                new TrapSector(0, new VerticalBeamPattern())) { Index = Course.SurvivalIndex, Survival = arena };
        }

        private void OnDrawGizmos()
        {
            SceneGeometry.Boxes(platforms, new Color(0.25f, 0.82f, 0.86f));
            SceneGeometry.Box(rightWall, new Color(0.45f, 0.56f, 0.65f));
            SceneGeometry.Boxes(gates, new Color(1f, 0.72f, 0.29f));
            SceneGeometry.Points(checkpoints, new Color(0.32f, 1f, 0.56f));
            if (drones != null)
                foreach (DroneMarker drone in drones)
                    if (drone != null)
                        SceneGeometry.Mark(drone.point, new Color(0.82f, 0.44f, 1f));
        }
    }
}
