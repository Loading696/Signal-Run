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
            switch (levelIndex - Course.ChapterSize)
            {
                case 0: PaintSmelter(); break;
                case 1: PaintFreightPort(); break;
                case 2: PaintVerticalShaft(); break;
                case 3: PaintSubstation(); break;
                case 4: PaintSortingLine(); break;
                case 5: PaintDispatchCity(); break;
            }
        }

        private void PaintSmelter()
        {
            Horizon(0x211522, 0x893828, 0x2a1721, 120);
            Skyline(5, 135, 85, 0x4a2628, 0x9a4b31);
            for (int x = 56 - Wrap(scroll / 3, 132); x < Width + 51; x += 132)
            {
                Color32 iron = Rgb(0x271a24);
                Box(x - 21, 24, 42, 117, iron);
                for (int y = 33; y < 94; y += 14)
                {
                    Box(x - 24, y, 48, 4, Rgb(0x432428));
                    Box(x - 15, y + 6, 30, 2, Rgb(0x833e28));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    int pipe = x + side * 37;
                    Box(pipe - 4, 25, 9, 126, iron);
                    Box(pipe - 2, 28, 2, 120, Rgb(0x67332b));
                    for (int j = 0; j < 5; j++) Box(pipe - 6, 42 + j * 23, 13, 4, iron);
                }
                Disc(x, 109, 29, iron);
                Disc(x, 109, 21, Rgb(0x793328));
                Disc(x, 109, 16, Rgb(0xbf5629));
                Box(x - 16, 109, 33, 22, Rgb(0xbf5629));
                Box(x - 11, 109, 23, 22, Rgb(0xd57b36));
                for (int j = -2; j <= 2; j++) Box(x + j * 6 - 1, 92, 3, 40, iron);
                Box(x - 35, 122, 70, 30, iron);
                Box(x - 6, 122, 12, 31, Rgb(0xb24b2a));
                for (int i = 0; i < 7; i++)
                    Box(x - 4, 122 + Wrap((int)(run.Elapsed * 19) + i * 5, 32), 6, 3, Rgb(0xd77834));
                Halo(x, 114, 32, Copper, 0.1f);
            }
            for (int y = 35; y < Height; y++)
                BlendPixels(0, y, Width, 1, Ink, 0.30f * Mathf.SmoothStep(0, 1, (y - 35) / 55f));
            Motes(Gold, 12, 2);
        }

        private void PaintFreightPort()
        {
            Horizon(0x172b42, 0x6a8684, 0x192f3a, 90);
            Skyline(7, 115, 39, 0x43616a, 0x799592);
            Skyline(5, 134, 38, 0x2c4655, 0x8a7561);
            Color32 beam = Rgb(0x192c3b);
            for (int x = 48 - Wrap(scroll / 3, 166); x < Width + 42; x += 166)
            {
                Box(x - 6, 35, 11, 115, beam);
                Box(x - 30, 56, 134, 5, beam);
                Line(x, 34, x + 101, 56, beam);
                Line(x, 34, x - 28, 56, beam);
                for (int j = -26; j <= 94; j += 12)
                    Line(x + j, 56, x + j + 6, 61, Rgb(0x426071));
                Box(x - 24, 60, 17, 12, beam);
                Box(x + 4, 61, 13, 9, beam);
                Box(x + 6, 62, 9, 4, Rgb(0x97795c));
                float phase = (x + scroll / 3) * 0.017f;
                int hook = x + 58 + Mathf.RoundToInt(Mathf.Sin(run.Elapsed * 0.4f + phase) * 21);
                int y = 88 + Mathf.RoundToInt(Mathf.Cos(run.Elapsed * 0.5f + phase) * 9);
                Box(hook - 6, 60, 1, y - 60, beam);
                Box(hook + 6, 60, 1, y - 60, beam);
                Box(hook - 18, y, 37, 17, beam);
                for (int j = -16; j < 17; j += 4)
                    Box(hook + j, y + 2, 3, 13, Rgb(0x674747));
            }
            for (int x = -Wrap(scroll / 2, 93); x < Width; x += 93)
                for (int row = 0; row < 2; row++)
                {
                    int y = 137 - row * 17;
                    int left = x + row * 12;
                    Box(left, y, 45, 16, beam);
                    for (int j = 2; j < 43; j += 5)
                        Box(left + j, y + 1, 3, 13, Rgb(row == 0 ? 0x3c4651 : 0x264853));
                }
        }

        private void PaintVerticalShaft()
        {
            Horizon(0x446986, 0x7998a4, 0x11223b, 51);
            Ridge(7, 132, 72, 0x446380);
            Ridge(4, 156, 80, 0x293f5e);
            for (int j = 0; j < 18; j++)
            {
                int x = Wrap(j * 71 - scroll / 5 + (int)(run.Elapsed * 3), 427) - 103;
                BlendPixels(x, 42 + Detail(j, 69), 58 + j * 2, 3 + j % 4, Rgb(0xb4c5c6), 0.16f);
            }
            for (int x = 27 - Wrap(scroll / 2, 119); x < Width + 28; x += 119)
            {
                Color32 frame = Rgb(0x17273b);
                Box(x - 9, 25, 18, 139, frame);
                for (int j = 0; j < 9; j++)
                {
                    int y = 27 + j * 16;
                    Line(x - 7, y, x + 7, y + 14, Rgb(0x3e536b));
                    Line(x + 7, y, x - 7, y + 14, Rgb(0x3e536b));
                    Box(x - 12, y, 24, 2, frame);
                }
                Box(x + 16, 25, 1, 137, frame);
                Box(x + 24, 25, 1, 137, frame);
                int car = 47 + (int)Mathf.PingPong(run.Elapsed * 9 + (x + scroll / 2) * 0.6f, 68);
                Box(x + 12, car, 17, 34, frame);
                for (int j = 0; j < 4; j++)
                    Box(x + 14, car + 3 + j * 7, 13, 5, Rgb(0x39516c));
            }
        }

        private void PaintSubstation()
        {
            Horizon(0x18142e, 0x493568, 0x181627, 102);
            Skyline(6, 134, 55, 0x2f2449, 0x625586);
            for (int x = -53 - Wrap(scroll / 3, 106); x < Width + 33; x += 106)
            {
                Color32 casing = Rgb(0x201c36);
                HangingCable(x, 40, 106, 20, casing);
                HangingCable(x, 40, 106, 12, casing);
                Box(x - 9, 32, 18, 120, casing);
                Box(x - 3, 34, 6, 85, Rgb(0x7763a9));
                for (int i = 0; i < 10; i++)
                {
                    int y = 46 + i * 7;
                    int w = 12 + Mathf.Abs(i - 5) * 2;
                    Box(x - w, y, w * 2, 5, casing);
                    float pulse = 0.5f + 0.5f * Mathf.Cos(run.Elapsed * 2 - i * 0.62f);
                    Box(x - w + 1, y + 1, w * 2 - 2, 2,
                        Color32.Lerp(Rgb(0x443456), Rgb(0x8963a1), pulse));
                }
                Box(x - 21, 116, 42, 37, casing);
                for (int i = -2; i <= 2; i++)
                    Box(x + i * 7 - 2, 121, 4, 22, Rgb(0x403353));
                Halo(x, 74, 25, Violet, 0.04f);
            }
            Motes(Violet, 4, -2);
        }

        private void PaintSortingLine()
        {
            Horizon(0x151d27, 0x494237, 0x1f2027, 85);
            Color32 steel = Rgb(0x19202a);
            for (int x = -Wrap(scroll / 4, 37); x < Width; x += 37)
            {
                Box(x, 32, 4, 124, steel);
                for (int y = 52; y < 145; y += 22)
                {
                    Box(x, y, 37, 3, steel);
                    int w = 12 + Detail(x + scroll / 4 + y, 16);
                    Box(x + 6, y - 16, w, 16, Rgb(0x393435));
                    Box(x + 8, y - 14, 5, 3, Rgb(0x715946));
                }
            }
            Box(0, 110, Width, 6, steel);
            for (int x = -Wrap(scroll / 3 - (int)(run.Elapsed * 10), 53); x < Width; x += 53)
            {
                Box(x, 96, 19, 14, Rgb(0x564438));
                Box(x + 8, 96, 3, 14, Rgb(0x806446));
                Box(x + 3, 101, 4, 3, Rgb(0x9a8358));
            }
            Box(0, 30, Width, 6, steel);
            for (int x = 56 - Wrap(scroll / 2, 122); x < Width + 49; x += 122)
            {
                float phase = run.Elapsed * 0.75f + (x + scroll / 2) * 0.04f;
                int elbow = x + (int)(17 * Mathf.Cos(phase));
                int end = elbow + (int)(27 * Mathf.Sin(phase));
                int y = 74 + (int)(9 * Mathf.Sin(phase * 2));
                for (int j = -4; j <= 4; j++)
                {
                    Color32 plate = Mathf.Abs(j) < 3 ? Rgb(0x536064) : steel;
                    Line(x + j, 35, elbow + j, 58, plate);
                    Line(elbow + j, 58, end + j, y, plate);
                }
                Disc(elbow, 58, 7, steel);
                Disc(elbow, 58, 3, Rgb(0x977044));
                Box(end - 7, y, 15, 4, steel);
                Box(end - 7, y + 3, 2, 6, steel);
                Box(end + 6, y + 3, 2, 6, steel);
            }
            BlendPixels(0, 25, Width, Height - 25, Ink, 0.18f);
        }

        private void PaintDispatchCity()
        {
            Horizon(0x120f28, 0x673752, 0x191426, 91);
            for (int j = 0; j < 52; j++)
                Box(Wrap(Detail(j, 353) - scroll / 10, 353), 27 + Detail(j + 11, 51), 1, 1, Rgb(0x916984));
            int moon = 239 - scroll / 9;
            Halo(moon, 61, 31, Rgb(0xc28695), 0.08f);
            Disc(moon, 61, 15, Rgb(0xbc8490));
            Skyline(8, 110, 53, 0x4a2d4b, 0x845278);
            Skyline(5, 134, 64, 0x30213c, 0x895369);
            Skyline(3, 155, 56, 0x19182d, 0x625077);
            for (int x = 22 - Wrap(scroll / 2, 178); x < Width + 36; x += 178)
            {
                Color32 girder = Rgb(0x131221);
                Box(x, 25, 9, 133, girder);
                Box(x + 2, 31, 1, 126, Rgb(0x553047));
                for (int j = 0; j < 3; j++)
                    Line(x + 8, 62 + j, x + 47, 25 + j, girder);
                Box(x + 9, 65, 12, 31, girder);
                for (int j = 0; j < 4; j++)
                    Box(x + 12, 69 + j * 6, 6, 3, Rgb(0x99476c));
            }
            for (int i = 0; i < 44; i++)
            {
                int x = Wrap(Detail(i, 327) - scroll / 2 - (int)(run.Elapsed * 24), 327);
                int y = 26 + Wrap(Detail(i + 17, 128) + (int)(run.Elapsed * 70), 128);
                Line(x, y, x - 1, y + 3, Rgb(0x503655));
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
            Box(x + w / 2 - 4, y - 5, 8, reach + 6, Ink);
            Box(x + w / 2 - 3, y - 5, 6, reach + 6, Steel);
            Box(x + w / 2 - 2, y - 5, 1, reach + 5, MutedText);
            Box(x - 1, y + reach - 1, w + 2, 7, Ink);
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
                airborne ? 0 : 1 + (tick / 2) % 8, !airborne, 100);

        }
    }
}
