using System;
using UnityEngine;

namespace SignalRun.Editor
{
    internal static class EncounterChecks
    {
        public static void Run(CourseDefinition boss)
        {
            VerifyBoss(boss);
        }

        internal static void VerifyArena(CourseDefinition authoredCourse)
        {
            // Each byte holds 15 ticks: direction in modulo 3, then walk, jump, or drop.
            byte[] controls = Convert.FromBase64String(
                "AAIBAQEEAgEAAQECAgIFAAEAAQIIAgACAgICAgICAgABAQIFAgABAQEDAAIBAAAGAAAAAgEBAwIAAAAGAAIAAAADAAAAAgQAAgAA" +
                "AAAAAAAAAAgBAgMAAAIBAQEBBQIAAgIABQICAgICBgICAgIFAgIAAgICAgACAAEBAgICBQIAAgICAgADAQICAAEEAQABAQAHAgAA" +
                "AAADAQEBAgIFAAABAAAGAAAAAwAAAAAAAwAAAAAABQEAAgAFAAAAAAAABgIBBwAAAgEBAQEBAQEAAgIBBAICAgICBQICAgIFAgIC" +
                "AgICAgUCAgICAgICAAECBgICCAIAAwACAgICAwEBAQEAAwAAAAACAgIBAAADAAAAAAMAAAAAAAMCAAAAAAIHAAAAAAAAAAIAAgIA" +
                "AAAAAgEBAQEBAQEBAgQAAgECAgICBQICAgIFAgICAgUCAgICAgIIAAECAgICBQACAgICAAEAAgICAwEBAQEBBAEAAAAABgAAAwAA" +
                "AAAABgAAAwAAAAACAwAAAAAAAgQAAAAAAAUBAQEBAQEBAQQCAgICAgUCAgICBQICAgICBQICAgICAggAAQIFAgACAAIHAQICAgAE" +
                "AQEBAQEBAAAAAAMAAAAAAwAAAAADAAAAAAAAAAECAgUCAgICAgIFAgICAgICBQICAgICAgICAgIC");
            var run = new LevelRun(level: authoredCourse);
            int waves = 0;
            bool choseFarExit = false;
            bool angledDash = false;
            float initialY = run.Survival.Drones[0].Position.y;
            bool changedHeight = false;
            foreach (int action in controls)
            {
                for (int tick = 0; tick < 15 && !run.Finished && run.Deaths == 0; tick++)
                {
                    bool open = run.Survival.Escaping;
                    run.Step(new Control(action % 3 - 1, tick == 0 && action >= 3 && action < 6,
                        true, tick == 0 && action >= 6));
                    waves |= 1 << run.Survival.Wave;
                    if (!open && run.Survival.Escaping)
                        choseFarExit = run.Runner.Position.x < 310 ? run.Exit.center.x > 310 : run.Exit.center.x < 310;
                    foreach (ArenaDrone drone in run.Survival.Drones)
                    {
                        Vector2 delta = drone.Target - drone.Position;
                        angledDash |= drone.Phase == TrapPhase.Warning && Mathf.Abs(delta.x) > 5 && Mathf.Abs(delta.y) > 5;
                    }
                    changedHeight |= Mathf.Abs(run.Survival.Drones[0].Position.y - initialY) > 20;
                }
            }

            Require(run.Finished && run.Deaths == 0 && run.Elapsed >= SurvivalArena.Duration &&
                waves == 7 && choseFarExit && angledDash && changedHeight,
                "The arena replay must survive three waves, flying dashes, and reach the far gate.");

            var runner = new RunnerState { Position = new Vector2(300, 64), Grounded = true, PassThroughPlatforms = true };
            RunnerMotor.Step(ref runner, new Control(0, true, true, true), authoredCourse.Platforms);
            for (int tick = 0; tick < 70 && !runner.Grounded; tick++)
                RunnerMotor.Step(ref runner, new Control(0, false), authoredCourse.Platforms);
            Require(runner.Grounded && runner.Position.y == 119,
                "Down+jump must drop through the current platform and land on the tier below.");
            Debug.Log($"ENCOUNTER SURVIVAL: {run.Elapsed:F2}s, three waves, directed flying dashes, drop-through and far gate.");
        }

        private static void VerifyBoss(CourseDefinition level)
        {
            var run = new LevelRun(level: level, encounterSeed: 1);
            bool aimingJump = false;
            bool boostInFlight = false;
            bool forcedMiss = false;
            int chargesSpent = 0;
            int shieldAttacks = 0;
            bool wasPickupReady = false;
            float previousPickup = -1;
            var pickupPositions = new System.Collections.Generic.HashSet<float>();
            for (int tick = 0; tick < 6200 && !run.Finished && run.Deaths == 0; tick++)
            {
                var runner = run.Runner;
                var boss = run.Boss;
                float x = runner.Position.x;
                int direction = 0;
                bool jump = false;
                bool hold = true;
                if (!boss.Exposed)
                {
                    shieldAttacks |= 1 << (3 - boss.RemainingRelays);
                    SteerShield(boss, runner, out direction, out jump);
                }
                else if (boostInFlight)
                {
                    hold = false;
                    if (boss.Phase == TrapPhase.Active)
                        boostInFlight = false;
                }
                else if (!boss.HasCharge)
                {
                    aimingJump = false;
                    direction = boss.PickupReady ? Toward(x, boss.Pickup.center.x, 3) : 0;
                    jump = boss.Phase == TrapPhase.Warning && boss.ChargeRemaining <= 0.21f &&
                        boss.ChargeRemaining > 0.08f && runner.Grounded && boss.Beam.Overlaps(runner.Bounds);
                }
                else if (runner.Grounded && runner.Position.y <= 122)
                {
                    aimingJump = true;
                    jump = true;
                }
                else if (aimingJump && ((!forcedMiss && runner.Position.y < 116) ||
                    (runner.Position.y < 86 && runner.Velocity.y > -30)))
                {
                    forcedMiss = true;
                    jump = true;
                    boostInFlight = true;
                    aimingJump = false;
                    chargesSpent++;
                }
                else if (!aimingJump)
                {
                    direction = Toward(x, 309, 7);
                    jump = runner.Grounded && (x <= 265 || x >= 352);
                }

                run.Step(new Control(direction, jump, hold));
                if (!wasPickupReady && boss.PickupReady)
                {
                    Require(boss.Pickup.x != previousPickup, "Consecutive boost locations must differ.");
                    previousPickup = boss.Pickup.x;
                    pickupPositions.Add(previousPickup);
                }
                wasPickupReady = boss.PickupReady;
            }

            Require(run.Finished && run.Deaths == 0 && run.Boss.Damage == 3 && chargesSpent == 4 && shieldAttacks == 7 && pickupPositions.Count >= 3,
                "The boss replay must recover from a missed boost and land three self-hits after breaking all relays.");
            run.Boss.ResetAfterDeath();
            Require(!run.Boss.Exposed && run.Boss.RemainingRelays == 3 && run.Boss.Damage == 0 &&
                !run.Boss.HasCharge && !run.Boss.RelayPrimed(0),
                "Death must reset the complete fight, including the shield.");
            Debug.Log($"ENCOUNTER CORE: {run.Elapsed:F2}s, six relay hits, one missed boost, three self-hits, and four spawn locations.");
        }

        private static void SteerShield(BossEncounter boss, RunnerState runner, out int direction, out bool jump)
        {
            float x = runner.Position.x;
            jump = false;
            if (boss.CounterAttack && boss.Phase != TrapPhase.Scanning)
            {
                direction = 0;
                if (boss.Phase == TrapPhase.Warning)
                {
                    if (boss.ShotKind == TrapKind.Pulse)
                        jump = runner.Grounded && boss.ChargeRemaining <= 0.22f && boss.Beam.Overlaps(runner.Bounds);
                    else if (Mathf.Abs(x - boss.Beam.center.x) < 34)
                        direction = x < boss.Beam.center.x ? -1 : 1;
                }
                return;
            }

            if (boss.RemainingRelays == 3)
            {
                direction = boss.Phase == TrapPhase.Warning ? (Mathf.Abs(x - boss.Beam.center.x) < 30 ? 1 : 0) :
                    boss.Phase == TrapPhase.Active ? 0 : Toward(x, 90, 4);
                return;
            }

            direction = Toward(x, 310, 4);
            if (boss.RemainingRelays == 2)
            {
                if (boss.Phase == TrapPhase.Warning && boss.ShotKind == TrapKind.Mine &&
                    Mathf.Abs(x - boss.Beam.center.x) < 40 && Mathf.Abs(runner.Position.y - boss.Beam.yMax) < 25)
                {
                    direction = 0;
                    jump = runner.Grounded && boss.ChargeRemaining <= 0.22f;
                }
                if (runner.Grounded && runner.Position.y > 125 && x >= 247 && x <= 319)
                    jump = true;
                return;
            }

            bool pulse = boss.Phase == TrapPhase.Warning && boss.ShotKind == TrapKind.Pulse;
            if (runner.Grounded && boss.Beam.Overlaps(runner.Bounds) && pulse)
                jump = boss.ChargeRemaining <= 0.23f;
            else
                jump = runner.Grounded && runner.Position.y > 125 && x >= 267 && x <= 334 && !pulse;
        }

        private static int Toward(float x, float target, float margin) =>
            Mathf.Abs(x - target) < margin ? 0 : x < target ? 1 : -1;

        private static void Require(bool good, string message)
        {
            if (!good)
                throw new InvalidOperationException(message);
        }
    }
}




