using System;
using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.AI
{
    [Flags]
    public enum Phases
    {
        None = 0,
        Night = 1 << (int)DayPhase.Night, Dawn = 1 << (int)DayPhase.Dawn, Morning = 1 << (int)DayPhase.Morning,
        MiddayLull = 1 << (int)DayPhase.MiddayLull, Afternoon = 1 << (int)DayPhase.Afternoon,
        Maghrib = 1 << (int)DayPhase.Maghrib, EveningKharja = 1 << (int)DayPhase.EveningKharja,
        Daytime = Morning | MiddayLull | Afternoon,
        Evening = Maghrib | EveningKharja,
        All = ~0
    }

    /// A kind of Tunisois: where they like to go at each moment of the day, how fast they walk,
    /// how long they stay. Residents pick their next stop from these weights (ResidentPlanner).
    [CreateAssetMenu(menuName = "Tunisia/Persona")]
    public sealed class Persona : ScriptableObject
    {
        [Serializable]
        public struct Visit
        {
            public PoiType place;
            public Phases when;
            [Min(0f)] public float weight;
            [Tooltip("Extra weight on Fridays (e.g. the mosque at midday).")]
            [Min(0f)] public float fridayBonus;
            [Tooltip("Game minutes spent there.")]
            public Vector2 stayMinutes;
        }

        public string displayNameFr = "Passant";
        [Tooltip("Share of the crowd for each phase (relative to the other personas).")]
        public float crowdShare = 1f;
        public Phases activeIn = Phases.All;
        public Vector2 walkSpeed = new Vector2(1.1f, 1.5f);
        [Tooltip("Weight of an aimless stroll (the kharja) compared with the visits.")]
        public float strollWeight = 1f;
        public Phases strollIn = Phases.All;
        public List<Visit> visits = new List<Visit>();
        [Header("Placeholder body (until M3 characters)")]
        public Color[] outfitColors = { new Color(0.85f, 0.82f, 0.75f) };

        public bool IsActive(DayPhase phase) => (activeIn & Of(phase)) != 0;
        public static Phases Of(DayPhase phase) => (Phases)(1 << (int)phase);
    }
}
