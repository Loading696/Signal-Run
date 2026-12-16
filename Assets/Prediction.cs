using UnityEngine;

namespace SignalRun
{
    public interface IMovementPredictor
    {
        string Name { get; }

        // Record one position per step. Direction and jump hold are the current inputs.
        void Predict(RunnerState sample, int direction, Rect[] platforms, Vector2[] trail, bool holdJump = true);
    }

    public sealed class VelocityPredictor : IMovementPredictor
    {
        public string Name => "VELOCITY";

        public void Predict(RunnerState sample, int direction, Rect[] platforms, Vector2[] trail, bool holdJump = true)
        {
            if (sample.Conveyor == null && sample.Factory == null)
            {
                for (int step = 0; step < trail.Length; step++)
                    trail[step] = sample.Position + sample.Velocity * ((step + 1) * RunnerMotor.StepTime);
                return;
            }

            for (int step = 0; step < trail.Length; step++)
            {
                var velocity = sample.Velocity;
                int nextTick = sample.WorldTick + 1;
                Vector2 transport = sample.Factory != null ? sample.Factory.Transport(ref sample, nextTick) : Vector2.zero;
                transport.x += (sample.Conveyor?.Carry(sample, nextTick) ?? 0) * RunnerMotor.StepTime;
                sample.WorldTick = nextTick;
                sample.Position += velocity * RunnerMotor.StepTime + transport;
                trail[step] = sample.Position;
            }
        }
    }

    public sealed class SimulationPredictor : IMovementPredictor
    {
        public string Name => "SIMULATION";

        public void Predict(RunnerState sample, int direction, Rect[] platforms, Vector2[] trail, bool holdJump = true)
        {
            var heldInput = new Control(direction, false, holdJump);
            for (int step = 0; step < trail.Length; step++)
            {
                RunnerMotor.Step(ref sample, heldInput, platforms);
                trail[step] = sample.Position;
            }
        }
    }

    public readonly struct BenchmarkResult
    {
        public readonly string Name;
        public readonly float VelocityError;
        public readonly float SimulationError;

        public BenchmarkResult(string name, float velocityError, float simulationError)
        {
            Name = name;
            VelocityError = velocityError;
            SimulationError = simulationError;
        }
    }

    public static class PredictionBenchmark
    {
        // A fixed two-platform fixture makes benchmark numbers independent of scene edits.
        private static readonly Rect[] BenchmarkPlatforms = { new Rect(0, 147, 108, 40), new Rect(146, 132, 65, 16) };
        public static BenchmarkResult[] Run(IMovementPredictor velocity, IMovementPredictor simulation)
        {
            // Each recording is a sequence of direction inputs; jump is sampled just before lock.
            return new[]
            {
                Compare("START RUNNING", Grounded(34, 0), 1, Record(1, 1, TrapController.WarningSteps), velocity, simulation),
                Compare("BRAKE AFTER LOCK", Grounded(45, 100), 1, Record(1, 0, 15), velocity, simulation),
                Compare("REVERSE AFTER LOCK", Grounded(45, 100), 1, Record(1, -1, 10), velocity, simulation),
                Compare("JUMP INTO PLATFORM EDGE", Jumping(), 1, Record(1, 1, TrapController.WarningSteps), velocity, simulation)
            };
        }

        private static RunnerState Grounded(float x, float velocity) => new RunnerState
        {
            Position = new Vector2(x, 147),
            Velocity = new Vector2(velocity, 0),
            Grounded = true
        };

        private static RunnerState Jumping() => new RunnerState
        {
            Position = new Vector2(132, 131),
            Velocity = new Vector2(100, 100)
        };
        private static Control[] Record(int start, int end, int changeStep)
        {
            var inputs = new Control[TrapController.WarningSteps];
            for (int step = 0; step < inputs.Length; step++)
                inputs[step] = new Control(step < changeStep ? start : end, false);
            return inputs;
        }

        private static BenchmarkResult Compare(string name, RunnerState initial, int direction,
            Control[] recording, IMovementPredictor velocity, IMovementPredictor simulation)
        {
            var trail = new Vector2[recording.Length];
            velocity.Predict(initial, direction, BenchmarkPlatforms, trail);
            float velocityX = trail[trail.Length - 1].x;
            simulation.Predict(initial, direction, BenchmarkPlatforms, trail);
            float simulationX = trail[trail.Length - 1].x;

            var actual = initial;
            foreach (Control input in recording)
                RunnerMotor.Step(ref actual, input, BenchmarkPlatforms);
            return new BenchmarkResult(name, Mathf.Abs(actual.Position.x - velocityX),
                Mathf.Abs(actual.Position.x - simulationX));
        }
    }
}




