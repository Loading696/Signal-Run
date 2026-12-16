using System;
using UnityEngine;

namespace SignalRun
{
    internal enum MachineKind { Belt, Rail, Press, Field }

    [Serializable]
    internal sealed class MachineMarker
    {
        public MachineKind kind;
        public Transform area;
        public Transform destination;
        [Min(1)] public int period = 480;
        public int offset;
        public float speed = 60;
        [Range(0, 3)] public int wave;
    }

    internal readonly struct FactoryMachine
    {
        public readonly MachineKind Kind;
        public readonly Rect Area;
        public readonly Vector2 Travel;
        public readonly int Period;
        public readonly int Offset;
        public readonly float Speed;
        public readonly int Wave;

        public FactoryMachine(MachineKind kind, Rect area, Vector2 travel, int period, int offset, float speed, int wave)
        {
            Kind = kind;
            Area = area;
            Travel = travel;
            Period = Mathf.Max(120, period);
            Offset = offset;
            Speed = speed;
            Wave = wave;
        }

        public int Tick(int tick) => ((tick + Offset) % Period + Period) % Period;
        public bool Available(int wave) => Wave == 0 || Wave == wave + 1;
        public bool OnSurface(RunnerState runner, Rect surface) =>
            Mathf.Abs(runner.Position.y - surface.yMin) < 0.1f &&
            runner.Bounds.xMax > surface.xMin && runner.Bounds.xMin < surface.xMax;
        public bool BeltReversing(int tick) => Tick(tick) % (Period / 2) >= Period / 2 - 36;
        public int BeltDirection(int tick) => (Tick(tick) < Period / 2 ? 1 : -1) * (Speed < 0 ? -1 : 1);

        public float BeltSpeed(int tick)
        {
            int half = Period / 2;
            int local = Tick(tick) % half;
            float ramp = Mathf.Min(1, Mathf.Min(local, half - local) / 36f);
            return Mathf.Abs(Speed) * ramp * BeltDirection(tick);
        }

        public Rect PlatformAt(int tick)
        {
            int local = Tick(tick);
            float progress = Mathf.PingPong(2f * local / Period, 1);
            // Dwell at both loading docks.
            progress = Mathf.Clamp01((progress - 0.1f) / 0.8f);
            return new Rect(Area.position + Travel * progress, Area.size);
        }

        public TrapPhase Phase(int tick)
        {
            int local = Tick(tick);
            return local >= Period - 36 ? TrapPhase.Active :
                local >= Period - 101 ? TrapPhase.Warning : TrapPhase.Scanning;
        }

        public bool Hits(Rect body, int tick)
        {
            if (Phase(tick) != TrapPhase.Active)
                return false;
            if (Kind == MachineKind.Press)
                return Area.Overlaps(body);
            if (Kind != MachineKind.Field)
                return false;
            return InField(body);
        }

        public bool InField(Rect body)
        {
            Vector2 center = Area.center;
            var closest = new Vector2(Mathf.Clamp(center.x, body.xMin, body.xMax),
                Mathf.Clamp(center.y, body.yMin, body.yMax));
            return (closest - center).sqrMagnitude < Area.width * Area.width / 4;
        }
    }

    internal sealed class FactoryLayout
    {
        public readonly FactoryMachine[] Machines;
        private readonly int waveTicks;

        public FactoryLayout(FactoryMachine[] machines, int waveSeconds)
        {
            Machines = machines;
            waveTicks = waveSeconds * 120;
        }

        public bool Available(FactoryMachine machine, int tick) =>
            machine.Available(waveTicks == 0 ? 0 : Mathf.Min(2, tick / waveTicks));

        public Vector2 Transport(ref RunnerState runner, int nextTick)
        {
            if (!runner.Grounded || runner.Dropping)
            {
                runner.BeltSlot = 0;
                return Vector2.zero;
            }
            for (int i = 0; i < Machines.Length; i++)
            {
                FactoryMachine machine = Machines[i];
                if (!Available(machine, nextTick))
                    continue;
                if (machine.Kind == MachineKind.Belt && machine.OnSurface(runner, machine.Area))
                {
                    if (runner.BeltSlot != i + 1)
                    {
                        runner.BeltSlot = i + 1;
                        runner.BeltAge = 0;
                        runner.BeltInitialDirection = machine.BeltDirection(nextTick);
                        runner.BeltTargetDirection = TargetDirection(machine, runner.Position.x, nextTick);
                    }
                    runner.BeltAge++;
                    return Vector2.right * BeltSpeed(machine, runner, nextTick, i) * RunnerMotor.StepTime;
                }
                if (machine.Kind == MachineKind.Rail)
                {
                    Rect previous = machine.PlatformAt(nextTick - 1);
                    if (machine.OnSurface(runner, previous))
                    {
                        runner.BeltSlot = 0;
                        return machine.PlatformAt(nextTick).position - previous.position;
                    }
                }
            }
            runner.BeltSlot = 0;
            return Vector2.zero;
        }

        public const int BeltWindup = 48;

        public float BeltSpeed(FactoryMachine machine, RunnerState runner, int tick, int index)
        {
            float speed = machine.BeltSpeed(tick);
            if (runner.BeltSlot == index + 1)
            {
                float ramp = Mathf.Clamp01((runner.BeltAge - BeltWindup) / 22f);
                speed = runner.BeltAge < BeltWindup ? Mathf.Abs(machine.Speed) * runner.BeltInitialDirection *
                    (1 - 0.8f * runner.BeltAge / BeltWindup) : Mathf.Abs(machine.Speed) * runner.BeltTargetDirection * ramp;
            }
            return speed;
        }

        private int TargetDirection(FactoryMachine belt, float x, int tick)
        {
            float closest = float.PositiveInfinity;
            int direction = -belt.BeltDirection(tick);
            foreach (FactoryMachine press in Machines)
            {
                if (press.Kind != MachineKind.Press || !Available(press, tick) ||
                    Mathf.Abs(press.Area.yMax - belt.Area.yMin) > 2 ||
                    press.Area.center.x < belt.Area.xMin || press.Area.center.x > belt.Area.xMax)
                    continue;
                float dx = press.Area.center.x - x;
                if (Mathf.Abs(dx) >= closest)
                    continue;
                closest = Mathf.Abs(dx);
                direction = dx < 0 ? -1 : 1;
            }
            return direction;
        }

    }
}
