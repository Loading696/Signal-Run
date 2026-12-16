using System;
using UnityEngine;

namespace SignalRun
{
    [Serializable]
    public struct SoundCue
    {
        public AudioClip clip;
        [Range(0, 1)] public float volume;
    }

    [Serializable]
    public struct MineWarningCue
    {
        [Range(0, 1)] public float time;
        public SoundCue sound;
    }

    [CreateAssetMenu(menuName = "Signal Run/Sound Bank")]
    public sealed class SignalSoundBank : ScriptableObject
    {
        public SoundCue bootA;
        public SoundCue bootB;
        public SoundCue landing;
        public SoundCue jump;
        public SoundCue hit;
        public SoundCue checkpoint;
        public SoundCue finish;
        public SoundCue practice;
        public SoundCue beamLock;
        public SoundCue beamFire;
        public MineWarningCue[] mineWarnings = Array.Empty<MineWarningCue>();
        public SoundCue mineFire;
        public SoundCue pulseCharge;
        public SoundCue pulseFire;

        public SoundCue menuMusic;
        public SoundCue runMusic;
        public SoundCue coreMusic;
        public SoundCue droneDash;
        public SoundCue relayBreak;

        public SoundCue foundryMusic;
        [Tooltip("One ambient loop per campaign scene, in Course.SceneName order.")]
        public SoundCue[] ambience = Array.Empty<SoundCue>();
        public SoundCue pressWarning;
        public SoundCue pressStrike;
        public SoundCue fieldWarning;
        public SoundCue fieldStrike;

        private void OnValidate()
        {
            if (mineWarnings != null)
                Array.Sort(mineWarnings, (a, b) => a.time.CompareTo(b.time));
        }
    }
}

