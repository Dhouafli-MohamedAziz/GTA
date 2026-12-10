using Tunisia.AI;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Interaction
{
    /// Now and then, an elder you greet asks for a small favour: fetch some bread, mint or milk from
    /// a shop nearby. They wait where they are (a pin shows the shop, then them), and bringing the
    /// bag back earns a blessing and a little standing in the neighbourhood. At most one ask per day.
    /// ResidentChat owns the E key; it asks this component first whenever someone is in reach.
    public sealed class GrandmaErrand : MonoBehaviour
    {
        public enum Step { None, Offered, Going, Returning }

        public const string Persona = "Grandmother";
        public const string DoneCounter = "errands_done";
        [Range(0f, 1f)] public float offerChance = 0.5f;
        public float offerSeconds = 8f;
        public float shopReach = 8f;
        public float giveUpDistance = 350f;
        public float giveUpHours = 10f;
        public int goodNeighbourTarget = 3;

        public Step Current { get; private set; }
        public CityResident Elder { get; private set; }
        public CityPoi Shop { get; private set; }
        public string ItemKey { get; private set; }

        ThirdPersonPlayer player;
        float offerUntil;
        double acceptedAt;
        int lastOfferDay = -1;
        readonly System.Random rng = new System.Random();

        void Start() => player = FindAnyObjectByType<ThirdPersonPlayer>();

        /// Called when the player greets a resident: an elder may ask for a favour instead of chatting.
        public bool TryOffer(CityResident who, bool force = false)
        {
            var clock = WorldClock.Current;
            if (Current != Step.None || who == null || clock == null || player == null) return false;
            if (who.persona == null || who.persona.name != Persona) return false;
            if (!force && (clock.Now.Day == lastOfferDay || rng.NextDouble() >= offerChance)) return false;

            var shop = ErrandLogic.PickShop(CityPoiRegistry.Database, who.transform.position, clock.Now.Weekday, clock.Now.Hour);
            if (shop == null) return false;

            lastOfferDay = clock.Now.Day;
            Elder = who; Shop = shop;
            ItemKey = ErrandLogic.ItemKey(shop.type, rng.NextDouble());
            who.Hold(true);
            who.Chat(player.transform.position, 6f);
            Speech.Say(ResidentTalkLogic.SpeakerKey(Persona), "errand.ask", 6f, Loc.Get(ItemKey), ShopName);
            offerUntil = Time.time + offerSeconds;
            Current = Step.Offered;
            return true;
        }

        /// The E prompt to show for this resident, or null to let the normal chat run.
        public string PromptFor(CityResident who)
        {
            if (who == null || who != Elder) return null;
            if (Current == Step.Offered) return "errand.accept";
            if (Current == Step.Returning) return "errand.give";
            return null;
        }

        /// E was pressed on the resident whose prompt came from PromptFor.
        public void Press(CityResident who)
        {
            if (who != Elder) return;
            if (Current == Step.Offered) Accept();
            else if (Current == Step.Returning) Give();
        }

        public void Accept()
        {
            if (Current != Step.Offered) return;
            acceptedAt = WorldClock.Current != null ? WorldClock.Current.TotalHours : 0.0;
            Current = Step.Going;
            Pin(Shop.position);
            Speech.Toast(Loc.Format("errand.go", Loc.Get(ItemKey), ShopName), 4f);
        }

        public void Give()
        {
            if (Current != Step.Returning) return;
            var who = Elder;
            Clear();
            who.Hold(false);
            if (player != null) who.Chat(player.transform.position, 4.5f);
            Speech.Say(ResidentTalkLogic.SpeakerKey(Persona), "errand.thanks", 4.5f);
            GameState.Reputation++;
            Speech.Toast(Loc.Get("errand.rep"), 3f);
            if (GameState.Count(DoneCounter) >= goodNeighbourTarget) Achievements.Unlock("good_neighbour");
        }

        void Update()
        {
            if (Current == Step.None) return;
            if (Elder == null || !Elder.gameObject.activeInHierarchy || player == null) { Clear(); return; }

            switch (Current)
            {
                case Step.Offered:
                    if (Time.time > offerUntil) { Elder.Hold(false); Clear(); }
                    return;
                case Step.Going:
                    Pin(Shop.position);
                    if (Flat(Shop.position - player.transform.position).magnitude < shopReach)
                    {
                        Current = Step.Returning;
                        Speech.Toast(Loc.Format("errand.got", Loc.Get(ItemKey)), 3.5f);
                    }
                    break;
                case Step.Returning:
                    Pin(Elder.transform.position);
                    break;
            }

            var clock = WorldClock.Current;
            bool tooFar = Flat(Elder.transform.position - player.transform.position).magnitude > giveUpDistance;
            bool tooLate = clock != null && clock.TotalHours - acceptedAt > giveUpHours;
            if (tooFar || tooLate)
            {
                Elder.Hold(false);
                Clear();
                Speech.Toast(Loc.Get("errand.gone"), 3.5f);
            }
        }

        void Clear()
        {
            if (Current == Step.Going || Current == Step.Returning) Gps.HasHint = false;
            Current = Step.None;
            Elder = null; Shop = null;
        }

        static void Pin(Vector3 p) { Gps.HasHint = true; Gps.Hint = p; }

        string ShopName => Shop == null ? "" : !string.IsNullOrEmpty(Shop.nameFr) ? Shop.nameFr : PoiCatalog.GenericFr(Shop.type);

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
