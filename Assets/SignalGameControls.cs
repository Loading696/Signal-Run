using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private enum SettingsPage { Closed, Settings, Controls, ConfirmReset }
        private SettingsPage settingsPage;
        private bool controlsOpen => settingsPage != SettingsPage.Closed;
        private string resetFeedback;
        private static readonly Rect MainSettings = new Rect(242, 2, 67, 14);
        private Rect PauseSettings => new Rect(192, ModalY + 22, 68, 15);
        private static readonly Rect SettingsControls = new Rect(61, 102, 95, 16);
        private static readonly Rect SettingsReset = new Rect(162, 102, 96, 16);
        private static readonly Rect SettingsMute = new Rect(188, 31, 70, 14);
        private static readonly Rect CloseSettings = new Rect(125, 135, 70, 16);
        private static readonly Rect CancelReset = new Rect(64, 117, 89, 17);
        private static readonly Rect ConfirmReset = new Rect(166, 117, 89, 17);

        private static readonly string[] ControlNames =
        {
            "A / D  or  arrows", "Space / W / Up", "Down + jump", "E", "Esc", "R", "Q", "Tab", "G", "M", "F11"
        };
        private static readonly string[] ControlActions =
        {
            "Move", "Jump. Hold to go higher", "Drop through thin decks", "Insert battery at the press",
            "Pause / Back", "Retry", "Main menu from pause", "Switch chapter in the menu",
            "Toggle ghost", "Toggle sound", "Toggle fullscreen"
        };

        private bool UpdateSettings(bool escape)
        {
            bool click = Input.GetMouseButtonDown(0);
            Vector2 point = click ? ModalPointer() : default;
            if (settingsPage == SettingsPage.Closed)
            {
                if (!click || showBenchmark || BossShotActive)
                    return false;
                bool main = mode == ScreenMode.Briefing && MainSettings.Contains(point);
                bool pause = mode == ScreenMode.Paused && PauseSettings.Contains(point);
                if (!main && !pause)
                    return false;
                settingsPage = SettingsPage.Settings;
                resetFeedback = null;
            }
            else if (settingsPage == SettingsPage.Settings)
            {
                if (escape || (click && CloseSettings.Contains(point)))
                    settingsPage = SettingsPage.Closed;
                else if (click && SettingsControls.Contains(point))
                    settingsPage = SettingsPage.Controls;
                else if (click && SettingsMute.Contains(point))
                    ToggleMute();
                else if (mode == ScreenMode.Briefing && click && SettingsReset.Contains(point))
                    settingsPage = SettingsPage.ConfirmReset;
            }
            else if (settingsPage == SettingsPage.Controls)
            {
                if (escape || (click && CloseSettings.Contains(point)))
                    settingsPage = SettingsPage.Settings;
            }
            else if (escape || (click && CancelReset.Contains(point)))
                settingsPage = SettingsPage.Settings;
            else if (click && ConfirmReset.Contains(point))
            {
                ResetRecords();
                settingsPage = SettingsPage.Settings;
            }

            Paint();
            return true;
        }

        private void ToggleMute()
        {
            audio.Muted = !audio.Muted;
            PlayerPrefs.SetInt(MutedKey, audio.Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ResetRecords()
        {
            bool complete = true;
            for (int i = 0; i <= Course.ConveyorIndex; i++)
            {
                if (ghostStore.ClearBest(GhostCourseIdFor(i)))
                    PlayerPrefs.DeleteKey(BestTimeKeyFor(i));
                else
                    complete = false;
            }
            PlayerPrefs.Save();
            bestTime = PlayerPrefs.GetFloat(BestTimeKey);
            ghost = ghostStore.Load(GhostCourseId);
            newRecord = false;
            RefreshMenuRecords();
            resetFeedback = complete ? "RECORDS RESET" : "SOME RECORDS COULD NOT BE RESET";
        }

        private void PaintControlsButton(Rect rect)
        {
            Box((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height,
                rect.Contains(ModalPointer()) ? Steel : Slate);
        }

        private void PaintControlsPanel()
        {
            Box(48, 23, 228, 135, Steel);
            Box(49, 25, 226, 132, Ink);
            Box(48, 23, 228, 2, settingsPage == SettingsPage.ConfirmReset ? Pink : Teal);
            if (settingsPage == SettingsPage.Controls)
            {
                for (int i = 0; i < ControlNames.Length; i += 2)
                    Box(59, 47 + i * 7, 205, 7, Panel);
            }
            else if (settingsPage == SettingsPage.ConfirmReset)
            {
                Box(60, 67, 200, 36, Panel);
                PaintControlsButton(CancelReset);
                Box((int)ConfirmReset.x, (int)ConfirmReset.y, (int)ConfirmReset.width, (int)ConfirmReset.height,
                    ConfirmReset.Contains(ModalPointer()) ? Gold : Pink);
                return;
            }
            else
            {
                Box(61, 52, 197, 45, Panel);
                Box(61, 52, 197, 1, Steel);
                Box(65, 73, 189, 1, Steel);
                PaintVolumeSliders();
                PaintControlsButton(SettingsMute);
                PaintControlsButton(SettingsControls);
                if (mode == ScreenMode.Briefing)
                {
                    Box((int)SettingsReset.x, (int)SettingsReset.y, (int)SettingsReset.width, (int)SettingsReset.height, Steel);
                    Box((int)SettingsReset.x + 1, (int)SettingsReset.y + 1, (int)SettingsReset.width - 2,
                        (int)SettingsReset.height - 2, SettingsReset.Contains(ModalPointer()) ? Panel : Slate);
                }
            }
            PaintControlsButton(CloseSettings);
        }

        private void DrawControlsPanel()
        {
            GUI.contentColor = White;
            string headingText = settingsPage == SettingsPage.Settings ? "SETTINGS" :
                settingsPage == SettingsPage.Controls ? "CONTROLS" : "RESET RECORDS?";
            GUI.Label(new Rect(57, 27, 207, 16), headingText, heading);
            if (settingsPage == SettingsPage.Controls)
            {
                for (int i = 0; i < ControlNames.Length; i++)
                {
                    GUI.contentColor = Teal;
                    GUI.Label(new Rect(62, 46 + i * 7, 75, 9), ControlNames[i], smallText);
                    GUI.contentColor = White;
                    GUI.Label(new Rect(137, 46 + i * 7, 123, 9), ControlActions[i], smallText);
                }
            }
            else if (settingsPage == SettingsPage.ConfirmReset)
            {
                GUI.Label(new Rect(64, 70, 192, 13), "Clear best times and ghosts in both chapters?", center);
                GUI.contentColor = MutedText;
                GUI.Label(new Rect(64, 84, 192, 13), "Audio and display settings are kept.", center);
                GUI.contentColor = White;
                GUI.Label(CancelReset, "Cancel", center);
                GUI.contentColor = Ink;
                GUI.Label(ConfirmReset, "Reset records", center);
                GUI.contentColor = Color.white;
                return;
            }
            else
            {
                GUI.contentColor = audio.Muted ? Gold : Teal;
                GUI.Label(SettingsMute, audio.Muted ? "Sound off" : "Sound on", center);
                for (int i = 0; i < 2; i++)
                {
                    Rect track = VolumeTrack(i);
                    GUI.contentColor = MutedText;
                    GUI.Label(new Rect(69, track.y - 2, 53, 12), i == 0 ? "Music" : "Effects", smallText);
                    float value = i == 0 ? audio.MusicGain : audio.EffectsGain;
                    GUI.Label(new Rect(222, track.y - 2, 30, 12), $"{value:P0}", right);
                }
                GUI.contentColor = White;
                GUI.Label(SettingsControls, "Controls", center);
                if (mode == ScreenMode.Briefing)
                {
                    GUI.contentColor = Pink;
                    GUI.Label(SettingsReset, "Reset records", center);
                }
                if (resetFeedback != null)
                {
                    GUI.contentColor = Teal;
                    GUI.Label(new Rect(61, 120, 197, 12), resetFeedback, center);
                }
            }
            GUI.contentColor = White;
            GUI.Label(CloseSettings, "Back", center);
            GUI.contentColor = Color.white;
        }
    }
}
