using System.Collections.Generic;
using Tunisia.AI;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Creates the default personas in Assets/Data/Personas (only those missing: edits made in the
    /// Inspector are kept). Who is out and where they go follows docs/GAME_DESIGN.md.
    public static class PersonaLibrary
    {
        public const string Folder = "Assets/Data/Personas";

        static Persona.Visit V(PoiType place, Phases when, float weight, float minStay, float maxStay, float friday = 0f) =>
            new Persona.Visit { place = place, when = when, weight = weight, stayMinutes = new Vector2(minStay, maxStay), fridayBonus = friday };

        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static List<Persona> EnsureDefaults()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Data", "Personas");
            var list = new List<Persona>
            {
                Make("Commuter", "Employé pressé", 1.2f, Phases.Dawn | Phases.Daytime | Phases.Maghrib, new Vector2(1.35f, 1.7f), 0.4f, Phases.All,
                    new[] { C("#2E3440"), C("#3B4A5C"), C("#5A5A5A"), C("#E5E1D8") },
                    V(PoiType.Cafe, Phases.Dawn | Phases.Morning, 4f, 5f, 15f), V(PoiType.Bank, Phases.Morning | Phases.Afternoon, 2f, 10f, 25f),
                    V(PoiType.PostOffice, Phases.Morning, 1.5f, 10f, 30f), V(PoiType.Supermarket, Phases.Afternoon | Phases.Maghrib, 1f, 5f, 15f),
                    V(PoiType.Mosque, Phases.MiddayLull, 0.3f, 15f, 30f, 4f)),
                Make("CafeRegular", "Habitué du café", 1.4f, Phases.All, new Vector2(1.0f, 1.25f), 0.5f, Phases.Evening,
                    new[] { C("#6B5B4B"), C("#8A7A66"), C("#3F4F3F"), C("#C9BFA8") },
                    V(PoiType.Cafe, Phases.All, 6f, 45f, 150f), V(PoiType.FlowerKiosk, Phases.Evening, 0.5f, 3f, 8f),
                    V(PoiType.Mosque, Phases.MiddayLull, 0.5f, 20f, 40f, 4f)),
                Make("Shopper", "Khalti au marché", 1.0f, Phases.Morning | Phases.MiddayLull | Phases.Afternoon | Phases.Maghrib, new Vector2(1.0f, 1.3f), 0.6f, Phases.Afternoon | Phases.Evening,
                    new[] { C("#F2EEE6"), C("#B23A48"), C("#2F6690"), C("#7B6D8D") },   // sefsari white, colourful dresses
                    V(PoiType.Market, Phases.Morning, 5f, 20f, 50f), V(PoiType.Supermarket, Phases.Morning | Phases.Afternoon, 2f, 10f, 20f),
                    V(PoiType.Shop, Phases.Afternoon | Phases.Maghrib, 3f, 10f, 30f), V(PoiType.Mall, Phases.Afternoon | Phases.Maghrib, 2f, 20f, 45f),
                    V(PoiType.FlowerKiosk, Phases.Morning | Phases.Afternoon, 1f, 3f, 8f)),
                Make("Tourist", "Touriste perdu", 0.6f, Phases.Morning | Phases.MiddayLull | Phases.Afternoon | Phases.Maghrib | Phases.EveningKharja, new Vector2(0.9f, 1.2f), 1.0f, Phases.All,
                    new[] { C("#E8C07D"), C("#9BC1BC"), C("#F4F1BB"), C("#ED6A5A") },
                    V(PoiType.Landmark, Phases.Daytime | Phases.Maghrib, 4f, 10f, 25f), V(PoiType.Gate, Phases.Daytime, 3f, 10f, 20f),
                    V(PoiType.Church, Phases.Morning | Phases.Afternoon, 2f, 10f, 20f), V(PoiType.Cafe, Phases.All, 2f, 20f, 45f),
                    V(PoiType.Market, Phases.Morning, 2f, 15f, 30f), V(PoiType.Theatre, Phases.EveningKharja, 1f, 30f, 90f),
                    V(PoiType.Hotel, Phases.EveningKharja, 1f, 30f, 60f)),
                Make("Student", "Étudiant", 0.8f, Phases.Morning | Phases.MiddayLull | Phases.Afternoon | Phases.Evening, new Vector2(1.2f, 1.6f), 0.8f, Phases.Evening,
                    new[] { C("#1F3A5F"), C("#C0392B"), C("#F1C40F"), C("#27AE60"), C("#ECF0F1") },
                    V(PoiType.School, Phases.Morning, 3f, 60f, 180f), V(PoiType.Cafe, Phases.Afternoon | Phases.Evening, 3f, 30f, 90f),
                    V(PoiType.Mall, Phases.Afternoon | Phases.Evening, 1.5f, 20f, 60f), V(PoiType.Cinema, Phases.EveningKharja, 1f, 90f, 120f)),
                Make("Grandmother", "Hajja", 0.5f, Phases.Dawn | Phases.Morning | Phases.Afternoon | Phases.Maghrib, new Vector2(0.7f, 0.95f), 0.4f, Phases.Maghrib,
                    new[] { C("#F5F2EA"), C("#E9E4D8") },   // the white sefsari
                    V(PoiType.Market, Phases.Dawn | Phases.Morning, 5f, 30f, 60f), V(PoiType.Mosque, Phases.MiddayLull | Phases.Afternoon, 1f, 20f, 40f, 3f),
                    V(PoiType.FlowerKiosk, Phases.Morning, 1f, 3f, 8f)),
            };
            AssetDatabase.SaveAssets();
            return list;
        }

        static Persona Make(string file, string nameFr, float share, Phases active, Vector2 speed, float stroll, Phases strollIn,
                            Color[] colors, params Persona.Visit[] visits)
        {
            string path = $"{Folder}/{file}.asset";
            var p = AssetDatabase.LoadAssetAtPath<Persona>(path);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<Persona>();
            p.displayNameFr = nameFr; p.crowdShare = share; p.activeIn = active; p.walkSpeed = speed;
            p.strollWeight = stroll; p.strollIn = strollIn; p.outfitColors = colors;
            p.visits = new List<Persona.Visit>(visits);
            AssetDatabase.CreateAsset(p, path);
            return p;
        }
    }
}
