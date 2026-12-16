using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private void PaintLevelPreview(int index, int left, int top, Color32 accent)
        {
            int x = left + 19;
            int y = top + 3;
            float time = index == menuSelected ? Time.unscaledTime : 0.62f;
            float beat = Mathf.Repeat(time, 2.4f) / 2.4f;
            Color32 dark = Color32.Lerp(Ink, accent, 0.13f);
            Color32 structural = Color32.Lerp(Steel, accent, 0.25f);

            Box(x, y, 65, 17, dark);
            for (int i = 0; i < 4; i++)
            {
                Box(x + i * 18 + 1, y + 1, 1, 14, structural);
                Box(x + i * 18 + 4, y + 2, 8, 1, Color32.Lerp(structural, accent, 0.43f));
            }

            switch (index)
            {
                case 0:
                    PreviewDeck(x + 2, y + 13, 17, accent);
                    PreviewDeck(x + 24, y + 10, 16, accent);
                    PreviewDeck(x + 49, y + 14, 15, accent);
                    int lockX = x + 44;
                    Box(lockX, y + 1, 1, 15, Pink);
                    if (beat > 0.56f && beat < 0.82f)
                        Box(lockX - 1, y + 1, 3, 15, Gold);
                    break;
                case 1:
                    PreviewDeck(x + 3, y + 14, 26, accent);
                    PreviewDeck(x + 36, y + 10, 28, accent);
                    Box(x + 42, y + 8, 8, 2, Gold);
                    if (beat > 0.60f)
                        for (int i = 0; i < 5; i++)
                            Box(x + 38 + i * 4, y + 5 - i % 3, 1, 1, i % 2 == 0 ? Pink : Gold);
                    break;
                case 2:
                    PreviewDeck(x + 3, y + 13, 21, accent);
                    PreviewDeck(x + 34, y + 14, 28, accent);
                    for (int i = 0; i < 61; i += beat > 0.53f && beat < 0.76f ? 3 : 7)
                        Box(x + 2 + i, y + 6, 3, 1, Blue);
                    break;
                case 3:
                    PreviewDeck(x + 3, y + 13, 18, Teal);
                    PreviewDeck(x + 23, y + 10, 20, Violet);
                    PreviewDeck(x + 46, y + 13, 17, Blue);
                    Box(x + 13 + Mathf.FloorToInt(beat * 3) * 17, y + 4, 3, 3, Gold);
                    break;
                case 4:
                    PreviewDeck(x + 4, y + 15, 56, accent);
                    PreviewDeck(x + 19, y + 10, 19, accent);
                    PreviewDrone(x + 16 + Mathf.RoundToInt(beat * 23), y + 5, Violet);
                    break;
                case 5:
                    PreviewDeck(x + 3, y + 15, 59, accent);
                    Box(x + 36, y + 3, 18, 8, Steel);
                    Box(x + 39, y + 5, 12, 4, Pink);
                    Box(x + 43, y + 6, 4, 2, White);
                    Box(x + 14, y + 11, 3, 3, Gold);
                    break;
                case 6:
                    PreviewDeck(x + 2, y + 14, 61, Gold);
                    for (int i = 0; i < 3; i++)
                    {
                        int px = x + 10 + i * 20;
                        int extent = beat > 0.62f - i * .12f && beat < 0.84f - i * .10f ? 8 : 3;
                        Box(px + 2, y + 2, 2, extent, Steel);
                        Box(px, y + 2 + extent, 7, 3, Copper);
                        Box(px, y + 4 + extent, 7, 1, Gold);
                    }
                    break;
                case 7:
                    PreviewDeck(x + 1, y + 14, 10, accent);
                    PreviewDeck(x + 53, y + 14, 11, accent);
                    Line(x + 10, y + 13, x + 53, y + 13, Copper);
                    PreviewDeck(x + 14 + Mathf.RoundToInt(beat * 13), y + 11, 12, Teal);
                    PreviewDeck(x + 37 - Mathf.RoundToInt(beat * 8), y + 7, 13, Teal);
                    break;
                case 8:
                    for (int i = 0; i < 3; i++)
                    {
                        int px = x + 10 + i * 19;
                        Box(px, y + 2, 1, 13, Copper);
                        PreviewDeck(px - 5, y + 4 + Mathf.RoundToInt(Mathf.PingPong(beat * 18 + i * 4, 8)), 11, Blue);
                    }
                    break;
                case 9:
                    PreviewDeck(x + 5, y + 14, 14, Teal);
                    PreviewDeck(x + 23 + Mathf.RoundToInt(beat * 5), y + 11, 13, Teal);
                    PreviewDeck(x + 46, y + 13, 16, Teal);
                    DrawFieldRing(x + 37, y + 8, 6, Violet, Mathf.RoundToInt(beat * 50), 0.92f);
                    break;
                case 10:
                    PreviewDeck(x + 2, y + 15, 60, Gold);
                    PreviewDeck(x + 12, y + 10, 15, Teal);
                    PreviewDeck(x + 43, y + 10, 14, Teal);
                    PreviewDrone(x + 19 + Mathf.RoundToInt(beat * 23), y + 4, Gold);
                    break;
                case 11:
                    PreviewDeck(x + 3, y + 15, 59, Copper);
                    PreviewDrone(x + 43, y + 4, Pink);
                    Box(x + 28, y + 2, 3, 8, Steel);
                    Box(x + 25, y + 9, 9, 2, Gold);
                    for (int i = 0; i < 18; i += beat > 0.62f ? 1 : 3)
                        Box(x + 46 - i, y + 7 + i / 3, 1, 1, Pink);
                    break;
            }
        }

        private void PreviewDeck(int x, int y, int width, Color32 accent)
        {
            Box(x, y, width, 3, Steel);
            Box(x, y, width, 1, accent);
        }

        private void PreviewDrone(int x, int y, Color32 accent)
        {
            Box(x - 1, y + 1, 11, 3, Slate);
            Box(x, y, 9, 5, Steel);
            Box(x + 2, y + 1, 5, 3, accent);
            Box(x + 3, y + 2, 2, 1, White);
        }
    }
}
