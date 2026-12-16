using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private int ThemeIndex => Mathf.Min(levelIndex, Course.ChapterSize);
        private static readonly Color32 Copper = new Color32(184, 102, 57, 255);
        private static readonly Color32 FoundryBlack = new Color32(20, 17, 23, 255);

        private void PaintFoundryLevel()
        {
            int district = levelIndex - Course.ChapterSize;
            Color32 accent = LevelColors[levelIndex];
            Color32 distance = Color32.Lerp(FoundryBlack, accent, 0.13f);
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, Color32.Lerp(FoundryBlack, distance, y / 180f));

            int spacing = district == 2 ? 72 : district == 4 ? 113 : 94;
            for (int x = -Wrap(scroll / 3, spacing) - spacing; x < Width; x += spacing)
            {
                Color32 iron = Color32.Lerp(distance, Copper, 0.19f);
                Box(x + 10, 25, 4, 137, iron);
                Box(x + spacing - 14, 25, 4, 137, iron);
                Box(x + 12, 40, spacing - 26, 2, iron);
                Box(x + 12, 134, spacing - 26, 2, iron);
                if (district == 1 || district == 3)
                {
                    Line(x + 13, 42, x + spacing - 15, 75, iron);
                    Line(x + 13, 109, x + spacing - 15, 76, iron);
                    Box(x + 16, 86, spacing - 33, 2, iron);
                }
                else if (district == 2 || district == 5)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Box(x + 22 + i * 7, 57, 3, 60, iron);
                        Box(x + 22 + i * 7, 61 + i * 6, 3, 3, Color32.Lerp(iron, accent, 0.22f));
                    }
                }
                else if (district == 4)
                {
                    Box(x + 24, 53, 65, 34, iron);
                    Box(x + 26, 55, 61, 30, distance);
                    for (int i = 0; i < 8; i++)
                        Box(x + 29 + i * 7, 58, 4, 3 + Wrap(i * 5 + run.WorldTick / 24, 18), iron);
                }
                else
                {
                    Box(x + 18, 83, spacing - 36, 22, iron);
                    for (int i = 24; i < spacing - 23; i += 9)
                        Box(x + i, 89, 4, 8, distance);
                }

                Box(x + spacing / 2 - 12, 42, 24, 2, Color32.Lerp(iron, Gold, 0.42f));
                Box(x + spacing / 2 - 9, 44, 18, 1, Color32.Lerp(iron, Copper, 0.35f));
            }

            for (int i = 0; i < 16; i++)
            {
                int x = Wrap(i * 97 - scroll / 5 + run.WorldTick / 12, 364) - 22;
                int y = 148 - Wrap(i * 17 + run.WorldTick / 10, 104);
                BlendPixels(x, y, 1, 1, Copper, 0.40f);
            }
        }

        private void PaintFactory(FactoryLayout factory)
        {
            int tick = run.WorldTick;
            for (int index = 0; index < factory.Machines.Length; index++)
            {
                FactoryMachine machine = factory.Machines[index];
                if (!factory.Available(machine, tick))
                    continue;

                Rect bounds = machine.Area;
                if (machine.Kind == MachineKind.Rail)
                {
                    if (machine.Travel == Vector2.zero)
                        continue;
                    Rect deck = machine.PlatformAt(tick);
                    bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, bounds.xMin + machine.Travel.x),
                        Mathf.Min(bounds.yMin, bounds.yMin + machine.Travel.y),
                        Mathf.Max(bounds.xMax, bounds.xMax + machine.Travel.x),
                        Mathf.Max(bounds.yMax, bounds.yMax + machine.Travel.y));
                    if (FactoryOffscreen(bounds))
                        continue;
                    PaintMovingDeck(machine, deck);
                }
                else if (!FactoryOffscreen(bounds))
                {
                    if (machine.Kind == MachineKind.Belt)
                        PaintFactoryBelt(factory, machine, tick, index);
                    else if (machine.Kind == MachineKind.Press)
                        PaintFactoryPress(machine, tick);
                    else
                        PaintFactoryField(machine, tick, index);
                }
            }
        }

        private void PlayFactoryCues(int previousTick)
        {
            if (run.Level.Factory == null || run.WorldTick <= previousTick)
                return;
            for (int i = 0; i < run.Level.Factory.Machines.Length; i++)
            {
                FactoryMachine machine = run.Level.Factory.Machines[i];
                if ((machine.Kind != MachineKind.Press && machine.Kind != MachineKind.Field) ||
                    Mathf.Abs(machine.Area.center.x - run.Runner.Position.x) > 102 ||
                    !run.Level.Factory.Available(machine, run.WorldTick))
                    continue;
                bool field = machine.Kind == MachineKind.Field;
                TrapPhase phase = field ? run.Fields.Phase(i, run.WorldTick) : machine.Phase(run.WorldTick);
                if (field ? run.Fields.Changed(i, run.WorldTick) : phase != machine.Phase(previousTick))
                    audio.MachineCue(machine.Kind, phase);
            }
        }

        private bool FactoryOffscreen(Rect bounds) => bounds.xMax < scroll - 8 || bounds.xMin > scroll + Width + 8;

        private void PaintFactoryBelt(FactoryLayout factory, FactoryMachine machine, int tick, int index)
        {
            Rect area = machine.Area;
            int x = Mathf.RoundToInt(area.xMin) - scroll;
            int y = Mathf.RoundToInt(area.yMin);
            int w = Mathf.RoundToInt(area.width);
            RunnerState rider = run.Runner;
            bool occupied = rider.BeltSlot == index + 1;
            bool reversing = occupied ? rider.BeltAge < FactoryLayout.BeltWindup : machine.BeltReversing(tick);
            Color32 paint = reversing && tick / 7 % 2 == 0 ? White : Gold;
            float speed = factory.BeltSpeed(machine, rider, tick, index);
            int direction = occupied ? rider.BeltTargetDirection : machine.BeltDirection(tick) * (reversing ? -1 : 1);
            int travel = Mathf.RoundToInt(Mathf.Abs(speed) / 9 * (tick % 120) / 30f);
            Box(x, y, w, 9, FoundryBlack);
            Box(x, y, w, 1, paint);
            Box(x, y + 7, w, 1, Copper);
            for (int i = 4 + Wrap(direction * travel, 10); i < w - 4; i += 10)
            {
                int arrow = direction;
                Line(x + i, y + 2, x + i + 2 * arrow, y + 4, paint);
                Line(x + i + 2 * arrow, y + 4, x + i, y + 6, paint);
            }
        }

        private void PaintMovingDeck(FactoryMachine machine, Rect deck)
        {
            int originX = Mathf.RoundToInt(machine.Area.center.x) - scroll;
            int originY = Mathf.RoundToInt(machine.Area.center.y);
            int endX = originX + Mathf.RoundToInt(machine.Travel.x);
            int endY = originY + Mathf.RoundToInt(machine.Travel.y);
            Line(originX, originY, endX, endY, Copper);
            Line(originX + 2, originY + 2, endX + 2, endY + 2, Steel);
            Box(originX - 2, originY - 2, 5, 5, Steel);
            Box(endX - 2, endY - 2, 5, 5, Steel);
            int x = Mathf.RoundToInt(deck.xMin) - scroll;
            int y = Mathf.RoundToInt(deck.yMin);
            int w = Mathf.RoundToInt(deck.width);
            Box(x, y, w, 7, Slate);
            Box(x + 1, y, w - 2, 1, White);
            Box(x + 1, y + 1, w - 2, 1, Teal);
            Box(x + 3, y + 4, w - 6, 1, Copper);
            Box(x + 4, y + 7, 5, 2, Gold);
            Box(x + w - 9, y + 7, 5, 2, Gold);
        }

        private void PaintFactoryPress(FactoryMachine machine, int tick)
        {
            Rect area = machine.Area;
            int x = Mathf.RoundToInt(area.xMin) - scroll;
            int y = Mathf.RoundToInt(area.yMin);
            int w = Mathf.RoundToInt(area.width);
            int h = Mathf.RoundToInt(area.height);
            TrapPhase state = machine.Phase(tick);
            int local = machine.Tick(tick);
            float retract = Mathf.Clamp01(local / 23f);
            int reach = state == TrapPhase.Active ? h - 5 : 6 + Mathf.RoundToInt((h - 11) * (1 - retract));
            Color32 light = state == TrapPhase.Active ? Pink : state == TrapPhase.Warning ? Gold : Copper;
            Box(x - 4, y - 10, w + 8, 8, FoundryBlack);
            Box(x - 2, y - 8, w + 4, 4, Copper);
            Box(x + w / 2 - 3, y - 5, 6, reach + 6, Steel);
            Box(x, y + reach, w, 5, Slate);
            Box(x, y + reach + 3, w, 2, light);
            for (int i = 3; i < w - 2; i += 6)
                Box(x + i, y + reach + 1, 2, 1, White);

            if (state == TrapPhase.Warning)
            {
                for (int line = y + 13; line < y + h; line += 6)
                {
                    Box(x, line, 1, 3, light);
                    Box(x + w - 1, line, 1, 3, light);
                }
                DrawHazardMeter(x + w / 2, y - 13, Mathf.InverseLerp(machine.Period - 101, machine.Period - 36, local), light);
            }
            else if (state == TrapPhase.Active)
            {
                int sparks = (local + x) & 7;
                for (int i = 0; i < 5; i++)
                    BlendPixels(x - sparks + i * (w + 10) / 4, y + h - 1 - Wrap(i * 4 + sparks, 9), 2, 1,
                        Gold, 0.85f);
            }
        }

        private void PaintFactoryField(FactoryMachine machine, int tick, int index)
        {
            int x = Mathf.RoundToInt(machine.Area.center.x) - scroll;
            int y = Mathf.RoundToInt(machine.Area.center.y);
            int radius = Mathf.RoundToInt(machine.Area.width * 0.5f);
            TrapPhase state = run.Fields.Phase(index, tick);
            Color32 color = state == TrapPhase.Active ? White : Color32.Lerp(Violet, White, run.Fields.Charge(index, tick) * 0.48f);
            Disc(x, y, 5, FoundryBlack);
            Disc(x, y, 3, state == TrapPhase.Scanning ? Steel : Violet);
            if (state == TrapPhase.Scanning)
                return;
            DrawFieldRing(x, y, radius, color, tick, 1);
            if (state == TrapPhase.Active)
            {
                DrawFieldRing(x, y, radius - 3, Violet, -tick, 0.8f);
                for (int i = 0; i < 6; i++)
                {
                    float angle = (tick / 6f + i) * Mathf.PI / 3;
                    int dx = Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                    int dy = Mathf.RoundToInt(Mathf.Sin(angle) * radius);
                    Line(x + dx / 4, y + dy / 4, x + dx, y + dy, Violet);
                }
            }
        }

        private void DrawFieldRing(int x, int y, int radius, Color32 tint, int tick, float opacity)
        {
            for (int i = 0; i < 60; i++)
            {
                if (Wrap(i + tick / 4, 6) > 3)
                    continue;
                float angle = i * Mathf.PI / 30;
                BlendPixels(x + Mathf.RoundToInt(radius * Mathf.Cos(angle)),
                    y + Mathf.RoundToInt(radius * Mathf.Sin(angle)), 2, 1, tint, opacity);
            }
        }

        private void PaintMachineImpact(FactoryMachine machine, float opacity)
        {
            Rect area = machine.Area;
            int x = Mathf.RoundToInt(area.xMin) - scroll;
            int y = Mathf.RoundToInt(area.yMin);
            if (machine.Kind == MachineKind.Field)
            {
                DrawFieldRing(Mathf.RoundToInt(area.center.x) - scroll, Mathf.RoundToInt(area.center.y),
                    Mathf.RoundToInt(area.width / 2), White, run.WorldTick, opacity);
            }
            else
                BlendPixels(x, y, Mathf.RoundToInt(area.width), Mathf.RoundToInt(area.height), Pink, opacity * 0.40f);
        }

        private void PaintFoundryMenuHero()
        {
            Box(10, 23, 106, 89, FoundryBlack);
            for (int i = 0; i < 4; i++)
            {
                int x = 14 + i * 25;
                Box(x, 27, 3, 72, Copper);
                Box(x, 32, 24, 2, Steel);
                Box(x + 5, 36, 16, 1, Gold);
            }
            DrawFan(63, 66, 27, Time.unscaledTime * 0.54f, false);
            int travel = Mathf.RoundToInt(Mathf.PingPong(Time.unscaledTime * 25, 56));
            Box(22 + travel, 99, 34, 3, Copper);
            DrawPlayerSprite(38 + travel, 99, 1, 0, true);
        }

        private void PaintFoundryIntro(float phase)
        {
            const int floor = 113;
            int tick = Mathf.RoundToInt(phase * 82);
            int style = levelIndex - Course.ChapterSize;
            Box(202, floor, 77, 3, Steel);
            int x = 213 + Mathf.RoundToInt(52 * phase);
            int y = floor;
            bool airborne = false;
            if (style == 0)
            {
                Box(202, floor, 77, 1, Gold);
                int belt = phase < 0.48f ? 1 : -1;
                for (int i = 0; i < 7; i++)
                {
                    int arrow = 206 + Wrap(i * 10 + belt * tick / 3, 69);
                    Box(arrow, floor + 1, 3, 1, phase > 0.35f && phase < 0.48f && tick % 5 < 3 ? White : Copper);
                }
                int press = phase > 0.55f && phase < 0.83f ? 33 : 8;
                Box(248, 67, 3, press, Steel);
                Box(240, 66 + press, 19, 4, phase > 0.4f ? Gold : Steel);
                x = 219 + Mathf.RoundToInt(Mathf.Sin(Mathf.PI * phase) * 21);
                if (phase > 0.36f && phase < 0.55f)
                {
                    Box(240, 90, 1, 22, Gold);
                    Box(258, 90, 1, 22, Gold);
                }
            }
            else if (style == 1 || style == 3)
            {
                Box(220, floor, 42, 3, Ink);
                int travel = Mathf.RoundToInt(Mathf.InverseLerp(0.08f, 0.75f, phase) * 45);
                int deckX = 211 + travel;
                PreviewDeck(deckX - 7, 106, 17, Teal);
                PreviewDeck(263, 101, 15, Teal);
                x = deckX + Mathf.RoundToInt(11 * Mathf.InverseLerp(0.62f, 0.89f, phase));
                float jump = Mathf.InverseLerp(0.59f, 0.92f, phase);
                y = 106 - Mathf.RoundToInt(Mathf.Sin(jump * Mathf.PI) * 13 + jump * 5);
                airborne = jump > 0 && jump < 1;
                if (style == 3 && phase > 0.42f && phase < 0.88f)
                    DrawFieldRing(247, 102, 10, phase > 0.62f ? White : Violet, tick, 0.93f);
            }
            else if (style == 2)
            {
                int travel = Mathf.RoundToInt(Mathf.InverseLerp(0.06f, 0.66f, phase) * 33);
                Line(220, 73, 220, 112, Copper);
                Line(247, 69, 247, 99, Copper);
                PreviewDeck(210, 113 - travel, 21, Teal);
                PreviewDeck(239, 88, 25, Blue);
                float jump = Mathf.InverseLerp(0.68f, 0.96f, phase);
                x = 220 + Mathf.RoundToInt(jump * 28);
                y = 113 - travel + Mathf.RoundToInt(jump * 8 - Mathf.Sin(jump * Mathf.PI) * 8);
                airborne = jump > 0 && jump < 1;
                if (phase > 0.49f && phase < 0.85f)
                    for (int line = 202; line < 279; line += phase > 0.68f ? 3 : 7)
                        Box(line, 103, 3, 1, Blue);
            }
            else if (style == 4)
            {
                int wave = Mathf.FloorToInt((Time.unscaledTime - introductionStartedAt) / 2.8f) % 3;
                int deckY = wave == 2 ? 104 - Mathf.RoundToInt(16 * Mathf.PingPong(phase * 2, 1)) : 89;
                int deckX = wave == 1 ? 210 + Mathf.RoundToInt(24 * Mathf.PingPong(phase * 2, 1)) : 213;
                PreviewDeck(deckX, deckY, 26, wave == 0 ? Gold : Teal);
                Box(203, 114, 75, 1, Copper);
                float drop = Mathf.InverseLerp(0.43f, 0.75f, phase);
                x = deckX + 9;
                y = deckY + Mathf.RoundToInt((floor - deckY) * drop * drop);
                airborne = drop > 0 && drop < 1;
                PreviewDrone(260 - Mathf.RoundToInt(drop * 19), 75 + Mathf.RoundToInt(drop * 12), Pink);
                if (wave != 0 && phase > 0.52f)
                    DrawFieldRing(265, 100, 8, Violet, tick, 0.92f);
            }
            else
            {
                int droneX = 264 - Mathf.RoundToInt(35 * Mathf.InverseLerp(0.45f, 0.77f, phase));
                PreviewDrone(droneX, 74, Pink);
                for (int i = 0; i < 24 && phase < 0.45f; i += phase > 0.32f ? 1 : 3)
                    Box(264 - i, 79 + i, 1, 1, Pink);
                if (phase > 0.46f && phase < 0.9f)
                    DrawChaseBattery(267, 83 + Mathf.RoundToInt(Mathf.InverseLerp(0.46f, 0.68f, phase) * 23), true);
            }
            DrawPlayerSprite(x, y, style == 0 && phase > 0.5f ? -1 : 1,
                airborne ? 0 : 1 + tick % 4, !airborne, 100);

        }
    }
}
