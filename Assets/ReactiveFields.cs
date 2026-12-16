using UnityEngine;

namespace SignalRun
{
    internal sealed class ReactiveFields
    {
        public const int ChargeTicks = 52;
        private const int ActiveTicks = 19;
        private const int CooldownTicks = 105;
        private readonly FactoryLayout factory;
        private readonly Vector2[] forecast = new Vector2[ChargeTicks];
        private readonly int[] activated;
        private readonly int[] previous;

        public ReactiveFields(FactoryLayout factory)
        {
            this.factory = factory;
            activated = new int[factory.Machines.Length];
            previous = new int[activated.Length];
            Reset();
        }

        private ReactiveFields(ReactiveFields original)
        {
            factory = original.factory;
            activated = (int[])original.activated.Clone();
            previous = new int[activated.Length];
        }

#if UNITY_EDITOR
        internal ReactiveFields Fork() => new ReactiveFields(this);
#endif

        public void Reset()
        {
            for (int i = 0; i < activated.Length; i++)
                activated[i] = previous[i] = -10000;
        }

        public TrapPhase Phase(int index, int tick)
        {
            int age = tick - activated[index];
            return age < ChargeTicks ? TrapPhase.Warning :
                age < ChargeTicks + ActiveTicks ? TrapPhase.Active : TrapPhase.Scanning;
        }

        public float Charge(int index, int tick) => Mathf.Clamp01((tick - activated[index]) / (float)ChargeTicks);
        public bool Changed(int index, int tick) => Phase(index, tick) != Phase(index, tick - 1) ||
            previous[index] != activated[index];

        public FactoryMachine? Step(RunnerState runner, Control input, Rect[] platforms, IMovementPredictor predictor)
        {
            int tick = runner.WorldTick;
            bool forecastReady = false;
            FactoryMachine? fatal = null;
            for (int i = 0; i < factory.Machines.Length; i++)
            {
                FactoryMachine machine = factory.Machines[i];
                if (!factory.Available(machine, tick))
                    continue;
                if (machine.Kind == MachineKind.Press && machine.Hits(runner.Bounds, tick))
                    fatal = machine;
                if (machine.Kind != MachineKind.Field)
                    continue;

                previous[i] = activated[i];
                if (Phase(i, tick) == TrapPhase.Active && machine.InField(runner.Bounds))
                    fatal = machine;
                if ((tick + i) % 8 != 0 || tick - activated[i] < ChargeTicks + ActiveTicks + CooldownTicks ||
                    Mathf.Abs(runner.Position.x - machine.Area.center.x) > machine.Area.width * 0.5f + 84)
                    continue;
                if (!forecastReady)
                {
                    predictor.Predict(runner, input.Direction, platforms, forecast, input.HoldJump);
                    forecastReady = true;
                }
                for (int frame = ChargeTicks - 11; frame < forecast.Length; frame++)
                    if (machine.InField(RunnerMotor.BodyAt(forecast[frame])))
                    {
                        activated[i] = tick;
                        break;
                    }
            }
            return fatal;
        }
    }
}
