using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private const string FullscreenKey = "signal-run.fullscreen";
        private const string WindowWidthKey = "signal-run.window-width";
        private const string WindowHeightKey = "signal-run.window-height";
        private static bool displayInitialized;
        private static bool fullscreen;

        private static void InitializeDisplay()
        {
            if (Application.isEditor || displayInitialized)
                return;
            displayInitialized = true;
            fullscreen = PlayerPrefs.GetInt(FullscreenKey, 0) != 0;
            if (fullscreen)
                SetDisplayMode(true);
        }

        private static void ToggleDisplay()
        {
            if (Application.isEditor)
                return;
            if (!fullscreen)
            {
                PlayerPrefs.SetInt(WindowWidthKey, Screen.width);
                PlayerPrefs.SetInt(WindowHeightKey, Screen.height);
            }
            fullscreen = !fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            SetDisplayMode(fullscreen);
        }

        private static void SetDisplayMode(bool borderless)
        {
            int desktopWidth = Display.main.systemWidth;
            int desktopHeight = Display.main.systemHeight;
            if (borderless)
            {
                Screen.SetResolution(desktopWidth, desktopHeight, FullScreenMode.FullScreenWindow);
                return;
            }

            int width = Mathf.Clamp(PlayerPrefs.GetInt(WindowWidthKey, 960), 320, desktopWidth);
            int height = Mathf.Clamp(PlayerPrefs.GetInt(WindowHeightKey, 540), 180, desktopHeight);
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
        }
    }
}

