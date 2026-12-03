using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tunisia.Game.Food
{
    /// Buying food and drink at the city's cafés, food counters, the Marché Central and the jasmine
    /// kiosks. Walk up to an open place: E buys, 1 / 2 go through the menu. Spicy food burns with
    /// harissa (a short sprint boost and a red flush); a café drink comes with a terrace seat facing
    /// the street, where the clock runs faster and every minute counts towards Professional Observer.
    public sealed class FoodStalls : MonoBehaviour
    {
        public float range = 4.5f;

        readonly List<CityPoi> places = new List<CityPoi>();
        ThirdPersonPlayer player;
        ProtagonistController body;
        CityPoi near;
        int choice;
        float poll, harissa;
        string lastPrompt;

        // Seated at a café.
        CityPoi seat;
        GameObject chair;
        Material wood;
        float savedClockSpeed = 1f;
        double sitStartHours;
        int observedAtSit;

        // The harissa flush.
        Volume volume;
        VolumeProfile profile;

        public bool Seated => seat != null;
        public float HarissaLeft => harissa;
        public CityPoi Near => near;

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            body = player != null ? player.GetComponentInChildren<ProtagonistController>() : null;
            var db = CityPoiRegistry.Database;
            if (db != null) foreach (var p in db.pois) if (StreetFood.Sells(p.type)) places.Add(p);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var color = profile.Add<ColorAdjustments>(true);
            color.colorFilter.Override(new Color(1f, 0.8f, 0.74f));
            color.saturation.Override(15f);
            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.6f, 0.05f, 0f));
            vignette.intensity.Override(0.32f);
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.sharedProfile = profile;
            volume.weight = 0f;
        }

        void Update()
        {
            if (player == null) return;
            UpdateHarissa();
            if (seat != null) { UpdateSeated(); return; }
            if (player.currentVehicle != null || player.isInputLocked) { near = null; return; }

            if ((poll -= Time.deltaTime) <= 0f)
            {
                poll = 0.25f;
                var found = Nearest(player.transform.position);
                if (found != near) { near = found; choice = 0; lastPrompt = null; }
            }
            if (near == null || EasterEggs.LePacha.PlayerNear) return;

            var menu = StreetFood.MenuFor(near.type);
            if (GameInput.NextPressed) choice = (choice + 1) % menu.Length;
            if (GameInput.PreviousPressed) choice = (choice + menu.Length - 1) % menu.Length;
            string item = menu[choice];
            string text = Loc.Format(menu.Length > 1 ? "food.hint" : "food.hint1", Loc.Get(StreetFood.NameKey(item)), Wallet.Format(StreetFood.Price(item)));
            EventBus.Publish(new PromptShown { Text = text });
            if (GameInput.InteractPressed) Buy(near, item);
        }

        /// The nearest open place that sells something, within range.
        CityPoi Nearest(Vector3 from)
        {
            var clock = WorldClock.Current;
            CityPoi best = null;
            float bestD = range * range;
            foreach (var p in places)
            {
                float d = (new Vector3(p.position.x, from.y, p.position.z) - from).sqrMagnitude;
                if (d >= bestD) continue;
                if (clock != null && !p.IsOpen(clock.Now.Weekday, clock.Now.Hour)) continue;
                best = p; bestD = d;
            }
            return best;
        }

        public bool Buy(CityPoi place, string item)
        {
            int price = StreetFood.Price(item);
            if (!GameState.Wallet.TrySpend(price, item))
            {
                Speech.Toast(Loc.Get("food.broke"), 2.5f);
                return false;
            }
            GameState.Count(StreetFood.EatenCounter);
            SoundCue.Play("coin");
            Speech.Say(SellerKey(place.type), item == "mechmoum" ? "food.mechmoum" : "food.bsa7a", 2.5f);

            if (StreetFood.Spicy(item))
            {
                harissa = StreetFood.AfterMeal(item, harissa);
                Speech.Toast(Loc.Get("food.harissa"), 3f);
                Achievements.Unlock("harissa");
            }
            if (StreetFood.Sits(item)) Sit(place);
            return true;
        }

        static string SellerKey(PoiType type) =>
            type == PoiType.Cafe ? "food.seller.cafe" : type == PoiType.FlowerKiosk ? "food.seller.flowers" : "food.seller";

        void UpdateHarissa()
        {
            if (harissa > 0f) harissa = Mathf.Max(0f, harissa - Time.deltaTime);
            player.boostMultiplier = StreetFood.Boost(harissa);
            if (volume != null) volume.weight = Mathf.Clamp01(harissa / 5f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f));
        }

        // ------------------------------------------------------------ the terrace seat

        void Sit(CityPoi place)
        {
            seat = place;
            // Face the street: away from the building, as Tunisian café chairs do.
            Vector3 fwd = place.position - place.center; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f || fwd.sqrMagnitude > 150f * 150f) fwd = player.transform.forward;
            fwd.Normalize();
            Vector3 pos = Ground(player.transform.position);

            if (wood == null) wood = Tunisia.Vehicles.CarBodies.NewMaterial(new Color(0.16f, 0.3f, 0.2f));   // terrace green
            chair = new GameObject("CafeChair");
            chair.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd));
            Part(chair.transform, new Vector3(0f, 0.43f, -0.05f), new Vector3(0.45f, 0.05f, 0.45f));    // seat
            Part(chair.transform, new Vector3(0f, 0.75f, -0.27f), new Vector3(0.45f, 0.6f, 0.04f));    // back
            Part(chair.transform, new Vector3(0f, 0.36f, 0.95f), new Vector3(0.5f, 0.04f, 0.5f));      // table top
            Part(chair.transform, new Vector3(0f, 0.18f, 0.95f), new Vector3(0.06f, 0.36f, 0.06f));    // table leg

            player.transform.rotation = Quaternion.LookRotation(fwd);
            player.isInputLocked = true;
            if (body != null) body.SetSitting(true);

            var clock = WorldClock.Current;
            if (clock != null)
            {
                savedClockSpeed = clock.speed;
                clock.speed = savedClockSpeed * StreetFood.SitTimeSpeed;
                sitStartHours = clock.TotalHours;
            }
            observedAtSit = GameState.Count(StreetFood.ObserverCounter, 0);
            lastPrompt = null;
        }

        void UpdateSeated()
        {
            var clock = WorldClock.Current;
            if (clock != null)
            {
                int watched = (int)((clock.TotalHours - sitStartHours) * 60.0);
                int before = GameState.Count(StreetFood.ObserverCounter, 0);
                int now = observedAtSit + watched;
                if (now > before)
                {
                    GameState.Counters[StreetFood.ObserverCounter] = now;
                    if (StreetFood.Observe(before, now - before)) Achievements.Unlock("observer");
                }
            }
            string text = Loc.Get("food.sit.hint");
            if (text != lastPrompt || Time.frameCount % 30 == 0) { lastPrompt = text; EventBus.Publish(new PromptShown { Text = text }); }
            if (GameInput.InteractPressed || GameInput.JumpPressed || GameInput.Move.sqrMagnitude > 0.25f) Stand();
        }

        public void Stand()
        {
            if (seat == null) return;
            seat = null;
            if (chair != null) Destroy(chair);
            if (player != null) player.isInputLocked = false;
            if (body != null) body.SetSitting(false);
            var clock = WorldClock.Current;
            if (clock != null) clock.speed = savedClockSpeed;
            int h = GameState.Count(StreetFood.ObserverCounter, 0) / 60;
            Speech.Toast(Loc.Format("food.observed", Mathf.Min(h, StreetFood.ObserverMinutes / 60)), 2.5f);
        }

        /// The pavement under a point (the player's own collider skipped).
        Vector3 Ground(Vector3 p)
        {
            float best = float.MaxValue; Vector3 hitAt = new Vector3(p.x, p.y - 1f, p.z);
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(player.transform)) continue;
                if (h.distance < best) { best = h.distance; hitAt = h.point; }
            }
            return hitAt;
        }

        void Part(Transform parent, Vector3 pos, Vector3 scale)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = wood;
        }

        void OnDisable() { if (seat != null) Stand(); }

        void OnDestroy()
        {
            if (profile != null) Destroy(profile);
            if (wood != null) Destroy(wood);
        }
    }
}
