using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private void PaintFoundryBackdrop()
        {
            for (int x = -Wrap(scroll / 2, 70); x < Width; x += 70)
            {
                Box(x, 25, 6, 135, new Color32(73, 48, 39, 255));
                Box(x + 7, 42, 48, 2, new Color32(90, 50, 37, 255));
                Box(x + 9, 44, 44, 2, new Color32(117, 69, 43, 255));
                Box(x + 19, 47, 21, 2, new Color32(185, 106, 49, 255));
                Line(x + 6, 66, x + 23, 45, new Color32(73, 48, 39, 255));
            }
        }

        private void PaintConveyorRoom(ConveyorRoom room)
        {
            int tick = run.WorldTick;
            int x = Mathf.RoundToInt(room.Belt.xMin) - scroll;
            int y = Mathf.RoundToInt(room.Belt.yMin);
            int width = Mathf.RoundToInt(room.Belt.width);
            Color32 light = room.Reversing(tick) && tick / 7 % 2 == 0 ? White : Gold;
            Box(x, y, width, 9, Slate);
            Box(x, y, width, 1, light);
            int direction = room.Direction(tick) * (room.Reversing(tick) ? -1 : 1);
            for (int i = 5; i < width - 5; i += 13)
            {
                for (int line = 0; line < 3; line++)
                {
                    Box(x + i + direction * line, y + 2 + line, 1, 1, light);
                    Box(x + i + direction * line, y + 6 - line, 1, 1, light);
                }
            }

            Rect press = room.Press;
            x = Mathf.RoundToInt(press.xMin) - scroll;
            y = Mathf.RoundToInt(press.yMin);
            width = Mathf.RoundToInt(press.width);
            int height = Mathf.RoundToInt(press.height);
            TrapPhase phase = room.PressPhase(tick);
            int extension = phase == TrapPhase.Active ? height - 5 : 6;
            light = phase == TrapPhase.Active ? Pink : phase == TrapPhase.Warning ? Gold : Steel;
            Box(x - 3, y - 10, width + 6, 8, Slate);
            Box(x + width / 2 - 3, y - 4, 6, extension + 4, Steel);
            Box(x, y + extension - 1, width, 6, Slate);
            Box(x + 1, y + extension + 3, width - 2, 2, light);
            if (phase == TrapPhase.Warning)
                for (int row = y + extension + 6; row < y + height; row += 6)
                {
                    Box(x, row, 1, 3, light);
                    Box(x + width - 1, row, 1, 3, light);
                }
        }
    }
}
