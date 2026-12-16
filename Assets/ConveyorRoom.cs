using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace SignalRun
{
    internal sealed class ConveyorRoom
    {
        public readonly Rect Belt;
        public readonly Rect Press;
        public const int HalfCycle = 240;
        private const int Slowdown = 42;

        public ConveyorRoom(Rect belt, Rect press)
        {
            Belt = belt;
            Press = press;
        }

        public int Direction(int tick) => tick / HalfCycle % 2 == 0 ? 1 : -1;
        public bool Reversing(int tick) => tick % HalfCycle >= HalfCycle - Slowdown;

        public float Speed(int tick)
        {
            int phase = tick % HalfCycle;
            float ramp = Mathf.Min(1, Mathf.Min(phase, HalfCycle - phase) / (float)Slowdown);
            return Direction(tick) * 47 * ramp;
        }

        public float Carry(RunnerState runner, int tick) =>
            runner.Grounded && Mathf.Abs(runner.Position.y - Belt.yMin) < 0.1f &&
                runner.Position.x >= Belt.xMin && runner.Position.x < Belt.xMax ? Speed(tick) : 0;

        public TrapPhase PressPhase(int tick)
        {
            int phase = tick % HalfCycle;
            return phase >= 174 && phase < 207 ? TrapPhase.Active :
                phase >= 116 && phase < 174 ? TrapPhase.Warning : TrapPhase.Scanning;
        }
    }
}
