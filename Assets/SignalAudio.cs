using System;
using UnityEngine;

namespace SignalRun
{
    internal sealed class SignalAudio
    {
        private readonly AudioSource effects;
        private readonly AudioSource warning;
        private readonly AudioSource music;
        private readonly SignalSoundBank sounds;
        private float musicGain = 1;
        private float trackVolume;
        private bool duckMusic;
        private float effectsGain = 1;
        private int nextMineCue;

        public float MusicGain
        {
            get => musicGain;
            set
            {
                musicGain = Mathf.Clamp01(value);
                ApplyMusicVolume();
            }
        }

        public float EffectsGain
        {
            get => effectsGain;
            set
            {
                effectsGain = Mathf.Clamp01(value);
                effects.volume = effectsGain;
            }
        }
        private float mineWarningDuration;

        public SignalAudio(GameObject owner, SignalSoundBank sounds)
        {
            this.sounds = sounds ? sounds : throw new ArgumentNullException(nameof(sounds));
            effects = owner.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            warning = owner.AddComponent<AudioSource>();
            warning.playOnAwake = false;
            music = owner.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
        }

        public bool Muted
        {
            get => effects.mute;
            set
            {
                effects.mute = value;
                warning.mute = value;
                music.mute = value;
            }
        }

        public void SelectMusic(bool menu, bool core, bool foundry)
        {
            SoundCue track = menu ? sounds.menuMusic : core ? sounds.coreMusic : foundry ? sounds.foundryMusic : sounds.runMusic;
            if (music.clip == track.clip)
                return;
            music.clip = track.clip;
            trackVolume = track.volume;
            ApplyMusicVolume();
            if (track.clip)
                music.Play();
        }

        public void DuckMusic(bool ducked)
        {
            duckMusic = ducked;
            ApplyMusicVolume();
        }

        private void ApplyMusicVolume() => music.volume = musicGain * trackVolume * (duckMusic ? 0.32f : 1f);

        public void MachineCue(MachineKind kind, TrapPhase phase)
        {
            if (phase == TrapPhase.Scanning)
                return;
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
            float elapsed = Mathf.Clamp(total - remaining, 0, total);
            if (kind == TrapKind.Mine)
            {
                mineWarningDuration = total;
                warning.pitch = 1;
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
            warning.volume = effectsGain * cue.volume;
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
            if (music)
                music.Stop();
        }

        private static void Play(AudioSource source, SoundCue cue)
        {
            if (cue.clip)
                source.PlayOneShot(cue.clip, cue.volume);
        }
    }
}
