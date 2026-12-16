using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private static readonly Color32[] BackTop =
        {
            new Color32(11, 26, 34, 255), new Color32(22, 16, 34, 255),
            new Color32(9, 22, 42, 255), new Color32(25, 20, 33, 255),
            new Color32(12, 20, 31, 255), new Color32(30, 15, 30, 255), new Color32(32, 23, 24, 255)
        };
        private static readonly Color32[] BackFloor =
        {
            new Color32(24, 53, 55, 255), new Color32(49, 30, 54, 255),
            new Color32(25, 47, 74, 255), new Color32(48, 41, 54, 255),
            new Color32(23, 45, 54, 255), new Color32(56, 23, 44, 255), new Color32(65, 38, 27, 255)
        };
        private static readonly Color32[] Structural =
        {
            new Color32(34, 69, 73, 255), new Color32(62, 45, 72, 255),
            new Color32(33, 63, 94, 255), new Color32(69, 57, 67, 255),
            new Color32(40, 66, 75, 255), new Color32(82, 50, 64, 255), new Color32(95, 62, 42, 255)
        };
        private float shieldFlashUntil;

        private void PaintEnvironment()
        {
            if (run.Survival != null && !Course.IsFoundry(levelIndex))
            {
                PaintSurvivalBackdrop();
                return;
            }

            if (Course.IsFoundry(levelIndex))
            {
                PaintFoundryLevel();
                return;
            }
            switch (levelIndex)
            {
                case 0: PaintScannerGallery(); break;
                case 1: PaintMineShaft(); break;
                case 2: PaintPulseLaboratory(); break;
                case 3: PaintRelayWorks(); break;
                case 5:
                    Horizon(0x220f24, 0x4c203c, 0x190f21, 86);
                    PaintReactorVault(BackTop[5], Structural[5]);
                    break;
                case Course.ConveyorIndex:
                    Horizon(0x201718, 0x41261b, 0x41261b, Height);
                    PaintFoundryBackdrop();
                    break;
            }
        }

        private void PaintScannerGallery()
        {
            Horizon(0x0b2539, 0x50898a, 0x102536, 93);
            int sun = 197 - scroll / 9;
            Halo(sun, 73, 32, Rgb(0xb9c9ae), 0.09f);
            Disc(sun, 73, 16, Rgb(0x9eb7a2));
            for (int i = 0; i < 13; i++)
                Box(Wrap(i * 83 - scroll / 7 + (int)(run.Elapsed * 2), 396) - 74,
                    45 + i * 4, Detail(i, 55) + 22, 1 + i % 2, Rgb(0x49787e));
            Ridge(7, 110, 30, 0x345f6a);
            Skyline(5, 107, 21, 0x254655, 0x548484);
            Box(0, 108, Width, 60, Rgb(0x1d414e));
            for (int i = 0; i < 74; i++)
            {
                int x = Wrap(i * 59 + (int)(run.Elapsed * (i % 3 + 1)) - scroll / 4, 346) - 26;
                Box(x, 109 + Detail(i, 39), 3 + i % 15, 1,
                    Mathf.Abs(x - sun) < 20 ? Rgb(0x56797a) : Rgb(0x2a515d));
            }
            // Coastal tracking dishes on separate piers.
            for (int x = 70 - Wrap(scroll / 3, 184); x < Width + 45; x += 184)
            {
                Color32 shell = Rgb(0x112f40);
                Box(x - 7, 91, 14, 53, shell);
                for (int i = 0; i < 3; i++)
                {
                    Box(x - 13, 95 + i * 9, 26, 3, shell);
                    Box(x - 5, 99 + i * 9, 4, 1, Rgb(0x557c7e));
                }
                Line(x - 32, 63, x + 17, 51, shell);
                Line(x + 24, 87, x + 17, 51, shell);
                Line(x - 3, 85, x + 17, 51, shell);
                for (int j = 0; j < 56; j++)
                {
                    int y = 63 + j * 24 / 56;
                    int h = 1 + j * (56 - j) / 42;
                    Box(x - 32 + j, y, 1, h, shell);
                    Box(x - 32 + j, y, 1, 2, Rgb(0x528586));
                }
                Box(x + 15, 49, 5, 5, shell);
                Box(x + 16, 49, 2, 1, Rgb(0x95b6a7));
                Box(x - 26, 119, 52, 26, shell);
            }
            for (int x = -Wrap(scroll / 2, 138); x < Width; x += 138)
            {
                Box(x, 24, 6, 135, Rgb(0x0e2432));
                Box(x + 5, 28, 1, 120, Rgb(0x315263));
                Line(x + 5, 55, x + 32, 28, Rgb(0x0e2432));
                HangingCable(x, 26, 138, 12, Rgb(0x163542));
            }
        }

        private void PaintMineShaft()
        {
            Horizon(0x160f27, 0x533861, 0x1b152c, 89);
            Ridge(6, 122, 49, 0x352641);
            Ridge(4, 151, 51, 0x231d35);
            int shift = scroll / 3;
            for (int i = shift / 27 - 1; i * 27 - shift < Width; i++)
            {
                int x = i * 27 - shift, tip = 46 + Detail(i + 11, 40);
                for (int j = 0; j < 27; j++)
                {
                    int end = tip - Mathf.Abs(13 - j) * 2;
                    Box(x + j, 20, 1, Mathf.Max(0, end - 20), Rgb(j < 13 ? 0x251936 : 0x30213f));
                }
                if (i % 3 != 0) continue;
                Halo(x + 12, 109, 21, Violet, 0.08f);
                for (int k = -1; k <= 1; k++)
                {
                    int height = 24 + Detail(i + k + 5, 29);
                    for (int row = 0; row < height; row++)
                    {
                        int w = Mathf.Min(6, (height - row) / 2);
                        int cx = x + 12 + k * (6 + row / 4);
                        Box(cx - w, 136 - row, w, 1, Rgb(0x745494));
                        Box(cx, 136 - row, w, 1, Rgb(0x493769));
                        Box(cx - w, 136 - row, 1, 1, Rgb(0x997bb2));
                    }
                }
            }
            for (int x = -113 - Wrap(scroll / 2, 143); x < Width + 10; x += 143)
            {
                HangingCable(x, 31, 143, 28, Ink);
                Box(x, 28, 6, 132, Rgb(0x18152b));
                Box(x - 6, 50, 18, 5, Ink);
                Box(x - 3, 53, 12, 2, Rgb(0xb68164));
                Halo(x + 3, 56, 12, Gold, 0.08f);
            }
            Motes(Violet, 3, 1);
        }

        private void PaintPulseLaboratory()
        {
            Horizon(0x154167, 0x276083, 0x08172e, 45);
            for (int x = 10 - Wrap(scroll / 6, 79); x < Width + 40; x += 79)
                for (int y = 26; y < 112; y += 2)
                    BlendPixels(x - y / 3, y, 12 + y / 6, 2, Rgb(0x74c9db), (112 - y) * 0.0014f);
            Ridge(5, 158, 44, 0x102d4c);
            for (int i = 0; i < 19; i++)
            {
                int x = Wrap(Detail(i, 80) + 146 * (i % 3) - scroll / 4 + (int)(run.Elapsed * 8), 434) - 18;
                int y = 56 + Detail(i + 4, 29) + i % 3 * 12;
                Box(x, y, 6, 2, Rgb(0x12304e));
                Line(x - 2, y - 1, x, y + 1, Rgb(0x12304e));
                Line(x - 2, y + 2, x, y, Rgb(0x12304e));
            }
            for (int x = 103 - Wrap(scroll / 3, 196); x < Width + 15; x += 196)
            {
                float phase = run.Elapsed * 1.4f + (x + scroll / 3) * 0.02f;
                int y = 85 + (int)(Mathf.Sin(phase) * 6);
                Halo(x, y, 15, Rgb(0x59bfcd), 0.06f);
                for (int j = -8; j <= 8; j++)
                {
                    int h = 2 + (64 - j * j) / 10;
                    Box(x + j, y - h, 1, h, Rgb(0x377c96));
                    Box(x + j, y - h, 1, 1, Rgb(0x65a0af));
                }
                for (int j = -6; j <= 6; j += 3)
                    for (int k = 0; k < 15 - Mathf.Abs(j); k++)
                        Box(x + j + Mathf.RoundToInt(1.5f * Mathf.Sin(phase + k * 0.45f)), y + k, 1, 1, Rgb(0x407993));
            }
            for (int x = 40 - Wrap(scroll / 2, 124); x < Width + 20; x += 124)
            {
                Box(x - 11, 24, 23, 137, Rgb(0x0c1a31));
                Box(x - 7, 31, 15, 118, Rgb(0x223e60));
                Box(x - 4, 35, 9, 109, Rgb(0x122542));
                for (int j = 0; j < 13; j++)
                {
                    int y = 41 + j * 8;
                    Box(x - 2, y, 5, 5, Color32.Lerp(Rgb(0x294975), Rgb(0x5796b6),
                        0.5f + 0.5f * Mathf.Cos(j * 0.55f + run.Elapsed * 2)));
                }
                for (int y = 39; y < 145; y += 46)
                    Box(x - 14, y, 29, 4, Rgb(0x142542));
            }
            Motes(Rgb(0x95dae7), 7, 1);
        }

        private void PaintRelayWorks()
        {
            Horizon(0x251e43, 0x995a55, 0x2c203a, 93);
            Ridge(8, 115, 44, 0x613a50);
            Ridge(5, 132, 47, 0x402e48);
            Skyline(4, 146, 34, 0x241e35, 0x77515c);
            for (int x = -67 - Wrap(scroll / 2, 118); x < Width + 32; x += 118)
            {
                Color32 mast = Rgb(0x1d182d);
                Color32 lamp = Color32.Lerp(mast, EnvironmentAccent(scroll + x), 0.5f);
                Box(x, 36, 2, 96, mast);
                for (int j = 1; j <= 7; j++)
                {
                    int y = 37 + j * 13, w = j * 3;
                    Line(x - w, y, x + w - 3, y - 13, mast);
                    Line(x + w, y, x - w + 3, y - 13, mast);
                    Box(x - w, y, 2 * w, 2, mast);
                }
                Line(x, 37, x - 24, 141, mast);
                Line(x, 37, x + 24, 141, mast);
                for (int j = 0; j < 2; j++)
                {
                    int y = 52 + j * 16;
                    Box(x - 16, y, 33, 3, mast);
                    HangingCable(x + 14, y, 90, 17 + j * 6, mast);
                    Box(x - 12, y - 3, 4, 3, lamp);
                }
                Halo(x, 36, 8, lamp, 0.15f);
                Box(x - 1, 35, 4, 2, lamp);
            }
        }

        private void PaintReactorVault(Color32 dark, Color32 steel)
        {
            var boss = run.Boss;
            Color32 circuit = boss.Exposed ? new Color32(103, 53, 80, 255) : new Color32(73, 95, 106, 255);
            int center = 237 - scroll / 4;
            for (int x = -Wrap(scroll / 4, 49); x < Width; x += 49)
            {
                Box(x + 8, 39, 36, 100, Rgb(0x28142a));
                Box(x + 10, 41, 32, 96, Rgb(0x391b32));
                for (int j = 0; j < 5; j++)
                    Box(x + 14 + j * 5, 48, 3, 84, Rgb(0x241527));
                for (int j = 0; j < 4; j++)
                {
                    Box(x + 9, 53 + j * 22, 34, 3, steel);
                    Box(x + 15, 54 + j * 22, 9, 1, circuit);
                }
            }
            for (int ring = 0; ring < 3; ring++)
            {
                int radius = 72 - ring * 12;
                Disc(center, 85, radius, ring == 0 ? steel : circuit);
                Disc(center, 85, radius - 2, dark);
            }
            // The vault's segmented induction ring warms up when the core is exposed.
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16 + run.Elapsed * 0.075f;
                int dx = Mathf.RoundToInt(Mathf.Cos(angle) * 54);
                int dy = Mathf.RoundToInt(Mathf.Sin(angle) * 54);
                Line(center + dx, 85 + dy, center + dx * 9 / 10, 85 + dy * 9 / 10, circuit);
                if (i % 4 == 0)
                    Box(center + dx - 2, 83 + dy, 5, 5, boss.Exposed ? Rgb(0xa8465f) : Rgb(0x507987));
            }
            Halo(center, 85, 39, boss.Exposed ? Pink : Violet, 0.06f);
            Disc(center, 85, 23, steel);
            Disc(center, 85, 19, dark);
            int glow = 7 + Mathf.RoundToInt(Mathf.PingPong(run.Elapsed * 11, 4));
            Disc(center, 85, glow, circuit);
            for (int y = 38; y < 150; y += 9)
            {
                Box(center - 75, y, 6, 1, steel);
                Box(center + 70, y, 6, 1, steel);
            }
            for (int x = -Wrap(scroll / 3, 98); x < Width + 60; x += 98)
            {
                Box(x, 32, 5, 133, steel);
                Box(x + 1, 36, 1, 127, circuit);
                Line(x + 4, 49, x + 27, 35, steel);
                Line(x + 4, 137, x + 27, 153, steel);
            }
        }

        private Color32 EnvironmentAccent(float worldX)
        {
            if (levelIndex != 3)
                return LevelColors[levelIndex];
            TrapSector sector = run.Level.SectorAt(worldX);
            if (sector.Count > 1)
                return Gold;
            return sector.PatternAt(0).Kind switch
            {
                TrapKind.Mine => Violet,
                TrapKind.Pulse => Blue,
                _ => Teal
            };
        }

        private void PaintThemedPlatform(int x, int y, int width, int height, Color32 accent)
        {
            Color32 baseColor = Color32.Lerp(BackTop[ThemeIndex], Structural[ThemeIndex], 0.53f);
            Color32 fastener = Color32.Lerp(Structural[ThemeIndex], accent, 0.3f);
            Box(x, y, width, height, baseColor);
            Box(x, y, width, 1, Color32.Lerp(accent, White, 0.25f));
            Box(x, y + 1, width, Mathf.Min(2, height - 1), accent);
            if (height <= 3)
                return;
            Box(x, y + 3, width, 1, Ink);
            int interval = levelIndex == 1 ? 13 : levelIndex == 2 ? 9 : 15;
            for (int tile = 3; tile < width - 2; tile += interval)
            {
                Box(x + tile, y + 5, 2, 1, fastener);
                if (height > 10)
                    Box(x + tile + 2, y + 8, Mathf.Min(5, width - tile - 2), 3, Structural[ThemeIndex]);
            }
            if (height > 14)
                Box(x, y + 13, width, 1, Structural[ThemeIndex]);
        }

        private Color32 CurrentHazardColor()
        {
            if (run.Dispatcher is DispatcherChase dispatcher)
                return dispatcher.Phase == TrapPhase.Warning ? Gold : Pink;
            if (run.Boss is BossEncounter boss && boss.AimingAtBoss && boss.Phase == TrapPhase.Warning)
                return Gold;
            if (run.Boss != null && run.Boss.Phase == TrapPhase.Scanning ||
                run.Boss == null && (run.Trap.Phase == TrapPhase.Scanning || run.Trap.PracticeShot))
                return LevelColors[levelIndex];
            TrapKind kind = run.Boss?.ShotKind ?? run.Trap.LockedKind;
            return kind == TrapKind.Mine ? Gold : kind == TrapKind.Pulse ? Blue : Pink;
        }

        private void PaintLevelHud()
        {
            Box(0, 0, Width, 25, Ink);
            Box(0, 24, Width, 1, Steel);
            Box(8, 5, 3, 14, LevelColors[levelIndex]);
            Box(113, 20, 94, 2, Steel);
            Box(221, 5, 90, 14, Slate);
            Box(221, 5, 2, 14, CurrentHazardColor());

            if (run.Dispatcher is DispatcherChase dispatcher)
            {
                for (int i = 0; i < 2; i++)
                    Box(114 + i * 46, 20, 44, 2, i < dispatcher.Inserted ? Teal : i < dispatcher.Inserted + dispatcher.Carried ? Gold : Steel);
            }
            else if (run.Boss is BossEncounter boss)
            {
                int bars = boss.Exposed ? boss.HitsToWin : 3;
                for (int i = 0; i < bars; i++)
                {
                    if (boss.Exposed)
                        Box(114 + i * (93 / bars), 20, 93 / bars - 2, 2, i < boss.HitsToWin - boss.Damage ? Pink : Steel);
                    else
                    {
                        Color32 live = boss.RelayOnline(i) ? Teal : Steel;
                        Box(114 + i * 31, 20, 13, 2, boss.RelayPrimed(i) ? Steel : live);
                        Box(129 + i * 31, 20, 13, 2, live);
                    }
                }
            }
            else
            {
                float progress = Mathf.InverseLerp(run.Level.Spawn.x, run.Exit.center.x, run.Runner.Position.x);
                Box(113, 20, Mathf.RoundToInt(94 * progress), 2, LevelColors[levelIndex]);
            }
        }

        private void DrawLevelHud()
        {
            GUI.contentColor = White;
            GUI.Label(new Rect(15, 1, 98, 14), run.Level.Name, heading);
            GUI.contentColor = MutedText;
            GUI.Label(new Rect(16, 13, 96, 10), $"ATTEMPT {run.Attempts}", smallText);
            GUI.contentColor = White;
            GUI.Label(new Rect(113, 1, 94, 18), $"{run.Elapsed:0.0}s", timerStyle);
            GUI.contentColor = CurrentHazardColor();
            string status = run.Dispatcher != null ? $"BATTERIES  {run.Dispatcher.Inserted}/2" : run.Boss == null ? TrapStatus() :
                run.Boss.AimingAtBoss && run.Boss.Phase == TrapPhase.Warning ? "RETURN ALIGNED" :
                run.Boss.HasCharge ? "BOOST READY" :
                run.Boss.Exposed ? $"CORE  {run.Boss.HitsToWin - run.Boss.Damage}/{run.Boss.HitsToWin}" : $"RELAYS  {run.Boss.RemainingRelays}/3";
            GUI.Label(new Rect(228, 5, 80, 13), status, cardTitle);
            GUI.contentColor = Color.white;
        }

        private void PaintCoreCables(BossEncounter boss)
        {
            int coreX = Mathf.RoundToInt(boss.Core.center.x) - scroll;
            int coreY = Mathf.RoundToInt(boss.Core.center.y);
            for (int i = 0; i < boss.RelayCount; i++)
            {
                Rect relay = boss.Relay(i);
                int x = Mathf.RoundToInt(relay.center.x) - scroll;
                int y = Mathf.RoundToInt(relay.yMax);
                int row = 153 + i * 3;
                Color32 cable = boss.RelayOnline(i) ? new Color32(55, 116, 121, 255) : new Color32(54, 46, 64, 255);
                Line(x, y - 6, x, row, cable);
                Line(x, row, coreX - 18 + i * 6, row, cable);
                if (!boss.Exposed)
                {
                    int conduit = coreX - 18 + i * 6;
                    Line(conduit, row, conduit, coreY, cable);
                    Line(conduit, coreY, coreX, coreY, cable);
                }
            }
        }

        private void PaintCoreBody(BossEncounter boss, Color32 shell)
        {
            Rect core = boss.Core;
            int x = Mathf.RoundToInt(core.center.x) - scroll;
            int y = Mathf.RoundToInt(core.center.y);
            bool aligned = boss.AimingAtBoss && boss.Phase == TrapPhase.Warning;
            if (!boss.Exposed)
            {
                Disc(x, y, 18, new Color32(37, 83, 91, 255));
                Disc(x, y, 16, Ink);
                for (int n = -12; n <= 12; n += 6)
                    Box(x + n, y - 16, 3, 1, Teal);
            }

            int separation = boss.Exposed ? 6 : 1;
            Color32 flank = Color32.Lerp(shell, Ink, 0.35f);
            Box(x - 17 - separation, y - 6, 13, 13, flank);
            Box(x + 5 + separation, y - 6, 13, 13, flank);
            Box(x - 15 - separation, y - 5, 10, 2, shell);
            Box(x + 6 + separation, y - 5, 10, 2, shell);
            Box(x - 9, y - 10, 18, 20, Ink);
            Box(x - 7, y - 8, 14, 16, flank);
            Disc(x, y, aligned ? 8 : 6, shell);
            Disc(x, y, aligned ? 4 : 3, White);

            float left = shieldFlashUntil - run.Elapsed;
            if (left > 0)
            {
                int radius = Mathf.RoundToInt(Mathf.Lerp(30, 12, left / 0.85f));
                Color32 sparks = Color32.Lerp(Steel, Teal, left / 0.85f);
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    int px = x + Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                    int py = y + Mathf.RoundToInt(Mathf.Sin(angle) * radius);
                    Box(px, py, i % 2 + 1, 2, sparks);
                }
            }
        }
    }
}

