using UnityEngine;

namespace SignalRun
{
    internal static class EncounterClock
    {
        public static int Ticks(float seconds) => Mathf.RoundToInt(seconds / RunnerMotor.StepTime);
    }

    public sealed class ArenaDrone
    {
        private readonly int flank;
        private readonly float arenaWidth;
        private readonly bool closeQuarters;
        private readonly Vector2[] trail = new Vector2[36];
        private Vector2 interception;
        private int refresh;
        private int idleTicks;
        private int remaining;
        public Vector2 Position { get; private set; }
        public Vector2 Target { get; private set; }
        public TrapPhase Phase { get; private set; }
        internal int ChargeTicks => remaining;
        public Rect Body => new Rect(Position.x - 7, Position.y - 5, 14, 10);

        public ArenaDrone(ArenaDroneSpawn start, float arenaWidth, bool closeQuarters = false)
        {
            Position = start.Position;
            flank = start.Flank;
            this.arenaWidth = arenaWidth;
            this.closeQuarters = closeQuarters;
            remaining = EncounterClock.Ticks(start.Delay);
        }

        public bool Step(RunnerState runner, Control input, Rect[] platforms,
            IMovementPredictor predictor, bool mayCharge)
        {
            idleTicks = input.Direction == 0 && runner.Grounded && Mathf.Abs(runner.Velocity.x) < 15 ? Mathf.Min(80, idleTicks + 1) : 0;
            bool quickAttack = closeQuarters || idleTicks >= 80;
            if (Phase == TrapPhase.Scanning)
            {
                if (--refresh <= 0)
                {
                    predictor.Predict(runner, input.Direction, platforms, trail, input.HoldJump);
                    interception = Clamp(trail[trail.Length - 1] + new Vector2(flank * 21, -7 + flank * 13));
                    refresh = EncounterClock.Ticks(0.13f);
                }

                Position = Vector2.MoveTowards(Position, interception, (flank > 0 ? 50 : 54) * RunnerMotor.StepTime);
                bool near = quickAttack && Vector2.Distance(Position, runner.Position + new Vector2(0, -7)) < 47;
                remaining = Mathf.Max(0, remaining - (near ? 3 : 1));
                if (mayCharge && remaining == 0)
                {
                    Vector2 aim = Clamp(trail[trail.Length - 1] - new Vector2(0, 7));
                    float reach = Vector2.Distance(Position, aim);
                    if (reach >= (quickAttack ? 0 : 38) && reach <= 138)
                    {
                        Target = Clamp(Position + Vector2.ClampMagnitude(aim - Position, 112));
                        Phase = TrapPhase.Warning;
                        remaining = EncounterClock.Ticks(quickAttack && reach < 44 ? 0.32f : 0.56f);
                    }
                }
            }
            else if (Phase == TrapPhase.Warning && --remaining <= 0)
            {
                Phase = TrapPhase.Active;
            }
            else if (Phase == TrapPhase.Active)
            {
                Position = Vector2.MoveTowards(Position, Target, 195 * RunnerMotor.StepTime);
                if (Body.Overlaps(runner.Bounds))
                    return true;

                if (Position == Target)
                {
                    Phase = TrapPhase.Scanning;
                    remaining = EncounterClock.Ticks(1.70f);
                }
            }

            return false;
        }

        private Vector2 Clamp(Vector2 point) =>
            new Vector2(Mathf.Clamp(point.x, 16, arenaWidth - 16), Mathf.Clamp(point.y, 36, 140));
    }

    public sealed class SurvivalArena
    {
        public const int WaveSeconds = 20;
        public const int Duration = WaveSeconds * 3;
        private int WaveTicks => EncounterClock.Ticks(definition.WaveSeconds);
        public int SecondsPerWave => definition.WaveSeconds;
        internal int WorldTick => ticks;
        private readonly SurvivalDefinition definition;
        private readonly TrapSector[] waves =
        {
            new TrapSector(0, new VerticalBeamPattern()),
            new TrapSector(1, new LandingMinePattern()),
            new TrapSector(2, new HorizontalPulsePattern())
        };
        private int ticks;
        public ArenaDrone[] Drones { get; private set; }
        public bool Escaping => ticks >= WaveTicks * waves.Length;
        public float Remaining => Mathf.Max(0, (WaveTicks * waves.Length - ticks) * RunnerMotor.StepTime);
        public int Wave => Mathf.Min(waves.Length - 1, ticks / WaveTicks);
        public Vector2 CheckpointSpawn => definition.Checkpoints[Mathf.Min(Wave, definition.Checkpoints.Length - 1)];
        public float WaveRemaining => Escaping ? 0 : (WaveTicks - ticks % WaveTicks) * RunnerMotor.StepTime;
        public Rect Exit { get; private set; }
        public Rect[] Gates => definition.Gates;

        public SurvivalArena(SurvivalDefinition definition) => this.definition = definition;

        public void RestartWave()
        {
            ticks = Wave * WaveTicks;
            Exit = default;
            Drones = System.Array.ConvertAll(definition.Drones, start => new ArenaDrone(start, definition.PlayableWidth, definition.Checkpoints.Length == 1));
        }

        public bool Step(RunnerState runner, Control input, Rect[] platforms, TrapController trap)
        {
            bool escapeWasOpen = Escaping;
            ticks++;
            if (!escapeWasOpen && Escaping)
                Exit = Mathf.Abs(runner.Position.x - Gates[0].center.x) <=
                    Mathf.Abs(runner.Position.x - Gates[1].center.x) ? Gates[1] : Gates[0];
            bool hasAttack = Drones[0].Phase != TrapPhase.Scanning || Drones[1].Phase != TrapPhase.Scanning;
            bool useScanner = !Escaping && definition.Checkpoints.Length > 1;
            if (useScanner)
                trap.Step(runner, input.Direction, platforms, input.HoldJump, waves[Wave], !hasAttack);

            bool danger = useScanner && trap.Hits(runner.Bounds);
            hasAttack |= useScanner && trap.Phase != TrapPhase.Scanning;
            foreach (ArenaDrone drone in Drones)
            {
                danger |= drone.Step(runner, input, platforms, trap.Predictor, !hasAttack);
                hasAttack |= drone.Phase != TrapPhase.Scanning;
            }
            return danger;
        }
    }

    public sealed class BossEncounter
    {
        private const float ChargeTime = 0.60f;
        private const float ShieldChargeTime = 0.50f;
        private readonly BossLayoutData layout;
        private readonly System.Random random;
        private int pickupIndex = -1;
        private int primedRelays;
        private bool counterPending;
        public bool CounterAttack { get; private set; }
        private readonly Vector2[] forecast = new Vector2[22];
        private readonly Vector2[] mineForecast = new Vector2[TrapController.WarningSteps];
        private readonly LandingMinePattern minePattern = new LandingMinePattern();
        private int remaining;
        private int sweeps;
        private int shield;
        private bool attackPending;
        private bool aimedShot;
        private int coreStage;
        private Vector2 corePosition;
        public int ShotId { get; private set; }
        public TrapKind ShotKind { get; private set; }
        public int Damage { get; private set; }
        public bool Exposed => shield == 7;
        public int HitsToWin => layout.HitsToWin;
        public bool Defeated => Damage >= HitsToWin;
        public bool HasCharge { get; private set; }
        public bool PickupReady { get; private set; }
        public bool PickupIncoming { get; private set; }
        public TrapPhase Phase { get; private set; }
        public Rect Beam { get; private set; }
        public bool AimingAtBoss => aimedShot && Beam.Overlaps(Core);
        public int RemainingRelays => 3 - ((shield & 1) + ((shield >> 1) & 1) + ((shield >> 2) & 1));
        public float ChargeRemaining => remaining * RunnerMotor.StepTime;
        public float WarningDuration { get; private set; }
        public Rect Core => new Rect(corePosition, layout.CorePositions[Mathf.Min(coreStage, 2)].size);
        private Vector2 StagePosition => layout.CorePositions[Mathf.Min(coreStage, 2)].position;
        public Rect Pickup => layout.Boosts[Mathf.Max(0, pickupIndex)];
        public float EmitterX => layout.Emitters[coreStage % 2].x;
        public int RelayCount => layout.Relays.Length;

        public BossEncounter(BossLayoutData layout, int? seed = null)
        {
            this.layout = layout;
            random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public bool RelayPrimed(int i) => (primedRelays & (1 << i)) != 0;
        public Rect Relay(int i) => layout.Relays[i];
        public bool RelayOnline(int i) => (shield & (1 << i)) == 0;

        public void ResetAfterDeath()
        {
            shield = 0;
            primedRelays = 0;
            counterPending = false;
            CounterAttack = false;
            Damage = 0;
            coreStage = 0;
            corePosition = StagePosition;
            sweeps = 0;
            HasCharge = false;
            PickupReady = false;
            PickupIncoming = false;
            attackPending = false;
            aimedShot = false;
            Enter(TrapPhase.Scanning, 1.15f);
        }

        public void SpendCharge()
        {
            HasCharge = false;
            attackPending = true;
            Enter(TrapPhase.Scanning, RunnerMotor.StepTime);
        }

        public bool Step(RunnerState runner, Control input, Rect[] platforms, IMovementPredictor predictor)
        {
            if (Exposed && Phase == TrapPhase.Scanning)
                corePosition = Vector2.MoveTowards(corePosition, StagePosition, 800 * RunnerMotor.StepTime);

            if (PickupReady && Pickup.Overlaps(runner.Bounds))
            {
                PickupReady = false;
                HasCharge = true;
            }

            if (--remaining <= 0)
            {
                switch (Phase)
                {
                    case TrapPhase.Scanning:
                        predictor.Predict(runner, input.Direction, platforms, forecast, input.HoldJump);
                        Vector2 destination = forecast[forecast.Length - 1];
                        aimedShot = attackPending;
                        attackPending = false;
                        ShotKind = Exposed || shield == 3 ? TrapKind.Pulse :
                            shield == 1 ? TrapKind.Mine : TrapKind.Beam;
                        CounterAttack = !Exposed && counterPending;
                        if (CounterAttack)
                        {
                            ShotKind = ShotKind switch
                            {
                                TrapKind.Beam => TrapKind.Pulse,
                                TrapKind.Mine => TrapKind.Beam,
                                _ => TrapKind.Mine
                            };
                        }
                        if (ShotKind == TrapKind.Mine)
                        {
                            predictor.Predict(runner, input.Direction, platforms, mineForecast, input.HoldJump);
                            if (!minePattern.TryTarget(runner, mineForecast, platforms, out var mine))
                            {
                                Enter(TrapPhase.Scanning, 0.10f);
                                break;
                            }
                            Beam = mine.Area;
                        }
                        else if (ShotKind == TrapKind.Pulse)
                        {
                            Beam = new Rect(0, Mathf.Clamp(Mathf.Round(destination.y - 7), 24, 152) - 5, layout.Width, 10);
                        }
                        else
                        {
                            Beam = new Rect(Mathf.Clamp(Mathf.Round(destination.x), 10, layout.Width - 10) - 8, 24, 16, 144);
                        }
                        if (Exposed && !aimedShot && !HasCharge && !PickupReady && sweeps == 1)
                        {
                            ChoosePickup();
                            PickupIncoming = true;
                        }
                        ShotId++;
                        counterPending = false;
                        WarningDuration = Exposed ? ChargeTime : ShieldChargeTime;
                        Enter(TrapPhase.Warning, WarningDuration);
                        break;
                    case TrapPhase.Warning:
                        Enter(TrapPhase.Active, 0.17f);
                        if (!Exposed)
                        {
                            int target = 3 - RemainingRelays;
                            if (!CounterAttack && Beam.Overlaps(Relay(target)))
                            {
                                if (RelayPrimed(target))
                                    shield |= 1 << target;
                                else
                                {
                                    primedRelays |= 1 << target;
                                    counterPending = true;
                                }
                            }
                        }
                        else if (AimingAtBoss)
                        {
                            Damage++;
                            sweeps = 0;
                        }
                        else if (aimedShot)
                        {
                            sweeps = 0;
                        }
                        else if (!HasCharge && !PickupReady && ++sweeps >= 2)
                        {
                            PickupIncoming = false;
                            PickupReady = true;
                        }
                        break;
                    case TrapPhase.Active:
                        coreStage = Damage % layout.CorePositions.Length;
                        Enter(TrapPhase.Scanning, Exposed ? 1.12f : 0.96f);
                        break;
                }
            }

            return Phase == TrapPhase.Active && Beam.Overlaps(runner.Bounds);
        }

        private void ChoosePickup()
        {
            int next = random.Next(pickupIndex < 0 ? layout.Boosts.Length : layout.Boosts.Length - 1);
            if (pickupIndex >= 0 && next >= pickupIndex)
                next++;
            pickupIndex = next;
        }

        private void Enter(TrapPhase phase, float seconds)
        {
            Phase = phase;
            remaining = EncounterClock.Ticks(seconds);
        }
    }
}













