using UnityEngine;

namespace SignalRun
{
    internal sealed class DispatcherLayout
    {
        public readonly Vector2[] Stations;
        public readonly Vector2[] Batteries;
        public readonly Rect Press;
        public readonly Vector2 Socket;

        public DispatcherLayout(Vector2[] stations, Vector2[] batteries, Rect press, Vector2 socket)
        {
            Stations = stations;
            Batteries = batteries;
            Press = press;
            Socket = socket;
        }
    }

    internal sealed class DispatcherChase
    {
        private const float WallSpeed = 42;
        public const int WallHalfWidth = 5;
        private float wallStop;
        public float WallX { get; private set; }
        public int WallDirection { get; private set; }
        private const int PressTicks = 156;
        private int warningTicks;
        private int volleyShot;
        private bool realAfterFeint;
        public bool IsFeint { get; private set; }
        private readonly DispatcherLayout layout;
        private int secondsToShoot;
        private int flee;
        private int dropped;
        private int collected;
        private int pressTicks;
        private int savedDropped, savedCollected, savedInserted, savedCarried;
        public Vector2? RespawnPoint { get; private set; }

        public Vector2 Position { get; private set; }
        public Vector2 Aim { get; private set; }
        public TrapPhase Phase { get; private set; }
        public Rect Press => layout.Press;
        public Vector2 Socket => layout.Socket;
        public int Inserted { get; private set; }
        public int Carried { get; private set; }
        public bool PressArmed => pressTicks > 0;
        public bool PlayerCrushed { get; private set; }
        public bool Defeated => pressTicks >= PressTicks && !PlayerCrushed;
        public bool InFlight => flee > 0;
        public float Charge => Phase == TrapPhase.Warning ? 1 - secondsToShoot / (float)warningTicks : 0;
        public float PressCharge => pressTicks / (float)PressTicks;
        public Vector2 DropPoint(int index) => layout.Batteries[index];
        public bool BatteryVisible(int index) => (dropped & (1 << index)) != 0 && (collected & (1 << index)) == 0;
        public Vector2 Muzzle => Position + Vector2.down * -2;

        public DispatcherChase(DispatcherLayout layout)
        {
            this.layout = layout;
            Reset();
        }

        public int Progress => dropped == 0 ? 0 : (collected & 1) == 0 ? 1 : dropped == 1 ? 2 : (collected & 2) == 0 ? 3 : !PressArmed ? 4 : 5;
        public float GoalX => Progress switch
        {
            0 => layout.Stations[0].x - 55,
            1 => DropPoint(0).x,
            2 => layout.Stations[1].x + 55,
            3 => DropPoint(1).x,
            4 => Socket.x,
            _ => Press.xMax + 14
        };

#if UNITY_EDITOR
        public DispatcherChase Fork() => (DispatcherChase)MemberwiseClone();
#endif

        public void Reset()
        {
            dropped = savedDropped;
            collected = savedCollected;
            Inserted = savedInserted;
            Carried = savedCarried;
            Position = layout.Stations[dropped == 3 ? 2 : dropped == 1 ? 1 : 0];
            Phase = TrapPhase.Scanning;
            secondsToShoot = 130;
            flee = 0;
            pressTicks = 0;
            PlayerCrushed = false;
            volleyShot = 0;
            realAfterFeint = IsFeint = false;
            PositionWall();
        }

        public bool Step(RunnerState runner, Control input)
        {
            if (pressTicks > 0)
            {
                Phase = TrapPhase.Scanning;
                if (pressTicks < PressTicks && ++pressTicks == PressTicks)
                    PlayerCrushed = Press.Overlaps(runner.Bounds);
                return PlayerCrushed;
            }

            WallX = Mathf.MoveTowards(WallX, wallStop, WallSpeed * RunnerMotor.StepTime);
            if (flee > 0)
            {
                Position = Vector2.MoveTowards(Position, layout.Stations[flee], 490 * RunnerMotor.StepTime);
                if (Position == layout.Stations[flee])
                {
                    flee = 0;
                    secondsToShoot = 44;
                }
            }
            else
            {
                int next = dropped == 0 ? 1 : dropped == 1 ? 2 : 0;
                if (next != 0 && Mathf.Abs(runner.Position.x - Position.x) <= 68)
                {
                    dropped |= 1 << (next - 1);
                    PositionWall();
                    flee = next;
                    Phase = TrapPhase.Scanning;
                    volleyShot = 0;
                    realAfterFeint = IsFeint = false;
                }
                else if (--secondsToShoot <= 0)
                {
                    switch (Phase)
                    {
                        case TrapPhase.Scanning:
                            IsFeint = dropped == 3 && !realAfterFeint;
                            warningTicks = dropped == 0 ? 94 : dropped == 1 ? (volleyShot == 0 ? 86 : 76) :
                                IsFeint ? 46 : 94;
                            Vector2 start = Muzzle;
                            Vector2 direction = (runner.Bounds.center - start).normalized;
                            Aim = start + (direction.sqrMagnitude < 0.1f ? Vector2.up : direction) * 1880;
                            Phase = TrapPhase.Warning;
                            secondsToShoot = warningTicks;
                            break;
                        case TrapPhase.Warning:
                            if (IsFeint)
                            {
                                IsFeint = false;
                                realAfterFeint = true;
                                Phase = TrapPhase.Scanning;
                                secondsToShoot = 16;
                                break;
                            }
                            Phase = TrapPhase.Active;
                            secondsToShoot = 18;
                            break;
                        default:
                            Phase = TrapPhase.Scanning;
                            if (dropped == 1 && volleyShot == 0)
                            {
                                volleyShot = 1;
                                secondsToShoot = 24;
                            }
                            else
                            {
                                volleyShot = 0;
                                secondsToShoot = dropped == 1 ? 180 : 118;
                            }
                            realAfterFeint = false;
                            break;
                    }
                }
            }

            for (int i = 0; i < 2; i++)
            {
                Vector2 battery = DropPoint(i);
                if (BatteryVisible(i) && runner.Bounds.Overlaps(new Rect(battery.x - 6, battery.y - 12, 12, 12)))
                {
                    collected |= 1 << i;
                    Carried++;
                    RespawnPoint = battery;
                    savedDropped = dropped;
                    savedCollected = collected;
                    savedInserted = Inserted;
                    savedCarried = Carried;
                }
            }
            if (input.Activate && Mathf.Abs(Socket.x - runner.Position.x) < 16 &&
                Mathf.Abs(Socket.y - runner.Position.y) < 11 && Carried > 0)
            {
                Inserted++;
                Carried--;
                if (Inserted == 2 && dropped == 3 && !InFlight)
                    pressTicks = 1;
            }
            if (Inserted == 2 && dropped == 3 && !InFlight && pressTicks == 0)
                pressTicks = 1;

            return IsBehindWall(runner.Bounds) || Phase == TrapPhase.Active && IntersectsBeam(runner.Bounds);
        }

        private void PositionWall()
        {
            WallDirection = dropped == 1 ? -1 : 1;
            WallX = dropped == 1 ? DropPoint(0).x + 175 : DropPoint(1).x - 190;
            wallStop = dropped == 0 ? DropPoint(0).x - 126 :
                dropped == 1 ? DropPoint(1).x + 126 : Press.xMin - 126;
        }

        public bool IsBehindWall(Rect body) => WallDirection > 0 ?
            body.xMin <= WallX + WallHalfWidth : body.xMax >= WallX - WallHalfWidth;

        public bool IntersectsBeam(Rect body)
        {
            Vector2 start = Muzzle;
            Vector2 delta = Aim - start;
            Vector2 min = body.min - Vector2.one * 2;
            Vector2 max = body.max + Vector2.one * 2;
            float enter = 0;
            float leave = 1;
            for (int axis = 0; axis < 2; axis++)
            {
                if (Mathf.Abs(delta[axis]) < 0.0001f)
                {
                    if (start[axis] < min[axis] || start[axis] > max[axis])
                        return false;
                    continue;
                }

                float a = (min[axis] - start[axis]) / delta[axis];
                float b = (max[axis] - start[axis]) / delta[axis];
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
                if (leave < enter)
                    return false;
            }
            return true;
        }
    }
}
