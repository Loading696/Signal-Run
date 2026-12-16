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
            Color32 top = BackTop[ThemeIndex];
            Color32 floor = BackFloor[ThemeIndex];
            Color32 structural = Structural[ThemeIndex];
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, Color32.Lerp(top, floor, y / (float)Height));

            switch (levelIndex)
            {
                case 0:
                    PaintScannerGallery(top, structural);
                    break;
                case 1:
                    PaintMineShaft(top, structural);
                    break;
                case 2:
                    PaintPulseLaboratory(top, structural);
                    break;
                case 3:
                    PaintRelayWorks(top, structural);
                    break;
                case Course.ConveyorIndex:
                    PaintFoundryBackdrop();
                    break;
                case 5:
                    PaintReactorVault(top, structural);
                    break;
            }
        }

        private void PaintScannerGallery(Color32 dark, Color32 metal)
        {
            int offset = Wrap(scroll / 3, 104);
            for (int i = -1; i < 4; i++)
            {
                int x = 56 + i * 104 - offset;
                Box(x - 48, 39, 96, 123, dark);
                Box(x - 47, 40, 94, 1, metal);
                Box(x - 44, 48, 3, 112, metal);
                Box(x + 41, 48, 3, 112, metal);
                Disc(x, 81, 31, metal);
                Disc(x, 81, 29, new Color32(16, 38, 45, 255));
                Disc(x, 81, 23, dark);
                for (int arm = 0; arm < 8; arm++)
                {
                    float angle = arm * Mathf.PI / 4;
                    int dx = Mathf.RoundToInt(Mathf.Cos(angle) * 28);
                    int dy = Mathf.RoundToInt(Mathf.Sin(angle) * 28);
                    Line(x + dx, 81 + dy, x + dx / 3, 81 + dy / 3, metal);
                }
                Disc(x, 81, 8, metal);
                Disc(x, 81, 6, new Color32(35, 101, 105, 255));
                int scan = x - 21 + Mathf.RoundToInt(Mathf.PingPong(run.Elapsed * 14 + i * 11, 42));
                Box(scan, 57, 1, 49, new Color32(49, 112, 111, 255));
                Box(x - 35, 124, 70, 2, metal);
                Box(x - 20, 135, 40, 3, metal);
            }
            Box(0, 40, Width, 2, metal);
        }

        private void PaintMineShaft(Color32 dark, Color32 rock)
        {
            int offset = Wrap(scroll / 4, 36);
            for (int i = -1; i < 11; i++)
            {
                int x = i * 36 - offset;
                int notch = 47 + Wrap((i + scroll / 144) * 11, 32);
                Box(x, 29, 34, notch - 29, rock);
                Line(x, notch, x + 24, notch + 6, rock);
                Line(x + 24, notch + 6, x + 35, notch - 4, rock);
                int ridge = 132 - Wrap((i + scroll / 144) * 23, 26);
                Box(x, ridge, 36, 34, Color32.Lerp(dark, rock, 0.53f));
                Line(x + 3, ridge + 5, x + 28, ridge + 12, rock);
                Box(x + 16, ridge + 9, 3, 4, new Color32(120, 81, 140, 255));
                Box(x + 19, ridge + 13, 2, 1, new Color32(146, 111, 157, 255));
            }

            for (int x = 32 - Wrap(scroll / 2, 105); x < Width + 35; x += 105)
            {
                Line(x - 23, 28, x, 101, Steel);
                Line(x + 23, 28, x, 101, Steel);
                Box(x - 3, 55, 6, 112, Slate);
                Box(x - 2, 55, 1, 112, rock);
                Box(x - 10, 54, 20, 4, Ink);
                Box(x - 6, 55, 12, 1, new Color32(138, 108, 91, 255));
            }
        }

        private void PaintPulseLaboratory(Color32 dark, Color32 steel)
        {
            for (int y = 47; y <= 144; y += 23)
            {
                Box(0, y, Width, 3, steel);
                Box(0, y + 1, Width, 1, new Color32(50, 84, 125, 255));
                int offset = Wrap(Mathf.RoundToInt(run.Elapsed * 28) + scroll / 3 + y, 52);
                for (int x = -offset; x < Width; x += 52)
                    Box(x, y + 1, 9, 1, new Color32(101, 132, 182, 255));
            }
            for (int x = 32 - Wrap(scroll / 3, 81); x < Width + 38; x += 81)
            {
                Box(x - 13, 46, 26, 107, steel);
                Box(x - 10, 53, 20, 92, dark);
                Box(x - 2, 52, 4, 89, new Color32(58, 97, 150, 255));
                Box(x - 1, 62, 1, 63, new Color32(92, 130, 179, 255));
                for (int y = 61; y <= 137; y += 13)
                {
                    Box(x - 9, y, 18, 3, steel);
                    Box(x - 8, y, 16, 1, new Color32(66, 103, 148, 255));
                }
            }
        }

        private void PaintRelayWorks(Color32 dark, Color32 steel)
        {
            int offset = Wrap(scroll / 3, 76);
            for (int i = -1; i < 6; i++)
            {
                int x = 11 + i * 76 - offset;
                int sourceX = scroll + x;
                Color32 zone = EnvironmentAccent(sourceX);
                Color32 trim = Color32.Lerp(steel, zone, 0.23f);
                Box(x, 35, 66, 115, steel);
                Box(x + 2, 38, 62, 109, dark);
                Box(x + 5, 47, 54, 82, Slate);
                for (int port = 0; port < 3; port++)
                {
                    int px = x + 12 + port * 14;
                    Box(px, 55, 8, 41, steel);
                    Box(px + 2, 58, 4, 32, Ink);
                    Box(px + 3, 63 + port * 5, 2, 12, trim);
                }
                Line(x + 7, 126, x + 57, 78, trim);
                Box(x + 5, 134, 54, 2, trim);
                Box(x + 8, 139, 5, 2, trim);
                Box(x + 17, 139, 5, 2, trim);
            }
            for (int x = -Wrap(scroll / 2, 24); x < Width; x += 24)
                Line(x, 154, x + 7, 146, steel);
        }

        private void PaintReactorVault(Color32 dark, Color32 steel)
        {
            var boss = run.Boss;
            Color32 circuit = boss.Exposed ? new Color32(103, 53, 80, 255) : new Color32(73, 95, 106, 255);
            int center = 237 - scroll / 4;
            for (int ring = 0; ring < 3; ring++)
            {
                int radius = 72 - ring * 12;
                Disc(center, 85, radius, ring == 0 ? steel : circuit);
                Disc(center, 85, radius - 2, dark);
            }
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

