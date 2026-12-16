using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private float introductionStartedAt;
        private float gateOpenedAt;
        private static readonly Rect IntroStart = new Rect(202, 132, 83, 16);
        private static readonly Rect IntroBack = new Rect(36, 132, 70, 16);

        private static readonly string[][] IntroLines =
        {
            new[] { "The laser predicts where you'll be.", "Leave the marked column before it fires." },
            new[] { "Mines predict where you'll land.", "They can also appear on your path.", "Land outside the marked area." },
            new[] { "The scanner predicts your height.", "Jump over a low pulse.", "Stay below a high pulse." },
            new[] { "Beams, mines and pulses share this course.", "Read the warning shape before dodging.", "The final section switches between traps." },
            new[] { "Survive three 20-second waves.", "Dodge traps and drone dashes.", "Down + Jump drops through thin decks.", "After the last wave, the far gate opens." },
            new[] { "Disable each relay with two boss attacks.", "Then dodge two sweeps to get a boost.", "Double-jump to aim a shot through Core.", "Hit Core with its own beam three times." },
            new[] { "Read the arrows before a belt reverses.", "Cross under a press while it is raised.", "Brake on a catwalk to mislead the beam." },
            new[] { "Ride the cargo decks over the pits.", "Jump across when two decks line up.", "Leave room to dodge the scanner." },
            new[] { "Ride the lifts between landings.", "Step onto the next landing near the top.", "Leave the marked height before a pulse." },
            new[] { "Ride the decks across the gaps.", "Fields charge where they expect you.", "Leave the violet ring before it fires." },
            new[] { "Survive three 20-second waves.", "The floor changes between shifts.", "Down + Jump drops through thin decks.", "The far gate opens after the last shift." },
            new[] { "Stay ahead of the electric wall.", "Chase the boss and collect its batteries.", "Press E once per battery at the socket.", "Get out before it drops." },
            new[] { "Belts carry you while you stand on them.", "Blinking arrows warn of a reversal.", "Leave the press before it drops.", "The laser accounts for the belt." }
        };

        private void UpdateIntroduction(bool enter, bool escape)
        {
            bool click = Input.GetMouseButtonDown(0);
            Vector2 point = click ? ModalPointer() : default;
            if (escape || (click && IntroBack.Contains(point)))
            {
                Restart(ScreenMode.Briefing);
                return;
            }

            if (enter || (click && IntroStart.Contains(point)))
            {
                mode = ScreenMode.Running;
                accumulator = 0;
                queuedJump = false;
                BeginBossIntro();
            }
            Paint();
        }

        private void PaintIntroduction()
        {
            Color32 accent = LevelColors[levelIndex];
            Box(28, 33, 268, 125, Ink);
            Box(26, 29, 268, 125, Steel);
            Box(27, 31, 266, 122, Ink);
            Box(26, 29, 268, 2, accent);
            Box(196, 60, 89, 61, Slate);
            Box(197, 61, 87, 59, Panel);
            Box((int)IntroBack.x, (int)IntroBack.y, (int)IntroBack.width, 16,
                IntroBack.Contains(ModalPointer()) ? Steel : Slate);
            Box((int)IntroStart.x, (int)IntroStart.y, (int)IntroStart.width, 16,
                IntroStart.Contains(ModalPointer()) ? White : accent);
            float phase = Mathf.Repeat(Time.unscaledTime - introductionStartedAt, 2.8f) / 2.8f;
            for (int x = 201; x < 280; x += 8)
                for (int y = 65; y < 115; y += 8)
                    Box(x, y, 1, 1, Steel);
            PaintIntroductionDiagram(phase);
            Box(197, 118, 87, 2, Slate);
            Box(197, 118, Mathf.RoundToInt(87 * phase), 2, accent);
        }

        private void DrawIntroduction()
        {
            GUI.contentColor = White;
            GUI.Label(new Rect(33, 33, 244, 24), run.Level.Name, menuTitle);
            for (int i = 0; i < IntroLines[levelIndex].Length; i++)
                GUI.Label(new Rect(37, 64 + i * 12, 157, 11), IntroLines[levelIndex][i], smallText);
            GUI.Label(IntroBack, "Back  [Esc]", center);
            GUI.contentColor = Ink;
            GUI.Label(IntroStart, "Start  [Enter]", center);
            GUI.contentColor = Color.white;
        }

        private void PaintIntroductionDiagram(float phase)
        {
            if (Course.IsFoundry(levelIndex))
            {
                PaintFoundryIntro(phase);
                return;
            }
            const int floor = 113;
            Box(202, floor, 77, 3, Steel);
            int runnerX = 217;
            int runnerY = floor;
            int speed = 0;
            switch (levelIndex)
            {
                case 0:
                case 3:
                    int trap = levelIndex == 0 ? 0 : Mathf.FloorToInt((Time.unscaledTime - introductionStartedAt) / 2.8f) % 3;
                    if (trap == 0)
                    {
                        if (phase < 0.62f)
                            for (int y = 66; y < floor; y += 6)
                            {
                                Box(252, y, 1, 3, Pink);
                                Box(262, y, 1, 3, Pink);
                            }
                        else if (phase < 0.88f)
                        {
                            Box(252, 66, 11, floor - 66, Pink);
                            Box(256, 66, 3, floor - 66, White);
                        }
                        runnerX = Mathf.RoundToInt(Mathf.Lerp(241, 220, Mathf.InverseLerp(0.26f, 0.67f, phase)));
                        break;
                    }
                    if (trap == 1)
                        goto case 1;
                    goto case 2;
                case 1:
                    runnerX = Mathf.RoundToInt(Mathf.Lerp(212, 266, Mathf.InverseLerp(0.13f, 0.82f, phase)));
                    runnerY -= Mathf.RoundToInt(24 * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.13f, 0.82f, phase)));
                    speed = phase < 0.48f ? -100 : 100;
                    if (phase < 0.66f)
                    {
                        Box(231, 109, 19, 1, Gold);
                        Box(237, 108, 7, 4, Gold);
                    }
                    else if (phase < 0.9f)
                        DrawMineBurst(240, floor - 1, 19, Mathf.InverseLerp(0.66f, 0.9f, phase));
                    break;
                case 2:
                    if (phase < 0.59f)
                        for (int x = 202; x < 280; x += 6)
                            Box(x, 105, 3, 1, Blue);
                    else if (phase < 0.86f)
                        Box(202, 105, 77, 4, Blue);
                    runnerX = 230;
                    runnerY -= Mathf.RoundToInt(22 * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.34f, 0.99f, phase)));
                    speed = phase < 0.65f ? -100 : 100;
                    break;
                case 4:
                    Box(208, 89, 41, 2, Teal);
                    runnerX = 229;
                    runnerY = 89 + Mathf.RoundToInt(24 * Mathf.Pow(Mathf.InverseLerp(0.35f, 0.76f, phase), 2));
                    speed = 100;
                    for (int i = 0; i < 4; i++)
                        Box(255 + i, 88 + i, 7 - i * 2, 1, Gold);
                    Box(268, 96, 7, 17, Steel);
                    Box(270, 99, 3, 13, phase > 0.76f ? Teal : Gold);
                    break;
                case Course.ConveyorIndex:
                    for (int i = 0; i < 7; i++)
                        Box(206 + i * 10, floor + 1, 5, 1, Gold);
                    runnerX = 217 + Mathf.RoundToInt(Mathf.PingPong(phase * 82, 41));
                    Box(257, 73, 16, 5 + Mathf.RoundToInt(Mathf.PingPong(phase * 60, 30)), Steel);
                    break;
                case 5:
                    Box(265, 72, 12, 15, Steel);
                    Box(267, 77, 8, 5, Pink);
                    Box(238, 103, 5, 3, Gold);
                    runnerX = Mathf.RoundToInt(Mathf.Lerp(218, 253, phase));
                    runnerY -= Mathf.RoundToInt(20 * Mathf.Sin(Mathf.PI * phase) +
                        15 * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.27f, 0.83f, phase)));
                    speed = phase < 0.51f ? -100 : 100;
                    if (phase > 0.57f && phase < 0.77f)
                        Box(203, 79, 68, 3, Gold);
                    break;
            }
            int stride = runnerY == floor && runnerX != 229 ? 1 + Mathf.FloorToInt(phase * 32) % 4 : 0;
            DrawPlayerSprite(runnerX, runnerY, levelIndex == 0 && phase > 0.26f ? -1 : 1, stride, runnerY == floor || (levelIndex == 4 && runnerY == 89), speed);
        }

        private void PaintSurvivalGate(Rect gate, bool open)
        {
            int x = Mathf.RoundToInt(gate.xMin) - scroll;
            int y = Mathf.RoundToInt(gate.yMin);
            int w = Mathf.RoundToInt(gate.width);
            int h = Mathf.RoundToInt(gate.height);
            Color32 light = open ? Teal : Gold;
            Box(x - 2, y + 1, w + 4, h - 1, Ink);
            Box(x, y, w, h, Steel);
            Box(x + 3, y + 4, w - 6, h - 5, Ink);
            Box(x + 2, y + 1, w - 4, 2, light);
            Box(x + 1, y + 5, 1, h - 8, light);
            Box(x + w - 2, y + 5, 1, h - 8, light);

            int innerWidth = w - 8;
            int innerHeight = h - 7;
            float opening = open ? Mathf.Clamp01((run.Elapsed - gateOpenedAt) / 0.25f) : 0;
            int shutter = Mathf.RoundToInt(innerHeight * (1 - opening));
            Box(x + 4, y + 5, innerWidth, innerHeight, new Color32(24, 83, 94, 255));
            Box(x + 4, y + 5, innerWidth, shutter, Slate);
            for (int row = 2; row < shutter; row += 4)
                Box(x + 4, y + 5 + row, innerWidth, 1, Steel);
            if (shutter > 0)
                Box(x + 4, y + 4 + shutter, innerWidth, 1, light);
            if (open && opening > 0.5f)
            {
                int centerX = x + w / 2;
                int centerY = y + h / 2;
                int direction = gate.center.x < run.Level.Width / 2 ? -1 : 1;
                for (int i = 0; i < 4; i++)
                {
                    Box(centerX + direction * (i - 2), centerY - 3 + i, 1, 1, White);
                    Box(centerX + direction * (i - 2), centerY + 3 - i, 1, 1, White);
                }
                int tick = Mathf.FloorToInt(run.Elapsed * 24);
                for (int i = 0; i < 3; i++)
                    Box(x + 4 + Wrap(tick + i * 5, Mathf.Max(1, innerWidth)), y + h - 3 - i * 3, 1, 1, Teal);
            }
        }
    }
}
