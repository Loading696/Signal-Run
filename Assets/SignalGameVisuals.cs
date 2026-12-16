using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private static readonly Color32 Panel = new Color32(16, 23, 38, 255);
        private static readonly Color32 Steel = new Color32(38, 55, 74, 255);
        private static readonly Color32 Slate = new Color32(26, 38, 54, 255);
        private static readonly Color32 White = new Color32(229, 239, 248, 255);
        private static readonly Color32 MutedText = new Color32(147, 171, 194, 255);
        private static readonly Color32 Blue = new Color32(128, 169, 255, 255);
        private static readonly Color32 Violet = new Color32(186, 152, 249, 255);
        private static readonly Color32[] LevelColors = { Teal, Violet, Blue, Gold, Teal, Pink, Gold, Teal, Blue, Violet, Gold, Pink, Gold };
        private readonly float[] menuRecords = new float[Course.Count];
        private int menuSelected;
        private int menuChapter;
        private int ChapterStart => menuChapter * Course.ChapterSize;
        private static Rect ChapterTab(int chapter) => new Rect(10 + chapter * 53, 144, 52, 16);
        private Vector3 previousMouse;
        private GUIStyle menuTitle;
        private Color32 ChapterAccent => menuChapter == 0 ? Teal : Gold;
        private GUIStyle menuLevelName;
        private GUIStyle cardTitle;
        private GUIStyle timerStyle;
        private GUIStyle smallText;

        private static Rect Card(int index) => new Rect(124 + index % 2 * 94, 24 + index % Course.ChapterSize / 2 * 46, 88, 42);

        private void PrepareMenu()
        {
            menuSelected = levelIndex == Course.ConveyorIndex ? Course.ChapterSize : levelIndex;
            menuChapter = menuSelected / Course.ChapterSize;
            previousMouse = Input.mousePosition;
            RefreshMenuRecords();
        }

        private void RefreshMenuRecords()
        {
            for (int i = 0; i < menuRecords.Length; i++)
                menuRecords[i] = PlayerPrefs.GetFloat(BestTimeKeyFor(i));
        }

        private void UpdateLevelMenu(bool enter, bool escape)
        {
            if (escape)
            {
                Application.Quit();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
                ChangeChapter(1 - menuChapter);
            int direct = MenuChoice();
            if (direct >= 0 && direct < Course.ChapterSize)
                direct += ChapterStart;
            Vector3 mouse = Input.mousePosition;
            bool click = Input.GetMouseButtonDown(0);
            if (mouse != previousMouse || click)
            {
                previousMouse = mouse;
                float scale = ScreenScale();
                Vector2 origin = ScreenOrigin(scale);
                var point = (new Vector2(mouse.x, Screen.height - mouse.y) - origin) / scale;
                if (click)
                    for (int chapter = 0; chapter < 2; chapter++)
                        if (ChapterTab(chapter).Contains(point))
                            ChangeChapter(chapter);
                for (int i = ChapterStart; i < ChapterStart + Course.ChapterSize; i++)
                {
                    if (!Card(i).Contains(point))
                        continue;
                    menuSelected = i;
                    if (click)
                        direct = i;
                    break;
                }
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                menuSelected = ChapterStart + Wrap(menuSelected - ChapterStart - 1, Course.ChapterSize);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                menuSelected = ChapterStart + Wrap(menuSelected - ChapterStart + 1, Course.ChapterSize);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                menuSelected = ChapterStart + Wrap(menuSelected - ChapterStart - 2, Course.ChapterSize);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                menuSelected = ChapterStart + Wrap(menuSelected - ChapterStart + 2, Course.ChapterSize);

            if (direct >= 0 || enter)
            {
                levelIndex = direct >= 0 ? direct : menuSelected;
                Restart(ScreenMode.Introduction);
                return;
            }

            Paint();
        }

        private void ChangeChapter(int chapter)
        {
            int slot = menuSelected % Course.ChapterSize;
            menuChapter = chapter;
            menuSelected = ChapterStart + slot;
        }

        private static float ScreenScale()
        {
            float fit = Mathf.Min((float)Screen.width / Width, (float)Screen.height / Height);
            return fit >= 1 ? Mathf.Floor(fit) : fit;
        }

        private static Vector2 ScreenOrigin(float scale) => new Vector2(
            Mathf.Floor((Screen.width - Width * scale) / 2),
            Mathf.Floor((Screen.height - Height * scale) / 2));

        private void PaintMenu()
        {
            Box(0, 0, Width, Height, Ink);
            Box(0, 0, Width, 18, Panel);
            Box(9, 17, 302, 1, Steel);
            Box(10, 5, 3, 8, ChapterAccent);
            Box(10, 164, 296, 1, Steel);
            for (int slot = 0; slot < Course.ChapterSize; slot++)
                Box(164 + slot * 11, 7, 9, 4, menuRecords[ChapterStart + slot] > 0 ? ChapterAccent : Steel);
            Box(10, 23, 106, 136, new Color32(12, 27, 38, 255));
            Box(10, 23, 106, 89, new Color32(18, 40, 51, 255));
            for (int y = 31; y <= 109; y += 6)
                Box(11, y, 104, 1, new Color32(26, 53, 65, 255));
            Box(12, 24, 102, 3, Steel);
            Box(16, 28, 2, 77, Steel);
            Box(110, 28, 2, 77, Steel);
            DrawFan(63, 66, 30, Time.unscaledTime * 0.85f, true);
            Box(11, 99, 104, 13, Slate);
            Box(11, 99, 104, 1, Teal);
            int sweep = 18 + Mathf.RoundToInt(Mathf.PingPong(Time.unscaledTime * 26, 87));
            Box(sweep - 2, 30, 5, 68, new Color32(28, 80, 83, 255));
            Box(sweep, 31, 1, 67, Teal);
            Box(sweep - 3, 29, 7, 2, Teal);
            DrawPlayerSprite(57, 99, 1, 0, true);
            Box(11, 110, 104, 1, Steel);
            if (menuChapter == 1)
                PaintFoundryMenuHero();
            PaintWordmark();
            for (int chapter = 0; chapter < 2; chapter++)
            {
                Rect tab = ChapterTab(chapter);
                Color32 fill = chapter == menuChapter ? ChapterAccent : tab.Contains(ModalPointer()) ? Steel : Slate;
                Box((int)tab.x, (int)tab.y, (int)tab.width, 16, fill);
            }

            for (int i = ChapterStart; i < ChapterStart + Course.ChapterSize; i++)
                PaintCard(i);

            PaintControlsButton(MainSettings);

        }

        // Seven rows of five pixels per letter, drawn on the same grid as the runner.
        private static readonly byte[,] Logo = {
            { 31, 16, 16, 31, 1, 1, 31 }, { 31, 4, 4, 4, 4, 4, 31 },
            { 31, 16, 16, 23, 17, 17, 31 }, { 17, 25, 25, 21, 19, 19, 17 },
            { 14, 17, 17, 31, 17, 17, 17 }, { 16, 16, 16, 16, 16, 16, 31 },
            { 30, 17, 17, 30, 20, 18, 17 }, { 17, 17, 17, 17, 17, 17, 31 },
            { 17, 25, 25, 21, 19, 19, 17 }
        };

        private void PaintWordmark()
        {
            for (int letter = 0; letter < Logo.GetLength(0); letter++)
            {
                bool lower = letter >= 6;
                int left = lower ? 18 + (letter - 6) * 16 : 17 + letter * 16;
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if ((Logo[letter, row] & (16 >> col)) != 0)
                            Box(left + col * 2 + (lower ? (6 - row) / 3 : 0),
                                (lower ? 128 : 112) + row * 2, 2, 2, lower ? ChapterAccent : White);
            }
            for (int i = 0; i < 3; i++)
                Box(70 + i * 7, 130 + i * 4, 37 - i * 7, 2, ChapterAccent);
        }

        private void PaintCard(int index)
        {
            Rect rect = Card(index);
            int x = (int)rect.x;
            int y = (int)rect.y;
            Color32 accent = LevelColors[index];
            bool active = index == menuSelected;
            Box(x, y, 88, 42, active ? accent : Steel);
            Box(x + 1, y + 1, 86, 40, active ? Color32.Lerp(Panel, accent, 0.14f) : Panel);
            if (active)
            {
                Box(x + 1, y + 22, 2, 19, accent);
                int tip = x + 80 + Mathf.RoundToInt(Mathf.Sin(Time.unscaledTime * 5));
                Line(tip - 3, y + 28, tip, y + 31, accent);
                Line(tip, y + 31, tip - 3, y + 34, accent);
            }
            Box(x + 2, y + 2, 84, 19, Color32.Lerp(Ink, accent, 0.11f));
            Box(x + 2, y + 21, 84, 1, active ? accent : Steel);
            Box(x + 4, y + 4, 12, 11, Ink);
            Box(x + 4, y + 4, 12, 1, accent);
            PaintLevelPreview(index, x, y, accent);
        }

        private void DrawLevelMenu()
        {
            GUI.contentColor = White;
            GUI.Label(new Rect(16, 2, 114, 14), menuChapter == 0 ? "01  /  RESEARCH" : "02  /  FOUNDRY", heading);
            GUI.Label(MainSettings, "Settings", center);
            GUI.contentColor = MutedText;
            GUI.Label(new Rect(119, 2, 42, 14), "CLEARED", right);
            GUI.Label(new Rect(10, 166, 103, 12), "TAB   Switch chapter", smallText);
            GUI.Label(new Rect(124, 166, 88, 12), "1-6   Select level", smallText);
            GUI.Label(new Rect(218, 166, 88, 12), "ENTER   Open", right);

            for (int chapter = 0; chapter < 2; chapter++)
            {
                GUI.contentColor = chapter == menuChapter ? Ink : White;
                GUI.Label(ChapterTab(chapter), chapter == 0 ? "RESEARCH" : "FOUNDRY", center);
            }
            for (int i = ChapterStart; i < ChapterStart + Course.ChapterSize; i++)
            {
                Rect frame = Card(i);
                GUI.contentColor = LevelColors[i];
                GUI.Label(new Rect(frame.x + 4, frame.y + 4, 12, 11), $"{i - ChapterStart + 1}", center);
                GUI.contentColor = White;
                GUI.Label(new Rect(frame.x + 7, frame.y + 22, 76, 12), Course.DisplayName(i), menuLevelName);
                GUI.contentColor = i == menuSelected ? LevelColors[i] : MutedText;
                string record = menuRecords[i] > 0 ? $"BEST  {menuRecords[i]:0.00}s" : "NO RECORD";
                GUI.Label(new Rect(frame.x + 7, frame.y + 33, 76, 8), record, smallText);
            }

            GUI.contentColor = Color.white;
        }

        private void PaintSurvivalBackdrop()
        {
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, Color32.Lerp(new Color32(12, 20, 31, 255), new Color32(23, 45, 54, 255), y / 180f));
            int offset = Wrap(scroll / 3, 120);
            for (int i = -1; i < 4; i++)
            {
                int x = 68 + i * 120 - offset;
                Box(x - 54, 33, 108, 121, new Color32(20, 33, 46, 255));
                Box(x - 52, 35, 104, 116, new Color32(13, 27, 40, 255));
                for (int rib = 0; rib < 104; rib += 13)
                    Box(x - 52 + rib, 35, 1, 116, new Color32(23, 42, 55, 255));
                int bay = i + scroll / 360;
                DrawFan(x, 78, 35, run.Elapsed * (bay % 2 == 0 ? 1.1f : -0.75f) + bay, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    int lamp = x + side * 43;
                    for (int row = 0; row < 7; row++)
                    {
                        int y = 49 + row * 9;
                        Box(lamp - 2, y, 5, 6, Ink);
                        Box(lamp - 1, y + 1, 3, 4, row < 2 * run.Survival.Wave + 2
                            ? Rgb(0x50876f) : Rgb(0x284456));
                    }
                }
                Box(x - 20, 35, 40, 2, Rgb(0x689889));
                for (int y = 38; y < 102; y += 2)
                    BlendPixels(x - y / 2, y, y, 2, Rgb(0x7acce1), (102 - y) * 0.002f);
                Box(x + 51, 31, 9, 125, Slate);
                Box(x + 52, 31, 2, 125, Steel);
                Box(x + 52, 43, 6, 2, new Color32(105, 130, 117, 255));
                Box(x + 52, 139, 6, 2, new Color32(105, 130, 117, 255));
            }

            Box(0, 116, Width, 3, Slate);
            Box(0, 117, Width, 1, Steel);
            for (int x = -Wrap(scroll / 2, 38); x < Width; x += 38)
            {
                Line(x, 120, x + 23, 151, Steel);
                Line(x + 1, 120, x + 24, 151, Slate);
                Box(x + 20, 149, 7, 2, new Color32(46, 78, 86, 255));
            }
            Box(0, 153, Width, 7, new Color32(13, 23, 34, 255));
            Box(0, 153, Width, 1, Steel);
            Motes(Rgb(0x91cebc), 1, 12);
        }

        private void DrawFan(int x, int y, int radius, float angle, bool showcase)
        {
            var edge = showcase ? new Color32(63, 112, 122, 255) : new Color32(42, 70, 81, 255);
            var dark = new Color32(10, 21, 32, 255);
            var blade = showcase ? new Color32(33, 83, 91, 255) : new Color32(25, 52, 65, 255);
            Disc(x, y, radius + 1, edge);
            Disc(x, y, radius - 1, dark);
            Disc(x, y, radius - 4, Slate);
            Disc(x, y, radius - 5, dark);
            for (int arm = 0; arm < 5; arm++)
            {
                float a = angle + arm * (2 * Mathf.PI / 5);
                for (int thickness = 0; thickness < 5; thickness++)
                {
                    float b = a + thickness * 0.12f;
                    int x1 = x + Mathf.RoundToInt(5 * Mathf.Cos(a));
                    int y1 = y + Mathf.RoundToInt(5 * Mathf.Sin(a));
                    int x2 = x + Mathf.RoundToInt((radius - 7) * Mathf.Cos(b));
                    int y2 = y + Mathf.RoundToInt((radius - 7) * Mathf.Sin(b));
                    Line(x1, y1, x2, y2, blade);
                }
            }
            Disc(x, y, 5, edge);
            Disc(x, y, 3, Steel);
            Box(x - 1, y - 1, 2, 2, showcase ? Teal : MutedText);
        }

        private void Disc(int x, int y, int radius, Color32 color)
        {
            int square = radius * radius;
            for (int row = -radius; row <= radius; row++)
            {
                int span = Mathf.FloorToInt(Mathf.Sqrt(square - row * row));
                Box(x - span, y + row, 2 * span + 1, 1, color);
            }
        }

        private void Line(int x, int y, int endX, int endY, Color32 color)
        {
            int dx = Mathf.Abs(endX - x);
            int dy = Mathf.Abs(endY - y);
            int stepX = x < endX ? 1 : -1;
            int stepY = y < endY ? 1 : -1;
            int error = dx - dy;
            while (true)
            {
                Box(x, y, 1, 1, color);
                if (x == endX && y == endY)
                    return;
                int twice = 2 * error;
                if (twice > -dy)
                {
                    error -= dy;
                    x += stepX;
                }
                if (twice < dx)
                {
                    error += dx;
                    y += stepY;
                }
            }
        }

        private void PaintSurvivalPlatform(int x, int y, int width, int height)
        {
            Box(x, y, width, height, new Color32(19, 28, 40, 255));
            Box(x, y, width, 1, new Color32(158, 241, 220, 255));
            Box(x, y + 1, width, 2, new Color32(55, 140, 136, 255));
            Box(x, y + 3, width, 1, Steel);
            for (int tile = 3; tile < width - 2; tile += 11)
            {
                Box(x + tile, y + 5, 2, 1, tile % 3 == 0 ? Teal : Steel);
                if (height > 10)
                    Box(x + tile + 2, y + 8, 5, Mathf.Min(height - 8, 3), Slate);
            }
            if (height > 14)
                Box(x, y + 13, width, 1, Slate);
        }

        private void DrawDroneSprite(ArenaDrone drone, int x, int y)
        {
            bool charging = drone.Phase == TrapPhase.Warning;
            bool dashing = drone.Phase == TrapPhase.Active;
            float aim = drone.Phase == TrapPhase.Scanning ? run.Runner.Position.x : drone.Target.x;
            int facing = aim < drone.Position.x ? -1 : 1;
            int wing = dashing ? 0 : Mathf.FloorToInt(run.Elapsed * 24) % 3;
            Color32 energy = charging ? Gold : dashing ? Pink : Violet;
            if (dashing)
            {
                Vector2 axis = (drone.Target - drone.Position).normalized;
                for (int i = 3; i <= 15; i += 4)
                {
                    int tx = x + 7 - Mathf.RoundToInt(axis.x * i);
                    int ty = y + 5 - Mathf.RoundToInt(axis.y * i);
                    Box(tx - 2, ty, 5, 1, Color32.Lerp(Steel, Pink, 1 - i / 17f));
                }
            }
            Box(x, y + 3, 14, 6, Ink);
            Box(x + 2, y + 1, 10, 9, Slate);
            Box(x + 3, y + 1, 8, 2, Steel);
            Box(x + 1, y + 5, 3, 3, energy);
            Box(x + 10, y + 5, 3, 3, energy);
            Box(x + 4, y + 4, 6, 3, Ink);
            Box(x + 6 + facing, y + 5, 2, 1, White);
            Box(x + 1, y - wing, 4, 1, energy);
            Box(x + 9, y - (2 - wing), 4, 1, energy);
            if (charging)
            {
                Box(x + 6, y - 7, 2, 4, Gold);
                Box(x + 6, y - 2, 2, 1, Gold);
            }
        }

        // Contact, compression, passing, flight, then the opposite leg takes over.
        private static readonly int[] FootOffset = { 4, 1, -2, -4, -4, -3, 0, 3 };
        private static readonly int[] FootLift = { 0, 0, 0, 1, 2, 3, 3, 2 };
        private float strideDistance;

        private void DrawPlayerSprite(int x, int y, int facing, int stride, bool grounded,
            float verticalSpeed = 0, float landing = 0, float ghostOpacity = 0, float reveal = 1)
        {
            bool outline = false;
            void PixelBlock(int left, int top, int width, int height, Color32 color)
            {
                if (ghostOpacity > 0)
                {
                    float light = (color.r + color.g + color.b) / 765f;
                    Color32 tint = Color32.Lerp(Blue, White, light);
                    BlendPixels(left, top, width, height, tint, ghostOpacity * (0.45f + 0.55f * light));
                }
                else
                {
                    int firstRow = reveal < 1 ? y - Mathf.CeilToInt(19 * reveal) : int.MinValue;
                    int clippedTop = Mathf.Max(firstRow, top);
                    int visibleHeight = top + height - clippedTop;
                    if (visibleHeight <= 0)
                        return;
                    if (outline)
                    {
                        var edge = new Color32(7, 11, 22, 255);
                        Box(left - 1, clippedTop, width + 2, visibleHeight, edge);
                        Box(left, Mathf.Max(firstRow, clippedTop - 1), width, visibleHeight + (clippedTop > firstRow ? 2 : 1), edge);
                    }
                    else
                        Box(left, clippedTop, width, visibleHeight, color);
                }
            }

            // Animate on the local pixel grid. The pivot stays at the simulated feet.
            int phase = Mathf.Max(0, stride - 1) % 8;
            bool moving = grounded && stride > 0;
            float clock = mode == ScreenMode.Briefing || mode == ScreenMode.Introduction
                ? Time.unscaledTime : run.Elapsed;
            bool idle = grounded && !moving && landing <= 0;
            int breath = idle && Mathf.Repeat(clock, 2.4f) > 1.55f ? 1 : 0;
            int compress = grounded ? Mathf.RoundToInt(landing * landing * 3) : 0;
            int bob = moving ? (phase % 4 == 1 ? 1 : phase % 4 == 3 ? -1 : 0) : 0;
            int shoulder = y - 10 + compress + breath + bob;
            int lean = moving ? 1 : 0;
            int nearFoot = -2, farFoot = 2, nearLift = 0, farLift = 0;
            int swing = 0, gloveY = 4;
            if (moving)
            {
                nearFoot = FootOffset[phase];
                nearLift = FootLift[phase];
                farFoot = FootOffset[(phase + 4) % 8];
                farLift = FootLift[(phase + 4) % 8];
                swing = -nearFoot;
                gloveY = 4 - Mathf.Abs(swing) / 2;
            }
            else if (!grounded)
            {
                if (verticalSpeed < -45)
                {
                    nearFoot = -4; farFoot = 2; farLift = 3;
                    swing = 4; gloveY = 0; lean = 1;
                }
                else if (verticalSpeed < 45)
                {
                    nearFoot = -3; farFoot = 3; nearLift = 2; farLift = 2;
                    swing = -4; gloveY = 2;
                }
                else
                {
                    nearFoot = 2; farFoot = -3; farLift = 1;
                    swing = -5; gloveY = 0;
                }
            }
            else if (compress > 0)
            {
                nearFoot = -3; farFoot = 3; swing = -3;
                gloveY = 3; lean = 1;
            }

            // Offsets always describe a right-facing pose, including the backpack and boots.
            void Part(int offset, int top, int width, int height, Color32 color)
            {
                int left = facing > 0 ? x + offset : x - offset - width + 1;
                PixelBlock(left, top, width, height, color);
            }

            void Leg(int foot, int lift, bool near)
            {
                int hip = shoulder + 5;
                int ankle = y - 2 - lift;
                int knee = (hip + ankle) / 2;
                int bend = foot / 2 + (lift > 0 ? 1 : 0);
                Part(bend - 1, hip, 3, Mathf.Max(1, knee - hip + 1), near ? Steel : Slate);
                Part(Mathf.Min(bend, foot) - 1, knee, Mathf.Abs(bend - foot) + 2, 2, near ? MutedText : Steel);
                Part(foot - 1, knee, 3, Mathf.Max(1, ankle - knee + 1), near ? Steel : Slate);
                Part(foot - 1, ankle, 4, 2, near ? Slate : Steel);
                Part(foot, ankle, 3, 1, near ? Teal : MutedText);
            }

            void Arm(int reach, int drop, bool near)
            {
                int hand = reach + 1;
                int elbow = reach / 2 - 1;
                Part(Mathf.Min(elbow, lean) - 1, shoulder + 1, Mathf.Abs(lean - elbow) + 2, 3, near ? Steel : Slate);
                Part(Mathf.Min(hand, elbow) - 1, shoulder + 2, Mathf.Abs(hand - elbow) + 2, 2, near ? MutedText : Steel);
                Part(hand - 1, shoulder + Mathf.Min(drop, 2), 2, Mathf.Abs(drop - 2) + 1, near ? MutedText : Steel);
                Part(hand - 1, shoulder + drop, 3, 2, near ? White : MutedText);
            }

            void PaintPose()
            {
                Leg(farFoot, farLift, false);
                Leg(nearFoot, nearLift, true);
                Arm(moving || !grounded ? -swing : 3, gloveY, false);
                Part(-3, shoulder + 1, 7, 5, MutedText);
                Part(-2 + lean, shoulder + 1, 5, 2, White);
                Part(-3, shoulder + 5, 6, 1, Steel);
                Part(-5 + lean, shoulder + 1, 2, 4, Slate);
                Part(-5 + lean, shoulder + 1, 1, 3, Gold);
                Arm(swing, gloveY, true);

                int head = shoulder - 6;
                Part(lean - 4, head + 1, 9, 5, Steel);
                Part(lean - 3, head, 7, 5, White);
                Part(lean - 4, head + 2, 9, 3, White);
                Part(lean - 3, head - 1, 7, 1, MutedText);
                Part(lean - 4, head + 5, 9, 2, Steel);
                Part(lean - 3, head + 5, 5, 1, MutedText);
                Part(lean - 4, head + 2, 2, 2, MutedText);
                Part(lean - 1, head + 2, 6, 3, Ink);
                bool blink = idle && Mathf.Repeat(clock, 3.2f) > 3.08f;
                Part(lean, head + 3, 4, 1, blink ? Steel : Teal);
                if (!blink)
                    Part(lean + 3, head + 2, 1, 2, White);
            }

            if (ghostOpacity == 0)
            {
                outline = true;
                PaintPose();
                outline = false;
            }
            PaintPose();
        }

        private void PaintSurvivalHud(SurvivalArena arena)
        {
            Box(0, 0, Width, 25, Ink);
            Box(0, 24, Width, 1, Steel);
            Box(8, 5, 3, 14, Teal);
            for (int i = 0; i < 3; i++)
            {
                int x = 113 + 32 * i;
                Color32 accent = i == 0 ? Pink : i == 1 ? Gold : Blue;
                Box(x, 20, 30, 2, Steel);
                if (i < arena.Wave || arena.Escaping)
                    Box(x, 20, 30, 2, accent);
                else if (i == arena.Wave)
                    Box(x, 20, Mathf.CeilToInt(30 * (1 - arena.WaveRemaining / arena.SecondsPerWave)), 2, accent);
            }
            Box(221, 5, 90, 14, Slate);
            Box(221, 5, 2, 14, arena.Escaping ? Teal : arena.Wave == 0 ? Pink : arena.Wave == 1 ? Gold : Blue);
        }

        private void DrawSurvivalHud(SurvivalArena arena)
        {
            GUI.contentColor = White;
            GUI.Label(new Rect(15, 1, 98, 14), run.Level.Name, heading);
            GUI.contentColor = MutedText;
            GUI.Label(new Rect(16, 13, 96, 10), $"WAVE {arena.Wave + 1}/3", smallText);
            GUI.contentColor = arena.Escaping ? Teal : White;
            string time = arena.Escaping ? "EVAC" : $"{arena.WaveRemaining:00.0}";
            GUI.Label(new Rect(113, 1, 94, 18), time, timerStyle);
            GUI.contentColor = arena.Escaping ? Teal : arena.Wave == 0 ? Pink : arena.Wave == 1 ? Gold : Blue;
            string attack = arena.Escaping ? "EXIT OPEN" : levelIndex == Course.SortingIndex ?
                (arena.Wave == 0 ? "PRESSES" : arena.Wave == 1 ? "CARGO + FIELDS" : "LIFTS + FIELDS") : arena.Wave == 0 ? "VERTICAL BEAM" :
                arena.Wave == 1 ? "LANDING MINE" : "PULSE WAVE";
            GUI.Label(new Rect(228, 5, 80, 13), attack, cardTitle);
            GUI.contentColor = Color.white;
        }
    }
}


