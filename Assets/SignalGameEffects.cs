using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private const float LandingDuration = 0.16f;
        private float landingEffectUntil, landingWeight, checkpointGlowUntil;
        private readonly FootBurst[] footBursts = new FootBurst[4];
        private int nextBurst;

        private struct FootBurst
        {
            public Vector2 Position;
            public float Start, Strength;
            public int Direction;
            public bool Boost;
        }

        private void ResetRunnerEffects()
        {
            strideDistance = landingEffectUntil = landingWeight = checkpointGlowUntil = 0;
            System.Array.Clear(footBursts, 0, footBursts.Length);
            nextBurst = 0;
        }

        private void KickDust(Vector2 position, float strength, int direction = 0, bool boost = false)
        {
            footBursts[nextBurst] = new FootBurst
            {
                Position = position, Start = run.Elapsed, Strength = strength,
                Direction = direction, Boost = boost
            };
            nextBurst = (nextBurst + 1) % footBursts.Length;
        }

        private void UpdateRunnerEffects(RunnerState previous, bool respawning, Checkpoint lastFlag)
        {
            if (respawning || run.RespawnDelay > 0)
            {
                if (!respawning) ResetRunnerEffects();
                return;
            }

            var runner = run.Runner;
            if (run.LatestCheckpoint != lastFlag)
                checkpointGlowUntil = run.Elapsed + 0.5f;

            if (!previous.Grounded && runner.Grounded)
            {
                landingWeight = Mathf.Lerp(0.35f, 1, Mathf.InverseLerp(35, 185, previous.Velocity.y));
                landingEffectUntil = run.Elapsed + LandingDuration;
                KickDust(runner.Position, landingWeight);
                if (previous.Velocity.y > 45) audio.Land(landingWeight);
            }
            else if (!runner.Grounded && runner.Velocity.y < 0 && runner.Velocity.y < previous.Velocity.y - 100)
            {
                bool boost = !previous.Grounded && previous.CoyoteTime <= 0;
                KickDust(previous.Position, 0.78f, boost ? 0 : -run.Facing, boost);
            }

            float speed = Mathf.Abs(runner.Velocity.x);
            if (!runner.Grounded || speed <= 20)
            {
                strideDistance = 0;
                return;
            }
            float distance = strideDistance + speed * RunnerMotor.StepTime;
            if (speed > 65 && (int)(distance / 16) != (int)(strideDistance / 16))
            {
                KickDust(runner.Position, 0.32f, runner.Velocity.x > 0 ? -1 : 1);
                audio.Footstep(distance < 32);
            }
            strideDistance = Mathf.Repeat(distance, 32);
        }

        private void PaintFootprints()
        {
            foreach (var puff in footBursts)
            {
                float t = (run.Elapsed - puff.Start) / (0.12f + puff.Strength * 0.13f);
                if (puff.Strength <= 0 || t >= 1) continue;
                int x = Mathf.RoundToInt(puff.Position.x) - scroll;
                int y = Mathf.RoundToInt(puff.Position.y);
                int reach = Mathf.RoundToInt((2 * t - t * t) * (4 + 11 * puff.Strength));
                for (int side = -1; side <= 1; side += 2)
                {
                    if (puff.Direction != 0 && puff.Direction != side) continue;
                    for (int i = 0; i < 4; i++)
                    {
                        int dx = 2 + reach * (i + 2) / 5;
                        int dy = Mathf.RoundToInt(4 * t * (1 - t) * (2 + (i * 3 % 5)) * puff.Strength);
                        int py = puff.Boost ? y + dy : y - 2 - dy;
                        Color32 tint = puff.Boost ? Gold : i == 2 ? Teal : MutedText;
                        BlendPixels(x + side * dx - 1, py, i == 0 ? 3 : 2, 1, tint, (1 - t) * 0.85f);
                    }
                }
            }
        }

        private float modalOpenedAt;

        private Rect? fatalArea;
        private bool fatalMine;
        private float hazardActivatedAt;
        private int volumeDrag = -1;
        private const string MusicGainKey = "signal-run.music-gain";
        private const string EffectsGainKey = "signal-run.effects-gain";

        private void CaptureFatalArea()
        {
            fatalArea = null;
            fatalMine = false;
            if (run.HitByPress)
                fatalArea = run.Level.Conveyor.Press;
            else if (run.Boss != null && run.Boss.Phase == TrapPhase.Active && run.Boss.Beam.Overlaps(run.Runner.Bounds))
            {
                fatalArea = run.Boss.Beam;
                fatalMine = run.Boss.ShotKind == TrapKind.Mine;
            }
            else if (run.Survival?.Escaping != true && run.Trap.Hits(run.Runner.Bounds))
            {
                fatalArea = run.Trap.TargetArea;
                fatalMine = run.Trap.LockedKind == TrapKind.Mine;
            }
            else if (run.Survival != null)
                foreach (ArenaDrone drone in run.Survival.Drones)
                    if (drone.Phase == TrapPhase.Active && drone.Body.Overlaps(run.Runner.Bounds))
                    {
                        fatalArea = drone.Body;
                        break;
                    }
        }

        private void PaintFatalArea()
        {
            if (run.RespawnDelay > 0 && run.Dispatcher is DispatcherChase dispatcher && dispatcher.Phase == TrapPhase.Active)
            {
                PaintChaseLaser(dispatcher, true);
                return;
            }
            if (run.RespawnDelay > 0 && run.FatalMachine is FactoryMachine machine)
            {
                PaintMachineImpact(machine, run.RespawnDelay / LevelRun.RespawnDuration);
                return;
            }
            if (run.RespawnDelay <= 0 || !fatalArea.HasValue)
                return;
            Rect area = fatalArea.Value;
            int x = Mathf.Clamp(Mathf.RoundToInt(area.xMin) - scroll, 0, Width);
            int right = Mathf.Clamp(Mathf.RoundToInt(area.xMax) - scroll, 0, Width);
            int y = Mathf.Clamp(Mathf.RoundToInt(area.yMin), 25, 167);
            int bottom = area.yMax >= 168 ? Height - 1 : Mathf.Clamp(Mathf.RoundToInt(area.yMax) - 1, 25, Height - 1);
            Color32 tint = Color32.Lerp(Pink, White, run.RespawnDelay / LevelRun.RespawnDuration);
            float strength = run.RespawnDelay / LevelRun.RespawnDuration;
            if (fatalMine)
                DrawMineBurst(Mathf.RoundToInt(area.center.x) - scroll, Mathf.RoundToInt(area.yMax) - 2,
                    Mathf.RoundToInt(area.width), 1 - strength);
            else
                BlendPixels(x, y, right - x, bottom - y + 1, Pink, 0.26f * strength);
            for (int i = x; i < right; i += 8)
            {
                BlendPixels(i, y, Mathf.Min(5, right - i), 1, tint, strength);
                BlendPixels(i, bottom, Mathf.Min(5, right - i), 1, tint, strength);
            }
            if (right <= x)
                return;
            for (int i = y; i <= bottom; i += 8)
            {
                BlendPixels(x, i, 1, Mathf.Min(5, bottom - i + 1), tint, strength);
                BlendPixels(right - 1, i, 1, Mathf.Min(5, bottom - i + 1), tint, strength);
            }
        }

        private void BlendPixels(int x, int y, int width, int height, Color32 color, float opacity)
        {
            int right = Mathf.Min(x + width, Width);
            int bottom = Mathf.Min(y + height, Height);
            for (int row = Mathf.Max(0, y); row < bottom; row++)
            {
                int offset = (Height - 1 - row) * Width;
                for (int col = Mathf.Max(0, x); col < right; col++)
                    pixels[offset + col] = Color32.Lerp(pixels[offset + col], color, opacity);
            }
        }

        private void DrawMineBurst(int x, int floor, int width, float progress)
        {
            float expansion = Mathf.Lerp(0.18f, 1, Mathf.Sqrt(progress));
            int radius = Mathf.Max(2, Mathf.RoundToInt(width * 0.48f * expansion));
            for (int i = -radius; i <= radius; i++)
            {
                float normalized = (float)i / radius;
                int arc = Mathf.RoundToInt((1 - normalized * normalized) * (4 + 13 * expansion));
                BlendPixels(x + i, floor - arc, 1, 2, Gold, 1 - progress * 0.75f);
                if (progress < 0.38f)
                    BlendPixels(x + i, floor - arc + 2, 1, Mathf.Max(1, arc / 2), Pink, 0.9f - progress);
            }
            for (int i = 0; i < 13; i++)
            {
                float angle = Mathf.PI * (i + 1) / 14;
                int sparkX = x + Mathf.RoundToInt(Mathf.Cos(angle) * radius * (1 + i % 3 * 0.12f));
                int sparkY = floor - Mathf.RoundToInt(Mathf.Sin(angle) * (6 + i % 4 * 3) * expansion);
                BlendPixels(sparkX, sparkY, i % 2 + 1, 1, i % 3 == 0 ? White : Gold, 1 - progress * 0.8f);
            }
        }

        private void DrawDeathBurst(int x, int y, float progress)
        {
            float eased = 1 - (1 - progress) * (1 - progress);
            float fade = 1 - progress;
            Halo(x, y, 13, Pink, 0.19f * fade);
            if (progress < 0.35f)
            {
                int flash = Mathf.RoundToInt(11 * (1 - progress / 0.35f));
                BlendPixels(x - flash, y, 2 * flash + 1, 1, White, fade);
                BlendPixels(x - 1, y - flash / 2, 3, flash + 1, White, fade);
            }
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8;
                float radius = 2 + (12 + Detail(i, 13)) * eased;
                int px = x + Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                int py = y + Mathf.RoundToInt(Mathf.Sin(angle) * radius * 0.7f - 6 * progress + 12 * progress * progress);
                Color32 tint = i % 4 == 0 ? White : i % 3 == 0 ? Teal : Pink;
                BlendPixels(px, py, i % 3 == 0 ? 3 : 1, i % 2 + 1, tint, fade);
                BlendPixels((3 * px + x) / 4, (3 * py + y) / 4, 1, 1, tint, fade * 0.55f);
            }
        }

        private void DrawSpawnEffect(int x, int y, float remaining)
        {
            int scanY = y - Mathf.CeilToInt(19 * Mathf.Lerp(1, 0.2f, remaining));
            Halo(x, scanY, 10, Teal, 0.13f * remaining);
            int spread = Mathf.RoundToInt(6 + 8 * remaining * remaining);
            for (int side = -1; side <= 1; side += 2)
            {
                BlendPixels(x + side * spread, scanY - 2, 1, 5, White, remaining);
                for (int i = 0; i < 5; i++)
                {
                    int py = y - 2 - Wrap(i * 7 + Mathf.FloorToInt((1 - remaining) * 21), 19);
                    BlendPixels(x + side * (spread + i % 3), py, 1, 2, i % 2 == 0 ? Teal : Blue, remaining);
                }
            }
            BlendPixels(x - spread, scanY, 2 * spread + 1, 1, Teal, Mathf.Sqrt(remaining));
            BlendPixels(x - 4, y - 1, 9, 1, White, remaining);
        }

        private Rect VolumeTrack(int index) => settingsPage == SettingsPage.Settings ?
            new Rect(122, 60 + 21 * index, 96, 8) : new Rect(124, ModalY + 59 + 14 * index, 100, 8);

        private Vector2 ModalPointer()
        {
            float scale = ScreenScale();
            return (new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) -
                ScreenOrigin(scale)) / scale;
        }

        private void UpdateVolumeSliders()
        {
            bool active = settingsPage == SettingsPage.Settings || (!controlsOpen && mode == ScreenMode.Paused);
            if (!active || showBenchmark || !Input.GetMouseButton(0))
            {
                if (volumeDrag >= 0)
                    PlayerPrefs.Save();
                volumeDrag = -1;
                return;
            }

            Vector2 point = ModalPointer();
            if (Input.GetMouseButtonDown(0))
                for (int i = 0; i < 2; i++)
                    if (VolumeTrack(i).Contains(point))
                        volumeDrag = i;

            if (volumeDrag < 0)
                return;
            Rect track = VolumeTrack(volumeDrag);
            float value = Mathf.Round(Mathf.InverseLerp(track.xMin, track.xMax, point.x) * 20) / 20;
            if (volumeDrag == 0)
                audio.MusicGain = value;
            else
                audio.EffectsGain = value;
            PlayerPrefs.SetFloat(volumeDrag == 0 ? MusicGainKey : EffectsGainKey, value);
        }

        private void PaintVolumeSliders()
        {
            for (int i = 0; i < 2; i++)
            {
                Rect track = VolumeTrack(i);
                float gain = i == 0 ? audio.MusicGain : audio.EffectsGain;
                int x = (int)track.x;
                int y = (int)track.y;
                int filled = Mathf.RoundToInt(track.width * gain);
                Box(x, y + 3, (int)track.width, 2, Steel);
                Box(x, y + 3, filled, 2, Teal);
                Box(x + filled - 1, y + 1, 3, 6, White);
            }
        }



        private void DrawCheckpointBeacon(int x, int y, bool reached)
        {
            Color32 accent = reached ? Teal : Gold;
            int frame = Mathf.FloorToInt(run.Elapsed * 12) + (x + scroll) / 16;
            if (reached && checkpointGlowUntil > run.Elapsed && run.LatestCheckpoint is Checkpoint flag &&
                Mathf.RoundToInt(flag.Spawn.x) - scroll == x)
            {
                float fade = (checkpointGlowUntil - run.Elapsed) * 2;
                Halo(x, y - 22, 14, Teal, 0.15f * fade);
                for (int i = 0; i < 9; i++)
                {
                    int dx = Mathf.RoundToInt((i - 4) * (4 - 3 * fade));
                    int dy = Mathf.RoundToInt((1 - fade) * (13 + Detail(i, 17)));
                    BlendPixels(x + dx, y - 10 - dy, 1, 2, i % 3 == 0 ? White : Teal, fade);
                }
            }
            int ripple = Wrap(frame, 4);
            Box(x - 4, y - 2, 9, 2, Steel);
            Box(x - 2, y - 3, 5, 1, MutedText);
            Box(x - 1, y - 23, 3, 20, Steel);
            Box(x, y - 22, 1, 18, MutedText);
            Box(x - 2, y - 25, 5, 3, accent);
            for (int i = 0; i < 12; i++)
            {
                int wave = Mathf.RoundToInt(Mathf.Sin((i - ripple * 2) * 0.6f));
                Box(x + 2 + i, y - 21 + wave, 1, i < 8 ? 5 : 4 - (i - 8) / 2, i < 2 ? White : accent);
            }
            if (reached)
            {
                int spread = Wrap(frame, 12);
                Box(x - spread, y - 5, 2, 1, Teal);
                Box(x + spread, y - 5, 2, 1, Teal);
            }
        }

        private void PaintRelay(int x, int y, int index, bool online, bool primed, bool targeted)
        {
            int frame = Mathf.FloorToInt(run.Elapsed * (targeted ? 28 : 10));
            Color32 light = !online ? Steel : targeted ? Color32.Lerp(Gold, White, Wrap(frame, 6) / 5f) :
                index == 0 ? Teal : index == 1 ? Gold : Blue;
            Box(x + 1, y + 20, 18, 3, Slate);
            Box(x + 3, y + 19, 14, 1, Steel);
            Box(x + 6, y + 10, 8, 10, Slate);
            Box(x + 9, y + 11, 2, 8, light);
            Box(x + 2, y + 4, 16, 8, Slate);
            Box(x + 4, y + 2, 12, 12, Steel);
            Box(x + 6, y + 4, 8, 8, Panel);
            Box(x + 8, y + 5, 4, 6, light);
            Box(x + 6, y + 7, 8, 2, light);
            if (!online)
            {
                Line(x + 13, y + 4, x + 7, y + 11, Slate);
                return;
            }

            int scan = Wrap(frame, 5);
            Box(x + 8, y + 5 + scan, 4, 1, White);
            Box(x + 4, y - 2, 5, 2, primed ? Steel : light);
            Box(x + 11, y - 2, 5, 2, light);
            if (targeted)
            {
                Box(x, y + 2, 2, 4, light);
                Box(x + 18, y + 2, 2, 4, light);
            }
        }

        private void DrawEnergyHazard(Rect area, TrapKind kind, bool warning, float progress, Color32 accent)
        {
            bool horizontal = kind == TrapKind.Pulse;
            int x = Mathf.Max(0, Mathf.RoundToInt(area.xMin) - scroll);
            int right = Mathf.Min(Width, Mathf.RoundToInt(area.xMax) - scroll);
            int y = Mathf.Max(25, Mathf.RoundToInt(area.yMin));
            int bottom = horizontal ? Mathf.Min(Height, Mathf.RoundToInt(area.yMax)) : Height;
            int width = right - x;
            int height = bottom - y;
            if (width <= 0 || height <= 0)
                return;

            int frame = Mathf.FloorToInt(run.Elapsed * (warning ? 32 : 85));
            Color32 bright = Color32.Lerp(accent, White, 0.62f);
            if (warning)
            {
                if (horizontal)
                {
                    for (int i = x; i < right; i++)
                        if (Wrap(i - frame, 12) < 6)
                        {
                            Box(i, y, 1, 1, accent);
                            Box(i, bottom - 1, 1, 1, accent);
                        }
                    DrawHazardMeter(Mathf.Clamp(x + 25, 17, Width - 17), y + height / 2, progress, accent);
                }
                else
                {
                    for (int i = y; i < bottom; i++)
                        if (Wrap(i - frame, 10) < 6)
                        {
                            Box(x, i, 1, 1, accent);
                            Box(right - 1, i, 1, 1, accent);
                        }
                    int marker = Mathf.Clamp(x + width / 2, 17, Width - 17);
                    DrawHazardMeter(marker, y + 13, progress, accent);
                    for (int i = 0; i < 4; i++)
                        Box(marker - 4 + i, y + 17 + i, 9 - i * 2, 1, bright);
                }
                return;
            }

            // Light spills outside the impact, but the solid edge stays on the hit area.
            for (int d = 1; d <= 4; d++)
            {
                float alpha = (5 - d) * 0.042f;
                if (horizontal)
                {
                    BlendPixels(x, y - d, width, 1, accent, alpha);
                    BlendPixels(x, bottom + d - 1, width, 1, accent, alpha);
                }
                else
                {
                    BlendPixels(x - d, y, 1, height, accent, alpha);
                    BlendPixels(right + d - 1, y, 1, height, accent, alpha);
                }
            }
            Box(x, y, width, height, Color32.Lerp(Ink, accent, 0.63f));
            if (horizontal)
            {
                Box(x, y + height / 4, width, Mathf.Max(1, height / 2), accent);
                for (int i = x; i < right; i++)
                    if (Wrap(i - frame, 24) < 16)
                        Box(i, y + height / 2, 1, 2, bright);
            }
            else
            {
                Box(x + width / 4, y, Mathf.Max(1, width / 2), height, accent);
                for (int i = y; i < bottom; i++)
                {
                    int offset = Mathf.RoundToInt(Mathf.Sin((i + frame) * 0.45f) * width * 0.16f);
                    Box(Mathf.Min(right - 1, x + width / 2 + offset), i, width >= 4 ? 2 : 1, 1, bright);
                }
            }
        }

        private void DrawHazardMeter(int x, int y, float progress, Color32 accent)
        {
            Box(x - 16, y - 2, 32, 5, Ink);
            Box(x - 15, y - 1, 30, 2, Steel);
            Box(x - 15, y - 1, Mathf.CeilToInt(30 * progress), 2, accent);
        }

        private enum ModalAction { None, Primary, Retry, Menu }

        private int ModalY => 35 + Mathf.RoundToInt(10 * Mathf.Pow(
            1 - Mathf.Clamp01((Time.unscaledTime - modalOpenedAt) / 0.24f), 3));

        private Rect ModalButton(int index)
        {
            if (ShowChapterVictory)
                return new Rect(51 + index * 74, 134, 70, 16);
            if (run.Finished && !HasNextLevel)
                return new Rect(79 + (index - 1) * 83, ModalY + 92, 79, 16);
            return new Rect(58 + index * 69, ModalY + 92, 66, 16);
        }

        private ModalAction ModalHover()
        {
            Vector2 point = ModalPointer();
            for (int i = run.Finished && !HasNextLevel && !ShowChapterVictory ? 1 : 0; i < 3; i++)
                if (ModalButton(i).Contains(point))
                    return (ModalAction)(i + 1);
            return ModalAction.None;
        }

        private void PaintGameModal()
        {
            var accent = run.Finished ? Teal : Gold;
            int y = ModalY;
            Box(49, y + 4, 226, 116, new Color32(7, 12, 21, 255));
            Box(46, y, 228, 116, Steel);
            Box(47, y + 1, 226, 114, Ink);
            Box(46, y, 228, 2, accent);
            Box(58, y + 54, 204, 32, Panel);
            Box(58, y + 54, 204, 1, Steel);
            if (!run.Finished)
            {
                PaintVolumeSliders();
                PaintControlsButton(PauseSettings);
            }
            ModalAction hover = ModalHover();
            for (int i = run.Finished && !HasNextLevel ? 1 : 0; i < 3; i++)
            {
                Rect button = ModalButton(i);
                bool highlight = (int)hover == i + 1 || i == 0;
                Box((int)button.x, (int)button.y, (int)button.width, 16, highlight ? accent : Steel);
                if (!highlight)
                    Box((int)button.x + 1, (int)button.y + 1, (int)button.width - 2, 14, Slate);
            }
        }

        private void DrawGameModal()
        {
            int y = ModalY;
            bool finished = run.Finished;
            GUI.contentColor = finished ? Teal : Gold;
            string title = !finished ? "PAUSED" : run.Dispatcher != null ? "DISPATCHER DOWN" : run.Boss != null ? "CORE DESTROYED" :
                run.Survival != null ? "ARENA ESCAPED" : "LEVEL COMPLETE";
            GUI.Label(new Rect(54, y + 17, 211, 27), title, menuTitle);
            GUI.contentColor = MutedText;
            GUI.Label(new Rect(57, y + 41, 204, 11), run.Level.Name, smallText);
            if (finished)
            {
                GUI.Label(new Rect(65, y + 55, 55, 11), "TIME", smallText);
                GUI.Label(new Rect(130, y + 55, 50, 11), "DEATHS", smallText);
                GUI.contentColor = newRecord ? Gold : MutedText;
                GUI.Label(new Rect(184, y + 55, 77, 11), newRecord ? "NEW LEVEL BEST" : "LEVEL BEST", smallText);
                GUI.contentColor = White;
                GUI.Label(new Rect(63, y + 65, 66, 15), $"{run.Elapsed:0.00}s", heading);
                GUI.Label(new Rect(128, y + 65, 52, 15), $"{run.Deaths}", heading);
                GUI.Label(new Rect(182, y + 65, 73, 15), $"{bestTime:0.00}s", heading);

            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    int row = y + 57 + 14 * i;
                    float gain = i == 0 ? audio.MusicGain : audio.EffectsGain;
                    GUI.Label(new Rect(65, row, 57, 12), i == 0 ? "MUSIC" : "EFFECTS", smallText);
                    GUI.Label(new Rect(228, row, 27, 12), $"{gain:P0}", smallText);
                }
                GUI.Label(new Rect(177, y + 41, 77, 11), audio.Muted ? "SOUND OFF" : "SOUND ON", right);
            }

            if (!finished)
            {
                GUI.contentColor = White;
                GUI.Label(PauseSettings, "Settings", center);
            }

            ModalAction hover = ModalHover();
            for (int i = finished && !HasNextLevel ? 1 : 0; i < 3; i++)
            {
                GUI.contentColor = (int)hover == i + 1 || i == 0 ? Ink : White;
                string action = i == 0 ? (finished ? "Next  [N]" : "Resume  [Esc]") : i == 1 ? "Retry  [R]" : finished ? "Menu  [Esc]" : "Menu  [Q]";
                GUI.Label(ModalButton(i), action, center);
            }
            GUI.contentColor = Color.white;
        }
    }
}
