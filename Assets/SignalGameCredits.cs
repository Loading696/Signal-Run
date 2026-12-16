using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private bool creditsOpen;
        private float creditsStartedAt;
        private static readonly Rect CreditsBack = new Rect(117, 140, 86, 16);

        private void OpenCredits()
        {
            creditsOpen = true;
            creditsStartedAt = Time.unscaledTime;
            audio.SelectMusic(true, false, false);
            audio.DuckMusic(false);
            Paint();
        }

        private bool UpdateCredits(bool leave)
        {
            if (!creditsOpen)
                return false;
            if (leave || Input.GetMouseButtonDown(0) && CreditsBack.Contains(ModalPointer()))
                Restart(ScreenMode.Briefing);
            else
                Paint();
            return true;
        }

        private void PaintCredits()
        {
            float age = Time.unscaledTime - creditsStartedAt;
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, Color32.Lerp(FoundryBlack, new Color32(45, 28, 32, 255), y / 180f));
            for (int i = 0; i < 32; i++)
            {
                int x = Wrap(i * 83 + Mathf.RoundToInt(age * (i % 3 + 2)), Width);
                int y = Height - Wrap(i * 41 + Mathf.RoundToInt(age * (i % 5 + 6)), Height);
                BlendPixels(x, y, 1 + i % 2, 1, i % 3 == 0 ? Teal : Copper, 0.62f);
            }

            Box(38, 21, 244, 139, Steel);
            Box(39, 23, 242, 136, Ink);
            Box(38, 21, 244, 2, Copper);
            Box(101, 57, 118, 1, Steel);
            int pulse = Mathf.RoundToInt(Mathf.PingPong(age * 21, 114));
            Box(101 + pulse, 57, 4, 1, Gold);
            PaintControlsButton(CreditsBack);
        }

        private void DrawCredits()
        {
            float fade = Mathf.Clamp01((Time.unscaledTime - creditsStartedAt) / 0.55f);
            TextAnchor oldAlignment = menuTitle.alignment;
            menuTitle.alignment = TextAnchor.MiddleCenter;
            GUI.contentColor = White;
            GUI.Label(new Rect(41, 28, 238, 25), "SIGNAL RUN", menuTitle);
            GUI.Label(new Rect(41, 74, 238, 26), "Виталий Арутюнян", menuTitle);
            menuTitle.alignment = oldAlignment;
            GUI.contentColor = new Color(Gold.r / 255f, Gold.g / 255f, Gold.b / 255f, fade);
            GUI.Label(new Rect(41, 63, 238, 11), "Автор игры", center);
            GUI.contentColor = new Color(White.r / 255f, White.g / 255f, White.b / 255f, fade);
            GUI.Label(new Rect(41, 106, 238, 11), "Учебный проект по дисциплине", center);
            GUI.Label(new Rect(41, 117, 238, 11), "«Объектно-ориентированное программирование»", center);
            GUI.contentColor = White;
            GUI.Label(CreditsBack, "В главное меню", center);
            GUI.contentColor = Color.white;
        }
    }
}
