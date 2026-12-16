using UnityEngine;

namespace SignalRun
{
    // World and movement use pixels. Positive Y points down.
    public readonly struct Control
    {
        public readonly int Direction;
        public readonly bool Jump;
        public readonly bool HoldJump;
        public readonly bool Drop;
        public readonly bool Activate;

        public Control(int direction, bool jump, bool holdJump = true, bool drop = false, bool activate = false)
        {
            Direction = direction;
            Jump = jump;
            HoldJump = holdJump;
            Drop = drop;
            Activate = activate;
        }
    }

    public struct RunnerState
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public bool Grounded;
        public bool PassThroughPlatforms;
        public bool Dropping;
        public float DropFloor;
        public float JumpBuffer;
        public float CoyoteTime;
        internal ConveyorRoom Conveyor;
        internal FactoryLayout Factory;
        internal int BeltSlot, BeltAge, BeltInitialDirection, BeltTargetDirection;
        internal int WorldTick;
        public Rect Bounds => RunnerMotor.BodyAt(Position);
    }

    public static class RunnerMotor
    {
        public const int StepsPerSecond = 120;
        public const float StepTime = 1f / StepsPerSecond;
        private const float ReleasedJumpSpeed = -112f;
        public static Rect BodyAt(Vector2 p) => new Rect(p.x - 5, p.y - 14, 10, 14);

        public static void Step(ref RunnerState runner, Control control, Rect[] platforms)
        {
            runner.JumpBuffer = control.Jump && !control.Drop ? 0.11f : Mathf.Max(0, runner.JumpBuffer - StepTime);
            runner.CoyoteTime = runner.Grounded ? 0.085f : Mathf.Max(0, runner.CoyoteTime - StepTime);
            if (control.Drop && runner.Grounded && runner.PassThroughPlatforms)
            {
                foreach (Rect platform in platforms)
                {
                    if (platform.height > 9 || Mathf.Abs(runner.Position.y - platform.yMin) > 0.1f ||
                        runner.Bounds.xMax <= platform.xMin || runner.Bounds.xMin >= platform.xMax)
                        continue;

                    runner.Dropping = true;
                    runner.DropFloor = platform.yMin;
                    runner.Velocity.y = 48;
                    runner.CoyoteTime = 0;
                    runner.JumpBuffer = 0;
                    break;
                }
            }
            if (control.Drop && runner.Grounded && !runner.Dropping && runner.Factory != null)
                foreach (FactoryMachine machine in runner.Factory.Machines)
                {
                    if ((machine.Kind != MachineKind.Rail && machine.Kind != MachineKind.Belt) || !runner.Factory.Available(machine, runner.WorldTick) ||
                        !machine.OnSurface(runner, machine.PlatformAt(runner.WorldTick)))
                        continue;
                    runner.Dropping = true;
                    runner.DropFloor = runner.Position.y;
                    runner.Velocity.y = 48;
                    runner.CoyoteTime = 0;
                    runner.JumpBuffer = 0;
                    break;
                }
            runner.Velocity.x = Mathf.MoveTowards(runner.Velocity.x, control.Direction * 100f,
                (control.Direction == 0 ? 1050f : 850f) * StepTime);
            if (runner.JumpBuffer > 0 && runner.CoyoteTime > 0)
            {
                runner.Velocity.y = -207;
                runner.CoyoteTime = 0;
                runner.JumpBuffer = 0;
            }

            if (!control.HoldJump && runner.Velocity.y < ReleasedJumpSpeed)
                runner.Velocity.y = ReleasedJumpSpeed;

            runner.Velocity.y = Mathf.Min(runner.Velocity.y + 560 * StepTime, 280);
            int nextTick = runner.WorldTick + 1;
            Vector2 transport = runner.Factory != null ? runner.Factory.Transport(ref runner, nextTick) : Vector2.zero;
            float carry = runner.Conveyor?.Carry(runner, nextTick) ?? transport.x / StepTime;
            runner.WorldTick = nextTick;
            runner.Position.y += transport.y;
            MoveAxis(ref runner, platforms, true, carry);
            runner.Grounded = false;
            MoveAxis(ref runner, platforms, false);
            if (runner.Dropping && runner.Position.y > runner.DropFloor + 1)
                runner.Dropping = false;
            runner.Position.x = Mathf.Clamp(runner.Position.x, 5, Course.WorldLimit - 5);
        }

        private static void MoveAxis(ref RunnerState runner, Rect[] platforms, bool horizontal, float carry = 0)
        {
            int axis = horizontal ? 0 : 1;
            float speed = runner.Velocity[axis] + carry;
            float previousY = runner.Position.y;
            runner.Position[axis] += speed * StepTime;
            foreach (Rect platform in platforms)
            {
                if (runner.PassThroughPlatforms && platform.height <= 9 &&
                    (horizontal || speed <= 0 || previousY > platform.yMin ||
                        (runner.Dropping && runner.DropFloor == platform.yMin)))
                    continue;
                if (!runner.Bounds.Overlaps(platform))
                    continue;

                if (horizontal)
                    runner.Position.x = speed > 0 ? platform.xMin - 5 : platform.xMax + 5;
                else
                {
                    runner.Position.y = speed > 0 ? platform.yMin : platform.yMax + 14;
                    runner.Grounded = speed > 0;
                }
                runner.Velocity[axis] = 0;
            }

            if (horizontal || speed <= 0 || runner.Factory == null)
                return;
            foreach (FactoryMachine machine in runner.Factory.Machines)
            {
                if ((machine.Kind != MachineKind.Rail && machine.Kind != MachineKind.Belt) || !runner.Factory.Available(machine, runner.WorldTick))
                    continue;
                Rect platform = machine.PlatformAt(runner.WorldTick);
                Rect previousPlatform = machine.PlatformAt(runner.WorldTick - 1);
                if ((runner.Dropping && Mathf.Abs(runner.DropFloor - previousPlatform.yMin) < 3) ||
                    previousY > Mathf.Max(platform.yMin, previousPlatform.yMin) + 0.1f ||
                    runner.Position.y < platform.yMin ||
                    runner.Bounds.xMax <= platform.xMin || runner.Bounds.xMin >= platform.xMax)
                    continue;
                runner.Position.y = platform.yMin;
                runner.Velocity.y = 0;
                runner.Grounded = true;
            }
        }
    }

    public enum TrapPhase { Scanning, Warning, Active }

    public sealed class TrapController
    {
        public const float WarningTime = 0.48f;
        public static readonly int WarningSteps = Mathf.RoundToInt(WarningTime / RunnerMotor.StepTime);
        private readonly CourseDefinition level;
        private ITrapPattern lockedPattern;
        private int sectorStart = -1;
        private int nextShot;
        public const float GroundMineInterval = 2.8f;
        private static readonly int GroundMineSteps = Mathf.RoundToInt(GroundMineInterval / RunnerMotor.StepTime);
        private int groundedSteps;
        public bool GroundMine { get; private set; }
        public TrapKind LockedKind => lockedPattern?.Kind ?? TrapKind.Beam;
        private bool practiceAvailable;
        public bool PracticePendingOrLive => practiceAvailable || (PracticeShot && Phase != TrapPhase.Scanning);
        public bool PracticeShot { get; private set; }
        private Vector2[] trail = new Vector2[WarningSteps];
        private Vector2[] candidate = new Vector2[WarningSteps];
        public IMovementPredictor Predictor { get; set; }
        public string LockedPredictor { get; private set; }
        public System.Collections.Generic.IReadOnlyList<Vector2> Trail => trail;
        public Vector2? PositionAtFire { get; private set; }
        public bool HitAtFire { get; private set; }
        private int remaining;
        public TrapPhase Phase { get; private set; }
        public float Remaining => remaining * RunnerMotor.StepTime;
        public Rect TargetArea { get; private set; }
        public float TargetX => TargetArea.center.x;
        public float WarningDuration { get; private set; }
        public bool Hits(Rect body) => Phase == TrapPhase.Active && !PracticeShot && body.Overlaps(TargetArea);

        public TrapController(IMovementPredictor predictor, CourseDefinition level)
        {
            Predictor = predictor;
            this.level = level;
        }

#if UNITY_EDITOR
        internal TrapController ForkForVerification()
        {
            var copy = (TrapController)MemberwiseClone();
            copy.trail = (Vector2[])trail.Clone();
            copy.candidate = (Vector2[])candidate.Clone();
            return copy;
        }
#endif

        public void Reset(bool atStart = false)
        {
            practiceAvailable = atStart;
            sectorStart = -1;
            nextShot = 0;
            groundedSteps = 0;
            PracticeShot = false;
            Enter(TrapPhase.Scanning, atStart ? 0.48f : 1.18f);
        }
        public void Step(RunnerState runner, int direction, Rect[] platforms, bool holdJump = true, TrapSector? overrideSector = null, bool allowLock = true)
        {
            TrapSector sector = overrideSector ?? level.SectorAt(runner.Position.x);
            if (sector.HasMines && runner.Grounded && groundedSteps < GroundMineSteps)
                groundedSteps++;
            if (--remaining > 0)
                return;

            switch (Phase)
            {
                case TrapPhase.Scanning:
                    if (!allowLock)
                    {
                        remaining = 1;
                        break;
                    }
                    if (sector.StartX != sectorStart)
                    {
                        sectorStart = sector.StartX;
                        nextShot = 0;
                    }

                    ITrapPattern pattern = sector.PatternAt(nextShot);
                    bool groundMine = pattern.Kind == TrapKind.Mine && runner.Grounded;
                    if (groundMine && groundedSteps < GroundMineSteps)
                    {
                        NextScan(sector);
                        break;
                    }

                    Predictor.Predict(runner, direction, platforms, candidate, holdJump);
                    if (!pattern.TryTarget(runner, candidate, platforms, out TrapTarget target))
                    {
                        NextScan(sector);
                        break;
                    }

                    lockedPattern = pattern;
                    GroundMine = groundMine;
                    if (groundMine)
                        groundedSteps = 0;
                    nextShot = (nextShot + 1) % sector.Count;
                    (trail, candidate) = (candidate, trail);
                    PracticeShot = practiceAvailable && runner.Position.x < level.PracticeEnd;
                    practiceAvailable = false;
                    LockedPredictor = Predictor.Name;
                    PositionAtFire = null;
                    TargetArea = target.Area;
                    WarningDuration = target.WarningSteps * RunnerMotor.StepTime;
                    Enter(TrapPhase.Warning, WarningDuration);
                    break;
                case TrapPhase.Warning:
                    Enter(TrapPhase.Active, lockedPattern.ActiveTime);
                    PositionAtFire = runner.Position;
                    HitAtFire = Hits(runner.Bounds);
                    break;
                case TrapPhase.Active:
                    Enter(TrapPhase.Scanning, lockedPattern.Cooldown);
                    break;
            }
        }

        private void NextScan(TrapSector sector)
        {
            nextShot = (nextShot + 1) % sector.Count;
            Enter(TrapPhase.Scanning, 0.075f);
        }

        private void Enter(TrapPhase phase, float duration)
        {
            Phase = phase;
            remaining = Mathf.RoundToInt(duration / RunnerMotor.StepTime);
        }
    }

    public sealed class Checkpoint
    {
        public Vector2 Spawn { get; }
        public bool Reached { get; private set; }

        public Checkpoint(Vector2 spawn) => Spawn = spawn;

        public void Observe(RunnerState runner)
        {
            if (runner.Grounded && Mathf.Abs(runner.Position.x - Spawn.x) < 14 &&
                Mathf.Abs(runner.Position.y - Spawn.y) < 2)
                Reached = true;
        }

        public void Reset() => Reached = false;
    }

    public sealed class LevelRun
    {
        public const float RespawnDuration = 0.20f;
        private static readonly int RespawnSteps = Mathf.RoundToInt(RespawnDuration / RunnerMotor.StepTime);
        private int respawnStepsRemaining;
        public CourseDefinition Level { get; }
        public TrapController Trap { get; }
        public Checkpoint[] Checkpoints { get; }
        public Checkpoint Checkpoint => Checkpoints[0];
        public Checkpoint FinalCheckpoint => Checkpoints[Checkpoints.Length - 1];
        public Checkpoint LatestCheckpoint { get; private set; }
        public RunnerState Runner { get; private set; }
        public int Attempts => Deaths + 1;
        public int Deaths { get; private set; }
        public bool Finished { get; private set; }
        private int elapsedSteps;
        public float Elapsed => elapsedSteps / (float)RunnerMotor.StepsPerSecond;
        public float RespawnDelay => respawnStepsRemaining * RunnerMotor.StepTime;
        public int Facing { get; private set; } = 1;

        internal bool DebugShield, DebugAirJump;
        internal int WorldTick => Runner.WorldTick;
        internal FactoryMachine? FatalMachine { get; private set; }
        internal bool HitByPress { get; private set; }
        public SurvivalArena Survival { get; }
        public BossEncounter Boss { get; }
        internal DispatcherChase Dispatcher { get; }
        internal ReactiveFields Fields { get; }
        public Rect Exit => Survival?.Exit ?? Level.Exit;

        public LevelRun(IMovementPredictor predictor = null, CourseDefinition level = null, int? encounterSeed = null)
        {
            Level = level ?? throw new System.ArgumentNullException(nameof(level));
            Trap = new TrapController(predictor ?? new SimulationPredictor(), Level);
            Checkpoints = System.Array.ConvertAll(Level.Checkpoints, point => new Checkpoint(point));
            if (Level.Survival != null)
                Survival = new SurvivalArena(Level.Survival);
            if (Level.Boss != null)
                Boss = new BossEncounter(Level.Boss, encounterSeed);
            if (Level.Dispatcher != null)
                Dispatcher = new DispatcherChase(Level.Dispatcher);
            if (Level.Factory != null)
                Fields = new ReactiveFields(Level.Factory);
            Spawn();
        }

        public void Step(Control input)
        {
            if (Finished)
                return;

            elapsedSteps++;
            if (respawnStepsRemaining > 0)
            {
                if (--respawnStepsRemaining == 0)
                    Spawn();
                return;
            }

            if (input.Direction != 0)
                Facing = input.Direction;
            var runner = Runner;
            if (DebugAirJump && input.Jump && !input.Drop && !runner.Grounded)
                runner.Grounded = true;
            if (Boss != null && Boss.HasCharge && input.Jump && !runner.Grounded && runner.CoyoteTime <= 0)
            {
                Boss.SpendCharge();
                runner.Velocity.y = -207;
                runner.JumpBuffer = 0;
                input = new Control(input.Direction, false, input.HoldJump, activate: input.Activate);
            }
            RunnerMotor.Step(ref runner, input, Level.Platforms);
            Runner = runner;
            bool danger;
            if (Survival != null)
                danger = Survival.Step(Runner, input, Level.Platforms, Trap);
            else if (Dispatcher != null)
                danger = Dispatcher.Step(Runner, input);
            else if (Boss != null)
                danger = Boss.Step(Runner, input, Level.Platforms, Trap.Predictor);
            else
            {
                Trap.Step(Runner, input.Direction, Level.Platforms, input.HoldJump);
                danger = Trap.Hits(Runner.Bounds);
            }

            if (Dispatcher?.Defeated == true || Boss?.Defeated == true)
            {
                Finished = true;
                return;
            }

            HitByPress = !danger && Level.Conveyor != null &&
                Level.Conveyor.PressPhase(WorldTick) == TrapPhase.Active && Runner.Bounds.Overlaps(Level.Conveyor.Press);
            FactoryMachine? impact = Fields?.Step(Runner, input, Level.Platforms, Trap.Predictor);
            FatalMachine = danger ? null : impact;
            if (Runner.Position.y > 202 || Dispatcher?.PlayerCrushed == true ||
                !DebugShield && (danger || HitByPress || FatalMachine.HasValue))
            {
                Deaths++;
                respawnStepsRemaining = RespawnSteps;
                return;
            }

            foreach (Checkpoint checkpoint in Checkpoints)
            {
                checkpoint.Observe(Runner);
                if (checkpoint.Reached)
                    LatestCheckpoint = checkpoint;
            }
            Finished = Boss == null && Dispatcher == null && (Survival == null || Survival.Escaping) && Runner.Bounds.Overlaps(Exit);
        }

        private void Spawn()
        {
            Vector2 spawn = Dispatcher?.RespawnPoint ?? Survival?.CheckpointSpawn ?? LatestCheckpoint?.Spawn ?? Level.Spawn;
            Survival?.RestartWave();
            Boss?.ResetAfterDeath();
            Dispatcher?.Reset();
            Fields?.Reset();
            Runner = new RunnerState
            {
                Position = spawn,
                Conveyor = Level.Conveyor,
                Factory = Level.Factory,
                WorldTick = Survival?.WorldTick ?? 0,
                Grounded = true,
                PassThroughPlatforms = Survival != null || Boss != null || Level.Factory != null
            };
            Trap.Reset(Level.Index == 0 && LatestCheckpoint == null);
            Facing = 1;
        }
    }
}


















