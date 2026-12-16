using UnityEngine;

namespace SignalRun
{
    public sealed partial class SignalGame
    {
        private const float IntroShotDuration = 1.65f;
        private const float OutroShotDuration = 1.9f;
        private float bossIntroStartedAt = -1;
        private float bossOutroStartedAt = -1;
        private int bossShotStartScroll;
        private int bossShotEndScroll;
        private bool BossShotActive => bossIntroStartedAt >= 0 || bossOutroStartedAt >= 0;
        private bool BossFallingApart => bossOutroStartedAt >= 0 || run.Finished && (run.Boss != null || run.Dispatcher != null);
        private float BossOutroProgress => bossOutroStartedAt >= 0 ?
            Mathf.Clamp01((Time.unscaledTime - bossOutroStartedAt) / OutroShotDuration) : 1;

        private int FrameNear(float x) => Mathf.RoundToInt(Mathf.Clamp(x - Width / 2f, 0, Mathf.Max(0, run.Level.Width - Width)));
        private float BossWorldX => run.Dispatcher != null ? run.Dispatcher.Position.x : run.Boss.Core.center.x;

        private void BeginBossIntro()
        {
            if (run.Boss == null && run.Dispatcher == null)
                return;
            bossIntroStartedAt = Time.unscaledTime;
            bossShotStartScroll = FrameNear(BossWorldX);
            bossShotEndScroll = FrameNear(run.Runner.Position.x);
            scroll = bossShotStartScroll;
            audio.MachineCue(MachineKind.Field, TrapPhase.Warning);
        }

        private void BeginBossOutro()
        {
            if (run.Boss == null && run.Dispatcher == null)
                return;
            bossOutroStartedAt = Time.unscaledTime;
            bossShotStartScroll = scroll;
            bossShotEndScroll = FrameNear(BossWorldX);
            audio.MachineCue(MachineKind.Press, TrapPhase.Active);
        }

        private bool UpdateBossShot(bool skip)
        {
            if (!BossShotActive)
                return false;
            bool intro = bossIntroStartedAt >= 0;
            float age = Time.unscaledTime - (intro ? bossIntroStartedAt : bossOutroStartedAt);
            float duration = intro ? IntroShotDuration : OutroShotDuration;

            if (skip || age >= duration)
            {
                bossIntroStartedAt = bossOutroStartedAt = -1;
                scroll = bossShotEndScroll;
                cameraX = scroll;
                if (!intro)
                    modalOpenedAt = Time.unscaledTime;
            }
            else
            {
                float move = intro ? Mathf.InverseLerp(0.82f, 1.10f, age) : Mathf.InverseLerp(0, 0.22f, age);
                scroll = Mathf.RoundToInt(Mathf.Lerp(bossShotStartScroll, bossShotEndScroll, Mathf.SmoothStep(0, 1, move)));
                if (!intro && age < 0.55f)
                    scroll = Mathf.Clamp(scroll + Mathf.RoundToInt(Mathf.Sin(age * 75) * (1 - age / 0.55f) * 4),
                        0, Mathf.Max(0, Mathf.RoundToInt(run.Level.Width - Width)));
            }
            Paint();
            return true;
        }

        private void PaintBossShotBars()
        {
            Box(0, 0, Width, 19, Ink);
            Box(0, Height - 18, Width, 18, Ink);
            Box(0, 18, Width, 1, Steel);
            Box(0, Height - 19, Width, 1, Steel);
        }

        private void DrawBossShotCaption()
        {
            if (bossIntroStartedAt < 0 || Time.unscaledTime - bossIntroStartedAt > 0.85f)
                return;
            GUI.contentColor = White;
            GUI.Label(new Rect(8, 2, Width - 16, 15), run.Level.Name, center);
            GUI.contentColor = Color.white;
        }

        private void DrawBossFragments(int x, int y, bool hydraulic)
        {
            float t = BossOutroProgress;
            if (t <= 0.10f || t >= 1)
                return;
            float burst = Mathf.InverseLerp(0.10f, 0.87f, t);
            if (burst < 0.31f)
                Disc(x, y, Mathf.RoundToInt(6 + burst * 25), burst < 0.1f ? White : Gold);
            for (int i = 0; i < 22; i++)
            {
                float dx = Mathf.Cos(i * 2.4f) * burst * (12 + i % 7 * 6);
                float dy = Mathf.Sin(i * 2.4f) * burst * (hydraulic ? 17 : 30) + burst * burst * 36;
                BlendPixels(x + Mathf.RoundToInt(dx), y + Mathf.RoundToInt(dy), i % 4 == 0 ? 3 : 1, 2,
                    i % 3 == 0 ? Steel : hydraulic ? Gold : Pink, 1 - burst * .58f);
            }
            for (int i = 0; i < 10; i++)
                BlendPixels(x - 15 + i * 3, y - Mathf.RoundToInt(burst * (15 + i * 2)), 3, 2, Steel,
                    (1 - burst) * 0.7f);
        }
    }
}
