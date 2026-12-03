using System;
using System.Collections.Generic;
using System.IO;
using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Game
{
    /// Everything that persists between sessions.
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public double totalHours;
        public int millimes;
        [Tooltip("Neighbourhood reputation (\"wled el houma\").")]
        public int reputation;
        public List<string> collectibles = new List<string>();
        public List<JobProgress> jobs = new List<JobProgress>();
        [Tooltip("Running tallies for achievements (taxi hails, Khalti's calls...).")]
        public List<Counter> counters = new List<Counter>();
        public string savedAtUtc;

        [Serializable]
        public struct JobProgress { public string jobId; public int completed; public int bestScore; }

        [Serializable]
        public struct Counter { public string id; public int value; }
    }

    /// The player's running state, read and changed by gameplay systems.
    public static class GameState
    {
        public const int StartingMillimes = 20000;   // the cousin lands with 20 DT

        public static Wallet Wallet { get; private set; } = new Wallet(StartingMillimes);
        public static int Reputation;
        public static readonly HashSet<string> Collectibles = new HashSet<string>();
        public static readonly Dictionary<string, SaveData.JobProgress> Jobs = new Dictionary<string, SaveData.JobProgress>();
        public static readonly Dictionary<string, int> Counters = new Dictionary<string, int>();

        /// Adds to a named tally and returns the new value.
        public static int Count(string id, int delta = 1)
        {
            Counters.TryGetValue(id, out int v);
            return Counters[id] = v + delta;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Wallet = new Wallet(StartingMillimes);
            Reputation = 0;
            Collectibles.Clear();
            Jobs.Clear();
            Counters.Clear();
        }

        public static SaveData Capture(double totalHours)
        {
            var data = new SaveData
            {
                totalHours = totalHours, millimes = Wallet.millimes, reputation = Reputation,
                savedAtUtc = DateTime.UtcNow.ToString("o")
            };
            data.collectibles.AddRange(Collectibles);
            data.collectibles.Sort(StringComparer.Ordinal);
            data.jobs.AddRange(Jobs.Values);
            foreach (var kv in Counters) data.counters.Add(new SaveData.Counter { id = kv.Key, value = kv.Value });
            data.counters.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return data;
        }

        public static void Apply(SaveData data)
        {
            Reset();
            Wallet = new Wallet(data.millimes);
            Reputation = data.reputation;
            foreach (var c in data.collectibles) Collectibles.Add(c);
            foreach (var j in data.jobs) if (!string.IsNullOrEmpty(j.jobId)) Jobs[j.jobId] = j;
            if (data.counters != null) foreach (var c in data.counters) if (!string.IsNullOrEmpty(c.id)) Counters[c.id] = c.value;
        }
    }

    /// JSON saves in Application.persistentDataPath (one slot for now).
    public static class SaveSystem
    {
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "ahla_tunis_save.json");

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            var data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.version > SaveData.CurrentVersion) return null;   // written by a newer build
            if (data.collectibles == null) data.collectibles = new List<string>();
            if (data.jobs == null) data.jobs = new List<SaveData.JobProgress>();
            return data;
        }

        public static void Save(string path = null)
        {
            var clock = WorldClock.Current;
            var data = GameState.Capture(clock != null ? clock.TotalHours : 0.0);
            path = path ?? DefaultPath;
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, ToJson(data));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);   // never leave a half-written save
        }

        public static bool Load(string path = null)
        {
            path = path ?? DefaultPath;
            if (!File.Exists(path)) return false;
            var data = FromJson(File.ReadAllText(path));
            if (data == null) return false;
            GameState.Apply(data);
            WorldClock.Current?.Restore(data.totalHours);
            return true;
        }
    }
}
