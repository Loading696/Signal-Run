using System;
using UnityEngine;

namespace SignalRun
{
    internal sealed class SignalAudio
    {
        private readonly AudioSource effects;
        private readonly AudioSource warning;
        private AudioSource music;
        private AudioSource outgoing;
        private readonly AudioSource ambience;
        private readonly SignalSoundBank sounds;
        private float musicGain = 1;
        private float effectsGain = 1;
        private float warningGain = 1;
        private float trackVolume, outgoingVolume, ambientVolume;
        private float transition, ambientFade, mixLevel = 1;
        private float alertTime;
        private bool duckMusic, inMenu;
        private int nextMineCue;
        private float mineWarningDuration;

        public float MusicGain
        {
            get => musicGain;
            set
            {
                musicGain = Mathf.Clamp01(value);
                ApplyMix();
            }
        }

        public float EffectsGain
        {
            get => effectsGain;
            set
            {
                effectsGain = Mathf.Clamp01(value);
                effects.volume = effectsGain;
                warning.volume = effectsGain * warningGain;
                ApplyMix();
            }
        }

        public SignalAudio(GameObject owner, SignalSoundBank sounds)
        {
            this.sounds = sounds ? sounds : throw new ArgumentNullException(nameof(sounds));
            AudioSource Source(bool loop)
            {
                var source = owner.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = loop;
                return source;
            }
            effects = Source(false);
            warning = Source(false);
            music = Source(true);
            outgoing = Source(true);
            ambience = Source(true);
        }

        public bool Muted
        {
            get => effects.mute;
            set
            {
                effects.mute = warning.mute = music.mute = outgoing.mute = ambience.mute = value;
            }
        }

        public void SelectMusic(bool menu, bool core, bool foundry, int level = -1)
        {
            inMenu = menu;
            if (!menu && level >= 0 && level < sounds.ambience.Length)
            {
                SoundCue bed = sounds.ambience[level];
                ambientVolume = bed.volume;
                if (ambience.clip != bed.clip)
                {
                    ambience.clip = bed.clip;
                    ambientFade = 0;
                    ambience.volume = 0;
                    if (bed.clip) ambience.Play();
                }
            }

            SoundCue track = menu ? sounds.menuMusic : core ? sounds.coreMusic : foundry ? sounds.foundryMusic : sounds.runMusic;
            if (music.clip == track.clip) return;

            outgoing.Stop();
            (music, outgoing) = (outgoing, music);
            outgoingVolume = trackVolume * Mathf.Sqrt(transition);
            transition = 0;
            music.clip = track.clip;
            trackVolume = track.volume;
            ApplyMix();
            if (track.clip) music.Play();
        }

        public void DuckMusic(bool ducked) => duckMusic = ducked;

        // Advance on presentation time, including menus, pause and the results screen.
        public void UpdateMix(float dt)
        {
            alertTime = Mathf.Max(0, alertTime - dt);
            float target = duckMusic ? 0.32f : alertTime > 0 && effectsGain > 0 ? 0.74f : 1f;
            mixLevel = Mathf.MoveTowards(mixLevel, target, dt * (target < mixLevel ? 4f : 1.65f));
            transition = Mathf.MoveTowards(transition, 1, dt / 0.55f);
            ambientFade = Mathf.MoveTowards(ambientFade, inMenu ? 0 : 1, dt / 0.7f);
            ApplyMix();
            if (transition >= 1 && outgoing.clip)
            {
                outgoing.Stop();
                outgoing.clip = null;
            }
            if (inMenu && ambientFade <= 0 && ambience.clip)
            {
                ambience.Stop();
                ambience.clip = null;
            }
        }

        private void ApplyMix()
        {
            music.volume = musicGain * trackVolume * mixLevel * Mathf.Sqrt(transition);
            outgoing.volume = musicGain * outgoingVolume * mixLevel * Mathf.Sqrt(1 - transition);
            ambience.volume = effectsGain * ambientVolume * ambientFade * mixLevel;
        }

        public void Footstep(bool left)
        {
            Play(effects, left ? sounds.bootA : sounds.bootB);
        }

        public void Land(float weight)
        {
            if (sounds.landing.clip)
                effects.PlayOneShot(sounds.landing.clip, sounds.landing.volume * weight);
        }

        public void MachineCue(MachineKind kind, TrapPhase phase)
        {
            if (phase == TrapPhase.Scanning)
                return;
            if (phase == TrapPhase.Warning) alertTime = Mathf.Max(alertTime, 0.3f);
            SoundCue cue = kind == MachineKind.Press ?
                (phase == TrapPhase.Warning ? sounds.pressWarning : sounds.pressStrike) :
                (phase == TrapPhase.Warning ? sounds.fieldWarning : sounds.fieldStrike);
            Play(effects, cue);
        }

        public void DroneDash() => Play(effects, sounds.droneDash);
        public void RelayBreak() => Play(effects, sounds.relayBreak);

        public void Stop()
        {
            effects.Stop();
            alertTime = 0;
            StopWarning();
        }

        public void StopWarning()
        {
            warning.Stop();
            warning.clip = null;
            mineWarningDuration = 0;
            nextMineCue = 0;
        }

        public void Jump() => Play(effects, sounds.jump);
        public void Hit() => Play(effects, sounds.hit);
        public void Checkpoint() => Play(effects, sounds.checkpoint);
        public void Finish() => Play(effects, sounds.finish);

        public void Release(TrapKind kind, bool safe)
        {
            StopWarning();
            Play(effects, safe ? sounds.practice : kind switch
            {
                TrapKind.Mine => sounds.mineFire,
                TrapKind.Pulse => sounds.pulseFire,
                _ => sounds.beamFire
            });
        }

        public void Warn(TrapKind kind, float total, float remaining)
        {
            StopWarning();
            alertTime = Mathf.Max(alertTime, remaining);
            float elapsed = Mathf.Clamp(total - remaining, 0, total);
            if (kind == TrapKind.Mine)
            {
                mineWarningDuration = total;
                warning.pitch = 1;
                warningGain = 1;
                warning.volume = effectsGain;
                while (nextMineCue < sounds.mineWarnings.Length &&
                    sounds.mineWarnings[nextMineCue].time * total < elapsed)
                    nextMineCue++;
                return;
            }

            SoundCue cue = kind == TrapKind.Pulse ? sounds.pulseCharge : sounds.beamLock;
            if (!cue.clip || total <= 0)
                return;
            float speed = kind == TrapKind.Pulse ? cue.clip.length / total : 1;
            float offset = elapsed * speed;
            if (offset >= cue.clip.length)
                return;

            warning.clip = cue.clip;
            warning.pitch = speed;
            warningGain = cue.volume;
            warning.volume = effectsGain * warningGain;
            warning.timeSamples = Mathf.Clamp(Mathf.RoundToInt(offset * cue.clip.frequency), 0, cue.clip.samples - 1);
            warning.Play();
        }

        public void AdvanceWarning(float remaining)
        {
            if (mineWarningDuration <= 0)
                return;

            float progress = 1 - remaining / mineWarningDuration;
            while (nextMineCue < sounds.mineWarnings.Length && sounds.mineWarnings[nextMineCue].time <= progress)
                Play(warning, sounds.mineWarnings[nextMineCue++].sound);
        }

        public void Dispose()
        {
            if (effects && warning)
                Stop();
            if (music) music.Stop();
            if (outgoing) outgoing.Stop();
            if (ambience) ambience.Stop();
        }

        private static void Play(AudioSource source, SoundCue cue)
        {
            if (cue.clip)
                source.PlayOneShot(cue.clip, cue.volume);
        }
    }
}
