using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SignalRun
{
    [Serializable]
    public struct GhostFrame
    {
        public float time;
        public float x;
        public float y;
        public int facing;
        public bool visible;

        public GhostFrame(float time, Vector2 position, int facing, bool visible)
        {
            this.time = time;
            x = position.x;
            y = position.y;
            this.facing = facing;
            this.visible = visible;
        }

        public Vector2 Position => new Vector2(x, y);
    }

    [Serializable]
    public sealed class GhostReplay
    {
        private const int Format = 1;
        public int format;
        public int course;
        public float duration;
        public List<GhostFrame> frames;

        public GhostReplay(int course, float duration, List<GhostFrame> frames)
        {
            format = Format;
            this.course = course;
            this.duration = duration;
            this.frames = frames;
        }

        public bool ValidFor(int level)
        {
            if (format != Format || course != level || !Finite(duration) || duration <= 0 ||
                frames == null || frames.Count < 2 || frames[0].time != 0 ||
                frames[frames.Count - 1].time != duration)
                return false;

            float previous = -1;
            foreach (GhostFrame frame in frames)
            {
                if (!Finite(frame.time) || frame.time <= previous || !Finite(frame.x) || !Finite(frame.y))
                    return false;
                previous = frame.time;
            }

            return true;
        }

        public bool TrySample(float time, out GhostFrame pose)
        {
            pose = default;
            if (time < 0 || time > duration)
                return false;

            int low = 0;
            int high = frames.Count;
            while (low + 1 < high)
            {
                int middle = (low + high) / 2;
                if (frames[middle].time <= time)
                    low = middle;
                else
                    high = middle;
            }

            pose = frames[low];
            if (!pose.visible)
                return false;
            if (high == frames.Count)
                return true;

            GhostFrame next = frames[high];
            if (next.visible && (next.Position - pose.Position).sqrMagnitude <= 25 * 25)
            {
                float blend = Mathf.InverseLerp(pose.time, next.time, time);
                Vector2 position = Vector2.Lerp(pose.Position, next.Position, blend);
                pose.x = position.x;
                pose.y = position.y;
            }

            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public sealed class GhostRecorder
    {
        private readonly List<GhostFrame> frames = new List<GhostFrame>();
        private bool wasVisible;
        private int steps;

        public GhostRecorder(LevelRun run) => Capture(run);

        public void Step(LevelRun run)
        {
            steps++;
            bool visible = run.RespawnDelay <= 0;
            // Keep the 30 Hz trail and exact visibility changes between its samples.
            if (steps % 4 == 0 || visible != wasVisible || run.Finished)
                Capture(run);
        }

        public GhostReplay Complete(int course, LevelRun run) => run.Finished
            ? new GhostReplay(course, run.Elapsed, frames) : null;

        private void Capture(LevelRun run)
        {
            wasVisible = run.RespawnDelay <= 0;
            frames.Add(new GhostFrame(run.Elapsed, run.Runner.Position, run.Facing, wasVisible));
        }
    }

    public sealed class GhostStore
    {
        private readonly string directory;

        public GhostStore(string directory) => this.directory = directory;

        public GhostReplay Load(int course)
        {
            try
            {
                return Read(PathFor(course), course);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Ghost replay unavailable: {error.Message}");
                return null;
            }
        }

        public bool SaveBest(GhostReplay replay)
        {
            if (replay == null || !replay.ValidFor(replay.course))
                return false;

            string path = PathFor(replay.course);
            try
            {
                Directory.CreateDirectory(directory);
                using (new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                {
                    GhostReplay previous = Read(path, replay.course);
                    if (previous != null && previous.duration <= replay.duration)
                        return false;

                    string pending = path + ".tmp";
                    File.WriteAllText(pending, JsonUtility.ToJson(replay));
                    if (File.Exists(path))
                        File.Replace(pending, path, null);
                    else
                        File.Move(pending, path);
                    return true;
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Ghost replay could not be saved: {error.Message}");
                return false;
            }
        }

        internal bool ClearBest(int course)
        {
            if (!Directory.Exists(directory))
                return true;

            string path = PathFor(course);
            try
            {
                using (new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                {
                    File.Delete(path + ".tmp");
                    File.Delete(path);
                }
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Ghost replay could not be reset: {error.Message}");
                return false;
            }
        }

        private string PathFor(int course) => Path.Combine(directory, $"course-{course}.json");

        private static GhostReplay Read(string path, int course)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                GhostReplay replay = JsonUtility.FromJson<GhostReplay>(File.ReadAllText(path));
                return replay != null && replay.ValidFor(course) ? replay : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
