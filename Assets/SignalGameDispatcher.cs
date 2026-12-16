using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private void PaintDispatcher(DispatcherChase chase)
        {
            if (!chase.Defeated)
                PaintDispatcherWall(chase);
            int worldX = Mathf.RoundToInt(chase.Position.x);
            int x = worldX - scroll;
            int y = Mathf.RoundToInt(chase.Position.y);
            int hover = Mathf.RoundToInt(Mathf.Sin(run.Elapsed * 8) * 2);
            if (chase.Phase != TrapPhase.Scanning && !chase.Defeated && !chase.InFlight)
                PaintChaseLaser(chase, chase.Phase == TrapPhase.Active);
            if (chase.RespawnPoint is Vector2 checkpoint)
                DrawCheckpointBeacon(Mathf.RoundToInt(checkpoint.x) - scroll, Mathf.RoundToInt(checkpoint.y), true);
            for (int i = 0; i < 2; i++)
            {
                if (!chase.BatteryVisible(i))
                    continue;
                Vector2 drop = chase.DropPoint(i);
                DrawChaseBattery(Mathf.RoundToInt(drop.x) - scroll, Mathf.RoundToInt(drop.y) - 6, true);
            }

            Color32 light = chase.Phase == TrapPhase.Warning ? Gold : Pink;
            if (!BossFallingApart || BossOutroProgress < 0.18f)
            {
                Box(x - 21, y - 6, 42, 13, FoundryBlack);
                Box(x - 16, y - 8, 32, 15, Copper);
                Box(x - 12, y - 10, 24, 19, Steel);
                Box(x - 10, y - 6, 20, 12, Ink);
                Box(x - 7, y - 3, 14, 6, chase.Defeated ? Steel : light);
                Box(x - 4, y - 2, 8, 3, chase.Defeated ? Ink : White);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(x + sign * 17 - 4, y + 2, 9, 6, Slate);
                    if (!chase.Defeated)
                    {
                        Box(x + sign * 17 - 3, y + 7, 7, 2, Gold);
                        Box(x + sign * 17 - 1, y + 9 + Mathf.Abs(hover), 3, 3, Copper);
                    }
                }

            }
            if (BossFallingApart)
                DrawBossFragments(x, y, true);

            Rect press = chase.Press;
            int left = Mathf.RoundToInt(press.xMin) - scroll;
            int top = Mathf.RoundToInt(press.yMin);
            int w = Mathf.RoundToInt(press.width);
            int stroke = Mathf.Max(0, Mathf.RoundToInt(chase.Socket.y) - top - 17);
            int extension = chase.PressArmed ?
                Mathf.RoundToInt(stroke * Mathf.InverseLerp(0.78f, 1, chase.PressCharge)) : 0;
            Box(left - 4, top - 7, w + 8, 10, Ink);
            Box(left - 2, top - 5, w + 4, 5, Copper);
            Box(left + w / 2 - 5, top, 10, 10 + extension, Steel);
            Box(left, top + 8 + extension, w, 9, Steel);
            for (int i = 2; i < w - 3; i += 7)
                Box(left + i, top + 12 + extension, 4, 3, chase.PressArmed ? Pink : Gold);
            if (chase.PressArmed && !chase.Defeated && !chase.PlayerCrushed)
            {
                DrawHazardMeter(left + w / 2, top + 24, chase.PressCharge, Gold);
                for (int mark = top + 18; mark < chase.Press.yMax; mark += 7)
                {
                    Box(left, mark, 1, 4, Pink);
                    Box(left + w - 1, mark, 1, 4, Pink);
                }
            }

            int socketX = Mathf.RoundToInt(chase.Socket.x) - scroll;
            int socketY = Mathf.RoundToInt(chase.Socket.y);
            Box(socketX - 10, socketY - 16, 21, 14, Steel);
            for (int i = 0; i < 2; i++)
                DrawChaseBattery(socketX - 5 + i * 10, socketY - 9, i < chase.Inserted);
        }

        private void PaintDispatcherWall(DispatcherChase chase)
        {
            int x = Mathf.RoundToInt(chase.WallX) - scroll;
            int side = chase.WallDirection;
            int tick = run.WorldTick;
            int boundary = x + side * DispatcherChase.WallHalfWidth;
            if (boundary < 0 || boundary >= Width)
            {
                if (boundary < -80 || boundary > Width + 80)
                    return;
                int edge = boundary < 0 ? 2 : Width - 3;
                for (int i = 0; i < 6; i++)
                {
                    int y = 31 + i * 21;
                    Box(edge, y, 2, tick / 7 % 2 == 0 ? 8 : 4, Violet);
                }
                return;
            }

            int backed = side > 0 ? 0 : boundary + 1;
            BlendPixels(backed, 25, side > 0 ? boundary : Width - backed, Height - 25, Violet, 0.19f);
            BlendPixels(x - 5, 25, 11, Height - 25, Violet, 0.67f);
            for (int i = 0; i < Height - 25; i++)
            {
                int arc = Wrap(i / 3 + tick / 2, 9);
                Box(boundary - side * (arc / 3), 25 + i, 1, 1, i % 4 == 0 ? White : Violet);
                if (arc == 3)
                    Box(boundary - side * (5 + Wrap(i + tick, 8)), 25 + i, 2, 1, Blue);
            }
        }

        private void DrawChaseBattery(int x, int y, bool filled)
        {
            Box(x - 4, y - 6, 9, 12, Ink);
            Box(x - 2, y - 7, 5, 2, filled ? White : Steel);
            Box(x - 3, y - 4, 7, 8, filled ? Gold : Slate);
            Box(x - 1, y - 3, 3, 5, filled ? White : Steel);
        }

        private void PaintChaseLaser(DispatcherChase chase, bool firing)
        {
            Vector2 start = chase.Muzzle - Vector2.right * scroll;
            Vector2 direction = (chase.Aim - chase.Muzzle).normalized;
            Color32 color = firing ? Pink : Color32.Lerp(Gold, Pink, chase.Charge);
            // Sample only the visible stretch to keep long shots inexpensive.
            float from = 0;
            float to = 1880;
            if (Mathf.Abs(direction.x) > 0.001f)
            {
                float a = (-4 - start.x) / direction.x;
                float b = (Width + 4 - start.x) / direction.x;
                from = Mathf.Max(0, Mathf.Min(a, b));
                to = Mathf.Min(to, Mathf.Max(a, b));
            }
            if (Mathf.Abs(direction.y) > 0.001f)
            {
                float a = (24 - start.y) / direction.y;
                float b = (Height - 1 - start.y) / direction.y;
                from = Mathf.Max(from, Mathf.Min(a, b));
                to = Mathf.Min(to, Mathf.Max(a, b));
            }
            for (int step = Mathf.CeilToInt(from); step <= Mathf.FloorToInt(to); step++)
            {
                if (!firing && Wrap(step - run.WorldTick / 2, 11) > 5)
                    continue;
                Vector2 point = start + direction * step;
                int x = Mathf.RoundToInt(point.x);
                int y = Mathf.RoundToInt(point.y);
                if (firing)
                    Box(x - 2, y - 2, 5, 5, color);
                else
                    Box(x, y, 1, 1, color);
            }
            if (firing && to > from)
            {
                Vector2 first = start + direction * from;
                Vector2 last = start + direction * to;
                Line(Mathf.RoundToInt(first.x), Mathf.RoundToInt(first.y),
                    Mathf.RoundToInt(last.x), Mathf.RoundToInt(last.y), White);
            }
        }

    }
}
