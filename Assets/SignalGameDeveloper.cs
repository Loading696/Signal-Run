using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private bool developerMenu;
        private bool usedDeveloperTools;

        private static Rect DeveloperRow(int index) => new Rect(77, 59 + 18 * index, 166, 15);

        private bool UpdateDeveloperMenu()
        {
            if ((Application.isEditor || Debug.isDebugBuild) && Input.GetKeyDown(KeyCode.F9))
            {
                developerMenu = !developerMenu;
                accumulator = 0;
                queuedJump = queuedActivate = false;
                if (developerMenu)
                    audio.StopWarning();
                else
                    ResumeWarning();
                Paint();
                return true;
            }

            if (!developerMenu)
                return false;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                developerMenu = false;
                ResumeWarning();
            }
            else if (Input.GetMouseButtonDown(0))
            {
                Vector2 point = ModalPointer();
                for (int i = 0; i < 3; i++)
                {
                    if (!DeveloperRow(i).Contains(point))
                        continue;
                    usedDeveloperTools = true;
                    if (i == 0)
                        run.DebugShield = !run.DebugShield;
                    else if (i == 1)
                        run.DebugAirJump = !run.DebugAirJump;
                    else if (HasNextLevel)
                    {
                        developerMenu = false;
                        levelIndex++;
                        Restart(ScreenMode.Introduction);
                        return true;
                    }
                    break;
                }
            }
            Paint();
            return true;
        }

        private void PaintDeveloperMenu()
        {
            Box(66, 42, 188, 80, Steel);
            Box(67, 43, 186, 78, Ink);
            Box(66, 42, 188, 2, Violet);
            Vector2 point = ModalPointer();
            for (int i = 0; i < 3; i++)
            {
                Rect row = DeveloperRow(i);
                Box((int)row.x, (int)row.y, (int)row.width, 15, row.Contains(point) ? Steel : Slate);
            }
        }

        private void DrawDeveloperMenu()
        {
            GUI.contentColor = White;
            GUI.Label(new Rect(77, 44, 166, 13), "DEVELOPER TOOLS", center);
            GUI.Label(DeveloperRow(0), run.DebugShield ? "Invulnerability   ON" : "Invulnerability   OFF", center);
            GUI.Label(DeveloperRow(1), run.DebugAirJump ? "Air jumps   ON" : "Air jumps   OFF", center);
            GUI.contentColor = HasNextLevel ? White : MutedText;
            GUI.Label(DeveloperRow(2), "Skip level", center);
            GUI.contentColor = Color.white;
        }
    }
}
