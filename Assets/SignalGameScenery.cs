using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private void PaintLowerScenery()
        {
            Color32 distant = BackFloor[ThemeIndex];
            Color32 metal = Structural[ThemeIndex];
            for (int y = 151; y < Height; y++)
            {
                float depth = Mathf.InverseLerp(150, Height + 4, y);
                BlendPixels(0, y, Width, 1, Color32.Lerp(distant, Ink, depth), depth * 0.9f);
            }

            Color32 rib = Color32.Lerp(Ink, metal, 0.50f);
            Color32 joint = Color32.Lerp(rib, LevelColors[levelIndex], 0.24f);
            int distantScroll = scroll / 2;
            Box(0, 170, Width, 2, Color32.Lerp(Ink, metal, 0.64f));
            Box(0, 172, Width, 1, rib);
            for (int x = -Wrap(distantScroll, 62) - 62; x < Width; x += 62)
            {
                Box(x + 13, 169, 5, 11, rib);
                Line(x + 14, 179, x + 24, 171, rib);
                Box(x + 28, 173, 21, 2, rib);
                Box(x + 30, 173, 3, 1, joint);
                Box(x + 43, 173, 3, 1, joint);
            }

            // Deep hangers are occluded by the authored floor and stay visible in pits.
            int nearScroll = scroll * 3 / 4;
            for (int x = -Wrap(nearScroll, 87) - 87; x < Width; x += 87)
            {
                Color32 shade = Color32.Lerp(Ink, metal, 0.38f);
                Box(x + 7, 176, 12, 4, shade);
                Box(x + 72, 176, 14, 4, shade);
                Line(x + 19, 178, x + 71, 178, shade);
            }
        }

        private void PaintFloorFoundation(int x, int y, int width, int height)
        {
            int foot = y + height;
            if (width < 18 || height < 14 || y < 127 || foot < 160 || foot >= Height)
                return;

            Color32 metal = Structural[ThemeIndex];
            int thickness = Height - foot;
            Box(x, foot, width, thickness, Color32.Lerp(Ink, metal, 0.40f));
            Box(x, foot, width, 1, Color32.Lerp(Ink, metal, 0.59f));
            for (int i = 8; i < width - 5; i += 23)
            {
                Box(x + i, foot + 2, 2, thickness - 2, Color32.Lerp(Ink, metal, 0.64f));
                if (thickness >= 7)
                    Line(x + i, foot + 5, x + i + 4, foot + 2, Color32.Lerp(Ink, metal, 0.57f));
            }
        }
    }
}
