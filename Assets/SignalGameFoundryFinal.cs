using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private float chaseCameraAnchor = 117;
        private string displayedObjective;
        private float objectiveChangedAt;
        private bool ShowChapterVictory => run.Finished && (run.Dispatcher != null || run.Boss != null);

        private static readonly string[] DispatcherObjectives =
        {
            "REACH THE FAR END", "PICK UP THE FIRST BATTERY", "RETURN TO THE NEAR END",
            "PICK UP THE SECOND BATTERY", "POWER THE MAIN PRESS", "CLEAR THE PRESS"
        };

        private float UpdateCameraAnchor()
        {
            float desired = run.Dispatcher?.WallDirection == -1 ? Width - 117 : 117;
            chaseCameraAnchor = Mathf.MoveTowards(chaseCameraAnchor, desired, 150 * Time.unscaledDeltaTime);
            return chaseCameraAnchor;
        }

        private Rect ObjectiveCard()
        {
            float age = Mathf.Clamp01((Time.unscaledTime - objectiveChangedAt) / 0.22f);
            int offset = Mathf.RoundToInt(11 * (1 - Mathf.SmoothStep(0, 1, age)));
            return new Rect(8 + offset, 29, 150, 21);
        }

        private readonly struct CourseObjective
        {
            public readonly string Text;
            public readonly Color32 Color;
            public readonly int Arrow;
            public readonly int Stage;
            public readonly int Total;

            public CourseObjective(string text, Color32 color, int arrow = 0, int stage = 0, int total = 0)
            {
                Text = text;
                Color = color;
                Arrow = arrow;
                Stage = stage;
                Total = total;
            }
        }

        private CourseObjective CurrentObjective()
        {
            float x = run.Runner.Position.x;
            if (run.Dispatcher is DispatcherChase dispatcher)
            {
                if (dispatcher.PressArmed)
                {
                    bool inside = dispatcher.Press.Overlaps(run.Runner.Bounds);
                    return new CourseObjective(inside ? DispatcherObjectives[dispatcher.Progress] : "STAY CLEAR", inside ? Pink : Teal,
                        inside ? 1 : 0, dispatcher.Progress + 1, DispatcherObjectives.Length);
                }
                float distance = dispatcher.GoalX - x;
                int arrow = Mathf.Abs(distance) < 24 ? 0 : distance < 0 ? -1 : 1;
                return new CourseObjective(DispatcherObjectives[dispatcher.Progress], Gold,
                    arrow, dispatcher.Progress + 1, DispatcherObjectives.Length);
            }

            if (run.Survival is SurvivalArena arena)
            {
                if (arena.Escaping)
                    return new CourseObjective("REACH THE OPEN GATE", Teal, arena.Exit.center.x < x ? -1 : 1);
            }
            else if (run.Boss is BossEncounter boss)
            {
                if (boss.CounterAttack && !boss.Exposed)
                    return new CourseObjective("DODGE THE COUNTERATTACK", Pink);
                if (!boss.Exposed && boss.RelayPrimed(3 - boss.RemainingRelays))
                    return new CourseObjective(boss.RemainingRelays switch
                    {
                        3 => "ONE MORE BEAM TO RELAY 1",
                        2 => "ONE MORE MINE TO RELAY 2",
                        _ => "ONE MORE PULSE TO RELAY 3"
                    }, Gold, stage: 4 - boss.RemainingRelays, total: 3);
                if (!boss.Exposed)
                    return new CourseObjective(boss.RemainingRelays switch
                    {
                        3 => "LURE TWO BEAMS TO RELAY 1",
                        2 => "LURE TWO MINES TO RELAY 2",
                        _ => "LURE TWO PULSES TO RELAY 3"
                    }, Teal, stage: 4 - boss.RemainingRelays, total: 3);
                if (boss.AimingAtBoss && boss.Phase == TrapPhase.Warning)
                    return new CourseObjective("DROP BELOW THE BEAM", Pink);
                if (boss.HasCharge)
                    return new CourseObjective("DOUBLE JUMP TO AIM AT CORE", Gold);
                if (boss.PickupReady)
                    return new CourseObjective("PICK UP THE BOOST", Gold, boss.Pickup.center.x < x ? -1 : 1);
            }
            else if (levelIndex == 0 && run.Level.PracticeEnd > x && run.Trap.PracticePendingOrLive)
                return new CourseObjective("FIRST BEAM IS SAFE", Teal);
            return default;
        }

        private void PaintCourseGuidance()
        {
            CourseObjective objective = CurrentObjective();
            if (displayedObjective != objective.Text)
            {
                displayedObjective = objective.Text;
                objectiveChangedAt = Time.unscaledTime;
            }
            if (objective.Text != null)
            {
                Rect card = ObjectiveCard();
                int x = (int)card.x, y = (int)card.y;
                Color32 accent = objective.Color;
                Box(x + 2, y + 2, 150, 21, FoundryBlack);
                Box(x, y, 150, 21, Steel);
                Box(x + 1, y + 1, 148, 19, Ink);
                Box(x, y, 2, 21, accent);
                Box(x + 5, y + 5, 12, 12, Slate);
                int facing = objective.Arrow;
                if (facing != 0)
                {
                    Line(x + 8, y + 10, x + 14, y + 10, accent);
                    Line(x + 11, y + 7, x + 11 + facing * 3, y + 10, accent);
                    Line(x + 11 + facing * 3, y + 10, x + 11, y + 13, accent);
                }
                else
                    Box(x + 9, y + 9, 4, 4, accent);

                for (int i = 0; i < objective.Total; i++)
                    Box(x + 144 - (objective.Total - i) * 7, y + 16, 5, 1, i < objective.Stage ? accent : Steel);
            }
            if (run.Dispatcher is DispatcherChase chase && ShowSocketPrompt(chase))
            {
                Rect key = SocketPrompt(chase);
                Box((int)key.x, (int)key.y, 13, 13, Steel);
                Box((int)key.x + 1, (int)key.y + 1, 11, 11, SocketInReach(chase) ? Gold : Ink);
            }
        }

        private bool SocketInReach(DispatcherChase chase) =>
            Mathf.Abs(chase.Socket.x - run.Runner.Position.x) < 16 && Mathf.Abs(chase.Socket.y - run.Runner.Position.y) < 11;

        private bool ShowSocketPrompt(DispatcherChase chase) => chase.Carried > 0 && !chase.PressArmed &&
            Mathf.Abs(chase.Socket.x - run.Runner.Position.x) < 76 &&
            chase.Socket.x - scroll > 7 && chase.Socket.x - scroll < Width - 7;

        private Rect SocketPrompt(DispatcherChase chase) =>
            new Rect(Mathf.RoundToInt(chase.Socket.x) - scroll - 6, Mathf.RoundToInt(chase.Socket.y) - 36, 13, 13);

        private void DrawCourseGuidance()
        {
            Rect card = ObjectiveCard();
            if (displayedObjective != null)
            {
                GUI.contentColor = White;
                GUI.Label(new Rect(card.x + 21, card.y + 2, 126, 13), displayedObjective, cardTitle);
            }
            if (run.Dispatcher is DispatcherChase chase && ShowSocketPrompt(chase))
            {
                GUI.contentColor = SocketInReach(chase) ? Ink : Gold;
                GUI.Label(SocketPrompt(chase), "E", center);
            }
            GUI.contentColor = Color.white;
        }

        private void PaintChapterVictory()
        {
            bool research = run.Boss != null;
            Color32 trim = research ? new Color32(60, 124, 145, 255) : Copper;
            Color32 accent = research ? Teal : Gold;
            Color32 backdrop = research ? new Color32(23, 55, 66, 255) : new Color32(62, 37, 24, 255);
            int age = Mathf.FloorToInt((Time.unscaledTime - modalOpenedAt) * 28);
            for (int y = 0; y < Height; y += 3)
                Box(0, y, Width, 3, Color32.Lerp(FoundryBlack, backdrop, y / 180f));
            for (int i = 0; i < 30; i++)
            {
                int x = Wrap(i * 73 + age / 2, Width);
                int y = Height - Wrap(i * 47 + age + i % 4 * age / 4, Height);
                BlendPixels(x, y, i % 4 == 0 ? 2 : 1, 1, trim, 0.7f);
            }

            Box(36, 22, 248, 140, Ink);
            Box(36, 22, 248, 1, trim);
            Box(36, 161, 248, 1, trim);
            Box(36, 22, 1, 140, Steel);
            Box(283, 22, 1, 140, Steel);

            for (int i = 0; i < 3; i++)
            {
                int x = 119 + i * 29;
                int y = 45 - Mathf.RoundToInt(Mathf.Sin(i * Mathf.PI / 2) * 5);
                Line(x, y, x + 11, y - 9, trim);
                Line(x + 11, y - 9, x + 22, y, accent);
                Line(x + 22, y, x + 11, y + 9, trim);
                Line(x + 11, y + 9, x, y, accent);
                Box(x + 9, y - 2, 5, 5, i == 1 ? White : Teal);
            }

            Box(52, 94, 216, 31, Panel);
            Box(52, 94, 216, 1, Steel);
            Box(123, 99, 1, 21, Steel);
            Box(196, 99, 1, 21, Steel);
            ModalAction hover = ModalHover();
            for (int i = 0; i < 3; i++)
            {
                Rect button = ModalButton(i);
                bool highlight = (int)hover == i + 1 || i == 0;
                Box((int)button.x, (int)button.y, (int)button.width, (int)button.height, highlight ? accent : Steel);
                if (!highlight)
                    Box((int)button.x + 1, (int)button.y + 1, (int)button.width - 2, (int)button.height - 2, Slate);
            }
        }

        private void DrawChapterVictory()
        {
            bool research = run.Boss != null;
            GUI.contentColor = research ? Teal : Gold;
            GUI.Label(new Rect(78, 56, 164, 12), research ? "CHAPTER 1 COMPLETE" : "CHAPTER 2 COMPLETE", center);
            GUI.contentColor = White;
            TextAnchor oldAlignment = menuTitle.alignment;
            menuTitle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(39, 66, 242, 25), research ? "CORE DESTROYED" : "FOUNDRY DOWN", menuTitle);
            menuTitle.alignment = oldAlignment;

            GUI.contentColor = MutedText;
            GUI.Label(new Rect(52, 96, 71, 12), "TIME", center);
            GUI.Label(new Rect(124, 96, 72, 12), "DEATHS", center);
            GUI.Label(new Rect(197, 96, 71, 12), newRecord ? "NEW BEST" : "BEST", center);
            GUI.contentColor = Teal;
            GUI.Label(new Rect(52, 108, 71, 13), $"{run.Elapsed:0.00}s", center);
            GUI.Label(new Rect(124, 108, 72, 13), $"{run.Deaths}", center);
            GUI.Label(new Rect(197, 108, 71, 13), bestTime > 0 ? $"{bestTime:0.00}s" : "--", center);
            ModalAction hover = ModalHover();
            GUI.contentColor = Ink;
            GUI.Label(ModalButton(0), research ? "Chapter 2  [N]" : "Credits  [Enter]", center);
            GUI.contentColor = hover == ModalAction.Retry ? Ink : White;
            GUI.Label(ModalButton(1), "Retry  [R]", center);
            GUI.contentColor = hover == ModalAction.Menu ? Ink : White;
            GUI.Label(ModalButton(2), "Menu  [Esc]", center);
            GUI.contentColor = Color.white;
        }
    }
}
