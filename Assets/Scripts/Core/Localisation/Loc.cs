using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tunisia.Core
{
    public enum Language { Derja, Fr, En }

    public struct LanguageChanged : IGameEvent { public Language Language; }

    /// Player-facing text in Tunisian Derja (written in the Latin chat alphabet Tunisians text in:
    /// 3 = ع, 7 = ح, 9 = ق, 5 = خ), French and English. UI chrome follows the chosen language;
    /// spoken lines are always shown in Derja with a subtitle in the chosen language (Line).
    public static class Loc
    {
        public static Language Current { get; private set; } = Language.Fr;

        public static void Set(Language language)
        {
            if (language == Current) return;
            Current = language;
            EventBus.Publish(new LanguageChanged { Language = language });
        }

        /// Key → { Derja, FR, EN }.
        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
        {
            // HUD and phone
            { "hud.wallet",        new[] { "Flousi", "Porte-monnaie", "Wallet" } },
            { "phone.title",       new[] { "Telifouni", "Téléphone", "Phone" } },
            { "phone.jobs",        new[] { "Khedma", "Petits boulots", "Odd jobs" } },
            { "phone.messages",    new[] { "Messeget", "Messages", "Messages" } },
            { "phone.language",    new[] { "Lougha", "Langue", "Language" } },
            { "phone.back",        new[] { "Rja3", "Retour", "Back" } },
            { "phone.close",       new[] { "Sakker (P)", "Fermer (P)", "Close (P)" } },
            { "phone.nomessages",  new[] { "Ma famma 7atta message.", "Aucun message.", "No messages." } },
            { "job.taxi.name",     new[] { "Taxi jaune", "Taxi jaune", "Taxi jaune" } },
            { "job.taxi.desc",     new[] { "Erkeb el taxi el asfer fi chera3 Bourguiba w ekbes E.", "Monte dans le taxi jaune garé avenue Bourguiba et appuie sur E.", "Get in the yellow taxi parked on Avenue Bourguiba and press E." } },
            { "job.taxi.stats",    new[] { "{0} courset · {1}", "{0} courses · {1}", "{0} rides · {1}" } },
            { "weather.Clear",     new[] { "Chams", "Ensoleillé", "Sunny" } },
            { "weather.Cloudy",    new[] { "Ghaym", "Nuageux", "Cloudy" } },
            { "weather.RainShower",new[] { "Mtar", "Averses", "Showers" } },
            { "weather.Chehili",   new[] { "Chehili", "Chehili (sirocco)", "Chehili (sirocco)" } },

            // Taxi job
            { "taxi.title",        new[] { "Taxi jaune", "Taxi jaune", "Taxi jaune" } },
            { "taxi.hint.start",   new[] { "Ekbes E bech tebda el khedma", "Appuie sur E pour commencer ton service", "Press E to start your shift" } },
            { "taxi.hint.end",     new[] { "E: tkammel el khedma", "E : finir le service", "E: end shift" } },
            { "taxi.cruising",     new[] { "Dour, lawej 3la client…", "Roule, cherche un client…", "Drive around, looking for a fare…" } },
            { "taxi.pickup",       new[] { "Client yestanna: {0}", "Un client attend : {0}", "A fare is waiting: {0}" } },
            { "taxi.ride",         new[] { "Ouselou l {0}", "Conduis-le à : {0}", "Take them to: {0}" } },
            { "taxi.stop",         new[] { "Wa9ef el karhba", "Arrête la voiture", "Stop the car" } },
            { "taxi.paid",         new[] { "Khalles {0} (pourboire {1})", "Payé {0} (pourboire {1})", "Paid {0} (tip {1})" } },
            { "taxi.ended",        new[] { "Kammelt: {0} courset, {1}", "Service fini : {0} courses, {1}", "Shift over: {0} rides, {1}" } },
            { "taxi.left",         new[] { "Kharjet mel taxi: el khedma wfet.", "Tu as quitté le taxi : service terminé.", "You left the taxi: shift over." } },
            { "taxi.lost",         new[] { "El client mrawa7: tawwelt barcha.", "Le client est parti : trop long.", "The fare gave up: you took too long." } },

            // Passengers (spoken: shown in Derja with a subtitle)
            { "pax.name",          new[] { "El client", "Le client", "Passenger" } },
            { "pax.hello",         new[] { "Ahla! L {0} 3aychek.", "Bonjour ! À {0}, s'il vous plaît.", "Hi! To {0}, please." } },
            { "pax.hurry",         new[] { "Fissa3 3aychek, 3andi rendez-vous!", "Vite s'il te plaît, j'ai un rendez-vous !", "Quick please, I have an appointment!" } },
            { "pax.chatty",        new[] { "Enti mouch mel 7ouma, s7i7? Mnin jit?", "Tu n'es pas du quartier, hein ? Tu viens d'où ?", "You're not from round here, are you? Where are you from?" } },
            { "pax.meter",         new[] { "El compteur ye5dem? Ma tensech!", "Le compteur tourne ? N'oublie pas !", "Is the meter running? Don't forget!" } },
            { "pax.tourist",       new[] { "Excuse me… Médina? Bab Bhar?", "Excusez-moi… Médina ? Bab Bhar ?", "Excuse me… Medina? Bab Bhar?" } },
            { "pax.thanks",        new[] { "Ya3tik essa7a!", "Merci, bonne continuation !", "Thanks, all the best!" } },
            { "pax.rough",         new[] { "Bchwaya, mouch rallye hedha!", "Doucement, ce n'est pas un rallye !", "Easy, this isn't a rally!" } },
            { "pax.late",          new[] { "Tawwelt ya khouya…", "Tu as pris ton temps, mon frère…", "You took your time, brother…" } },

            // Messages
            { "msg.khalti.name",   new[] { "Khalti", "Khalti (ma tante)", "Khalti (my aunt)" } },
            { "msg.khalti.welcome",new[] { "Ahla bik ya wlidi! Klit? Ija l dar ba3d el maghreb.", "Bienvenue mon fils ! Tu as mangé ? Passe à la maison après le maghrib.", "Welcome home, son! Have you eaten? Come by the house after maghrib." } },
            { "msg.uncle.name",    new[] { "3ammi Hédi", "Tonton Hédi", "Uncle Hédi" } },
            { "msg.uncle.taxi",    new[] { "El taxi msakker fi Bourguiba, el mfeta7 ta7t el tapis. Ma tkassarhech!", "Le taxi est garé sur Bourguiba, la clé est sous le tapis. Ne l'abîme pas !", "The taxi's parked on Bourguiba, key under the mat. Don't scratch it!" } },
        };

        static readonly string[][] Weekdays =
        {
            new[] { "El a7ad", "Dimanche", "Sunday" }, new[] { "Etnin", "Lundi", "Monday" },
            new[] { "Ethléth", "Mardi", "Tuesday" }, new[] { "Lerb3a", "Mercredi", "Wednesday" },
            new[] { "Le5mis", "Jeudi", "Thursday" }, new[] { "Ejjem3a", "Vendredi", "Friday" },
            new[] { "Essebt", "Samedi", "Saturday" },
        };

        public static IEnumerable<string> Keys => table.Keys;
        public static bool Has(string key) => table.ContainsKey(key);

        /// Text for a key in a language (falls back to French, then to the key itself).
        public static string Get(string key, Language language)
        {
            if (!table.TryGetValue(key, out var t)) return key;
            string s = t[(int)language];
            return string.IsNullOrEmpty(s) ? t[(int)Language.Fr] : s;
        }

        public static string Get(string key) => Get(key, Current);

        public static string Format(string key, params object[] args) => string.Format(CultureInfo.InvariantCulture, Get(key), args);

        /// A spoken line: the Derja original and the subtitle in the chosen language (null in Derja).
        public static (string spoken, string subtitle) Line(string key, params object[] args)
        {
            string spoken = string.Format(CultureInfo.InvariantCulture, Get(key, Language.Derja), args);
            string sub = Current == Language.Derja ? null : string.Format(CultureInfo.InvariantCulture, Get(key, Current), args);
            return (spoken, sub);
        }

        public static string Weekday(DayOfWeek day) => Weekdays[(int)day][(int)Current];

        /// "09:05" from fractional hours.
        public static string Clock(float hour)
        {
            int minutes = (int)Math.Floor(((hour % 24f) + 24f) % 24f * 60f);
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }
    }
}
