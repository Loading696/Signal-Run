using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private static Color32 Rgb(int hex) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        // Scenery is keyed to the world, so revisiting a section restores its silhouette.
        private static int Detail(int index, int range)
        {
            uint n = unchecked((uint)index * 2654435761u);
            return (int)((n ^ (n >> 16)) % (uint)range);
        }

        private void Horizon(int top, int haze, int ground, int horizon)
        {
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, y < horizon
                    ? Color32.Lerp(Rgb(top), Rgb(haze), y / (float)horizon)
                    : Color32.Lerp(Rgb(haze), Rgb(ground), (y - horizon) / (float)(Height - horizon)));
        }

        private void Halo(int x, int y, int radius, Color32 color, float strength)
        {
            if (x + radius < 0 || x - radius >= Width) return;
            for (int r = radius; r > 0; r -= Mathf.Max(1, radius / 4))
                for (int row = -r; row <= r; row++)
                {
                    int span = (int)Mathf.Sqrt(r * r - row * row);
                    BlendPixels(x - span, y + row, span * 2 + 1, 1, color, strength);
                }
        }

        private void Ridge(int depth, int baseline, int amplitude, int tone)
        {
            const int stride = 41;
            int shift = scroll / depth;
            for (int i = shift / stride; i * stride - shift < Width; i++)
            {
                int a = Detail(i + depth, amplitude), b = Detail(i + depth + 1, amplitude);
                for (int j = 0; j < stride; j++)
                {
                    int y = baseline - a - (b - a) * j / stride + Detail(i * stride + j / 3, 3);
                    Box(i * stride + j - shift, y, 1, Height - y, Rgb(tone));
                }
            }
        }

        private void Skyline(int depth, int baseY, int maxRise, int wall, int windows)
        {
            int shift = scroll / depth;
            for (int i = shift / 17; i * 17 - shift < Width; i++)
            {
                int x = i * 17 - shift, y = baseY - Detail(i + 37 * depth, maxRise);
                int w = 10 + Detail(i + 17, 7);
                Box(x, y, w, Height - y, Rgb(wall));
                Box(x + 2, y - 3, w / 2, 3, Rgb(wall));
                if (i % 3 == 0) Box(x + 4, y - 10, 1, 8, Rgb(wall));
                for (int row = y + 3; row < baseY; row += 5)
                    for (int j = 2; j < w - 2; j += 4)
                        if (Detail(i * 83 + row + j, 5) < 2)
                            Box(x + j, row, 2, 1, Rgb(windows));
            }
        }

        private void HangingCable(int left, int y, int span, int sag, Color32 color)
        {
            for (int i = 0; i < 12; i++)
                Line(left + span * i / 12, y + sag * i * (12 - i) / 36,
                    left + span * (i + 1) / 12, y + sag * (i + 1) * (11 - i) / 36, color);
        }

        private void Motes(Color32 tint, int rise, int drift)
        {
            for (int i = 0; i < 34; i++)
            {
                int x = Wrap(Detail(i, 353) - scroll / 2 + (int)(run.Elapsed * drift * (i % 3 + 1)), 350) - 15;
                int y = 36 + Wrap(i * 37 - (int)(run.Elapsed * rise * (i % 2 + 1)), 121);
                BlendPixels(x, y, i % 6 == 0 ? 2 : 1, 1, tint, 0.18f + 0.08f * (i % 4));
            }
        }
    }
}
