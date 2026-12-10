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
            { "phone.newmessage",  new[] { "Message jdid: {0} (P)", "Nouveau message : {0} (P)", "New message: {0} (P)" } },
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
            { "taxi.confirmend",   new[] { "Ekbes E marra o5ra bech tsakker el khedma", "Appuie encore sur E pour finir le service", "Press E again to end the shift" } },
            { "taxi.comeback",     new[] { "Erja3 lel taxi ({0}s), el client yestanna", "Remonte dans le taxi ({0} s), le client attend", "Get back in the taxi ({0}s), your fare is waiting" } },
            { "taxi.getin",        new[] { "F: erkeb taxi 3ammi Hédi", "F : monter dans le taxi de tonton Hédi", "F: get in Uncle Hédi's taxi" } },
            { "taxi.find",         new[] { "Taxi 3ammi Hédi: {0}", "Taxi de tonton Hédi : {0}", "Uncle Hédi's taxi: {0}" } },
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

            // Achievements
            { "phone.achievements",        new[] { "Najahet", "Succès", "Achievements" } },
            { "ach.unlocked",              new[] { "Najah jdid: {0}", "Succès débloqué : {0}", "Achievement: {0}" } },
            { "ach.locked",                new[] { "???", "???", "???" } },
            { "ach.first_try_taxi.name",   new[] { "Taxi mel louel", "Taxi du premier coup", "First-try taxi" } },
            { "ach.first_try_taxi.desc",   new[] { "Taxi wa9fet w 9bel mel marra el louela. Mo3jiza.", "Un taxi s'arrête et accepte du premier coup. Un miracle.", "A taxi stopped and said yes on the first try. A miracle." } },
            { "ach.taxi_lottery.name",     new[] { "Lotto taxi", "Loto taxi", "Taxi lottery" } },
            { "ach.taxi_lottery.desc",     new[] { "3achra taxiet 9alou lé.", "Dix taxis t'ont dit non.", "Ten taxis said no." } },
            { "ach.taxi_10.name",          new[] { "Taxiste mta3 el 7ouma", "Taxiste du quartier", "Neighbourhood cabbie" } },
            { "ach.taxi_10.desc",          new[] { "3achra courset fi taxi 3ammi Hédi.", "Dix courses dans le taxi de tonton Hédi.", "Ten fares in Uncle Hédi's taxi." } },
            { "ach.klit.name",             new[] { "Klit?", "Klit ?", "Klit?" } },
            { "ach.klit.desc",             new[] { "Khaltek kallmetek thleth marrat w enti 5ddem.", "Khalti a appelé trois fois pendant que tu travaillais.", "Khalti called three times while you were working." } },
            { "ach.le_pacha.name",         new[] { "El Pacha", "Le Pacha", "Le Pacha" } },
            { "ach.le_pacha.desc",         new[] { "L9it el 9attous el a7mer el machhour.", "Tu as trouvé le légendaire chat roux.", "You found the legendary orange cat." } },
            { "ach.le_pacha_7.name",       new[] { "Sa7eb el Pacha", "L'ami du Pacha", "The Pacha's friend" } },
            { "ach.le_pacha_7.desc",       new[] { "L9itou fi blayes el sab3a lkol.", "Trouvé dans ses sept repaires.", "Found him in all seven of his spots." } },
            { "ach.ahla_404.name",         new[] { "Ahla 404", "Ahla 404", "Ahla 404" } },
            { "ach.ahla_404.desc",         new[] { "Ktebt AHLA. Jat el bâchée.", "Tu as tapé AHLA. La bâchée est arrivée.", "You typed AHLA. The bâchée arrived." } },
            { "ach.postcards_5.name",      new[] { "Carte postale", "Carte postale", "Picture postcard" } },
            { "ach.postcards_5.desc",      new[] { "El 5 cartes postales, kol wa7da fi dhaw-ha.", "Les 5 cartes postales, chacune dans sa lumière.", "All five postcards, each in its own light." } },
            { "ach.one_day.name",          new[] { "Nhar fi Tounes", "Une journée à Tunis", "One day in Tunis" } },
            { "ach.one_day.desc",          new[] { "Mel 3ayta mta3 Khalti lel kharja.", "De l'appel de Khalti à la kharja du soir.", "From Khalti's call to the evening kharja." } },

            { "ach.harissa.name",          new[] { "Harissa power", "Harissa power", "Harissa power" } },
            { "ach.harissa.desc",          new[] { "Klit 7aja b'el harissa w 7assit biha.", "Tu as mangé quelque chose avec de la harissa, et tu l'as senti.", "You ate something with harissa, and felt it." } },
            { "ach.observer.name",         new[] { "Observateur professionnel", "Observateur professionnel", "Professional Observer" } },
            { "ach.observer.desc",         new[] { "3achra swaye3 9a3ed fil 9ahwa, wjahek lel chera3.", "Dix heures en terrasse, face à la rue.", "Ten hours at café tables, facing the street." } },
            { "ach.sociable.name",         new[] { "Wlid el 7ouma", "Enfant du quartier", "Neighbourhood Kid" } },
            { "ach.sociable.desc",         new[] { "7kit m3a 3achra nes fil chera3.", "Discuter avec dix personnes dans la rue.", "Chat with ten people in the street." } },
            { "ach.good_neighbour.name",   new[] { "Jar mla7", "Bon voisin", "Good Neighbour" } },
            { "ach.good_neighbour.desc",   new[] { "9dhit 9adhya lel kbar tlatha marrat.", "Faire les courses des anciens trois fois.", "Run three errands for the elders." } },

            // Food and cafés
            { "food.hint",                 new[] { "E: techri {0} ({1})   1/2: el menu", "E : prendre {0} ({1})   1/2 : la carte", "E: buy {0} ({1})   1/2: menu" } },
            { "food.hint1",                new[] { "E: techri {0} ({1})", "E : prendre {0} ({1})", "E: buy {0} ({1})" } },
            { "food.capucin",              new[] { "capucin", "un capucin", "a capucin" } },
            { "food.express",              new[] { "express", "un express", "an espresso" } },
            { "food.citronnade",           new[] { "citronnade", "une citronnade", "a citronnade" } },
            { "food.lablabi",              new[] { "lablabi", "un lablabi", "a lablabi" } },
            { "food.brik",                 new[] { "brik b'el 3dham", "une brik à l'œuf", "a brik à l'œuf" } },
            { "food.kaskrout",             new[] { "kaskrout", "un kaskrout", "a kaskrout" } },
            { "food.fricasse",             new[] { "fricassé", "un fricassé", "a fricassé" } },
            { "food.bambalouni",           new[] { "bambalouni", "un bambalouni", "a bambalouni" } },
            { "food.mechmoum",             new[] { "Ham, chemmou! Ri7tou tfadhi el 9alb.", "Tiens, sens-moi ça ! Ça remplit le cœur.", "Here, smell that! It fills the heart." } },
            { "food.bsa7a",                new[] { "Bsa77a w chfa!", "Bon appétit, à ta santé !", "Enjoy, and to your health!" } },
            { "food.seller",               new[] { "El 7anout", "Le vendeur", "The seller" } },
            { "food.seller.cafe",          new[] { "El garçon", "Le garçon", "The waiter" } },
            { "food.seller.flowers",       new[] { "Bayya3 el mechmoum", "Le vendeur de jasmin", "The jasmine seller" } },
            { "food.broke",                new[] { "Ma 3andekch flous kefya.", "Pas assez d'argent.", "Not enough money." } },
            { "food.harissa",              new[] { "HARISSA! Tjri kima el ri7.", "HARISSA ! Tu cours comme le vent.", "HARISSA! You run like the wind." } },
            { "food.sit.hint",             new[] { "Ta9ra el chera3...   E: o9ef", "Tu regardes la rue…   E : se lever", "Watching the street…   E: get up" } },
            { "food.observed",             new[] { "Observateur : {0}/10 swaye3", "Observateur : {0}/10 heures", "Observer: {0}/10 hours" } },

            // Saving
            { "phone.newgame",             new[] { "Partie jdida", "Nouvelle partie", "New game" } },
            { "phone.game",                new[] { "El partie", "Partie", "Game" } },
            { "game.save",                 new[] { "Sajjel taw", "Sauvegarder", "Save now" } },
            { "game.saved",                new[] { "Tsajlet ({0})", "Partie sauvegardée ({0})", "Game saved ({0})" } },
            { "game.lastsave",             new[] { "Ekher tasjil : {0}", "Dernière sauvegarde : {0}", "Last saved: {0}" } },
            { "game.never",                new[] { "7atta chay", "jamais", "never" } },
            { "game.autosave",             new[] { "El partie tetsajjel wa7adha.", "La partie se sauvegarde toute seule.", "The game saves by itself." } },
            { "game.new",                  new[] { "Partie jdida", "Nouvelle partie", "New game" } },
            { "game.newconfirm",           new[] { "Tfasa5 kol chay w tebda mel lowel?", "Tout effacer et recommencer ?", "Erase everything and start over?" } },
            { "game.yes",                  new[] { "Ey, nebda mel lowel", "Oui, recommencer", "Yes, start over" } },
            { "game.no",                   new[] { "Le", "Non", "No" } },

            // Title screen and pause menu
            { "menu.kicker",               new[] { "TUNIS · CENTRE-VILLE", "TUNIS · CENTRE-VILLE", "TUNIS · CENTRE-VILLE" } },
            { "menu.tagline",              new[] { "Ahla w sahla. El blad tostanna fik.", "Ahla w sahla. La ville t'attend.", "Ahla w sahla. The city's waiting for you." } },
            { "menu.continue",             new[] { "Kammel", "Continuer", "Continue" } },
            { "menu.start",                new[] { "Ebda", "Commencer", "Start" } },
            { "menu.settings",             new[] { "Réglages", "Réglages", "Settings" } },
            { "menu.controls",             new[] { "El touches", "Commandes", "Controls" } },
            { "menu.quit",                 new[] { "O5rej", "Quitter", "Quit" } },
            { "menu.pause",                new[] { "PAUSE", "PAUSE", "PAUSED" } },
            { "menu.pause.heading",        new[] { "Ostanna chwaya", "Petite pause", "Take a breather" } },
            { "menu.resume",               new[] { "Arja3 lel la3b", "Reprendre", "Resume" } },
            { "menu.saved",                new[] { "Tsajlet!", "Sauvegardé !", "Saved!" } },
            { "menu.totitle",              new[] { "Arja3 lel menu", "Menu principal", "Main menu" } },
            { "menu.quitconfirm",          new[] { "T7eb to5rej? El partie tetsajjel.", "Quitter ? La partie sera sauvegardée.", "Quit? Your game will be saved." } },
            { "menu.totitleconfirm",       new[] { "Tarja3 lel menu? El partie tetsajjel.", "Revenir au menu ? La partie sera sauvegardée.", "Back to the main menu? Your game will be saved." } },
            { "menu.volume",               new[] { "SOUT", "VOLUME", "VOLUME" } },
            { "menu.sensitivity",          new[] { "EL SOURIS", "SENSIBILITÉ SOURIS", "MOUSE SENSITIVITY" } },
            { "menu.fullscreen",           new[] { "ÉCRAN KAMEL", "PLEIN ÉCRAN", "FULLSCREEN" } },
            { "menu.languagecaps",         new[] { "LOUGHA", "LANGUE", "LANGUAGE" } },
            { "menu.yes",                  new[] { "Ey", "Oui", "Yes" } },
            { "menu.on",                   new[] { "Ey", "Oui", "On" } },
            { "menu.off",                  new[] { "Le", "Non", "Off" } },
            { "menu.today",                new[] { "EL YOUM", "AUJOURD'HUI", "TODAY" } },
            { "menu.time",                 new[] { "El wa9t", "Heure", "Time" } },
            { "menu.credits",              new[] { "Kharita © OpenStreetMap contributors · Chakhsiyet CC0 Quaternius · Police Inter (OFL)",
                                                   "Carte © les contributeurs d'OpenStreetMap · Personnages CC0 Quaternius · Police Inter (OFL)",
                                                   "Map data © OpenStreetMap contributors · Characters CC0 Quaternius · Inter typeface (OFL)" } },
            { "phone.menu",                new[] { "Menu", "Menu", "Menu" } },
            { "ctl.move",                  new[] { "Timchi", "Marcher", "Walk" } },
            { "ctl.look",                  new[] { "Tchouf", "Regarder", "Look around" } },
            { "ctl.sprint",                new[] { "Tjri", "Courir", "Run" } },
            { "ctl.jump",                  new[] { "No9ez", "Sauter", "Jump" } },
            { "ctl.interact",              new[] { "Tkallem, techri, testa3mel", "Parler, acheter, utiliser", "Talk, buy, use" } },
            { "ctl.vehicle",               new[] { "Erkeb / enzel mel karhba", "Monter / descendre", "Get in / out of a car" } },
            { "ctl.horn",                  new[] { "Klaxon", "Klaxon", "Horn" } },
            { "ctl.menu1",                 new[] { "El menu (ekla, khedma...)", "Choix (menu, carte…)", "Choose (menu items…)" } },
            { "ctl.phone",                 new[] { "Telifoun", "Téléphone", "Phone" } },
            { "ctl.map",                   new[] { "El 5arita", "Carte", "Map" } },
            { "ctl.photo",                 new[] { "Taswira", "Mode photo", "Photo mode" } },
            { "ctl.dance",                 new[] { "Ochta7", "Danser", "Dance" } },
            { "ctl.pause",                 new[] { "Pause", "Pause", "Pause" } },

            // Photo mode and postcards
            { "phone.photo",               new[] { "Taswira", "Photo", "Camera" } },
            { "photo.controls",            new[] { "ZQSD/WASD tet7arrek · Souris tchouf · Molette zoom · F filtre · Espace tsawwer · Échap tokhrej",
                                                   "ZQSD/WASD bouger · Souris regarder · Molette zoom · F filtre · Espace photo · Échap quitter",
                                                   "WASD move · Mouse look · Wheel zoom · F filter · Space shoot · Esc leave" } },
            { "photo.filter",              new[] { "Filtre : {0}", "Filtre : {0}", "Filter: {0}" } },
            { "photo.saved",               new[] { "Taswira tsajlet", "Photo enregistrée", "Photo saved" } },
            { "photo.filter.natural",      new[] { "Tabi3i", "Naturel", "Natural" } },
            { "photo.filter.golden",       new[] { "Dhheb", "Doré", "Golden" } },
            { "photo.filter.sepia",        new[] { "Sépia", "Sépia", "Sepia" } },
            { "photo.filter.sidibou",      new[] { "Sidi Bou", "Sidi Bou", "Sidi Bou" } },
            { "photo.filter.noir",         new[] { "K7el w abyedh", "Noir et blanc", "Black and white" } },
            { "postcard.found",            new[] { "Carte postale : {0} ({1}/5)", "Carte postale : {0} ({1}/5)", "Postcard: {0} ({1}/5)" } },
            { "postcard.clocktower_golden",new[] { "El Magana fil 8roub", "L'Horloge au coucher du soleil", "The Clock Tower at golden hour" } },
            { "postcard.cathedral_night",  new[] { "El Kathedra fil lil", "La Cathédrale la nuit", "The Cathedral at night" } },
            { "postcard.babbhar_day",      new[] { "Bab Bhar fil nhar", "Bab Bhar en plein jour", "Bab Bhar by day" } },
            { "postcard.theatre_golden",   new[] { "El Théâtre fil 8roub", "Le Théâtre au soleil couchant", "The Theatre at golden hour" } },
            { "postcard.market_morning",   new[] { "Souk el Marché Central sbe7", "Le Marché Central le matin", "Marché Central in the morning" } },

            // One day in Tunis
            { "story.call",                new[] { "7el telifounek (P)", "Ouvre ton téléphone (P)", "Open your phone (P)" } },
            { "story.fares",               new[] { "A3mel {0} courses lel 3amm Hédi ({1}/{0})", "Fais {0} courses pour oncle Hédi ({1}/{0})", "Do {0} fares for Uncle Hédi ({1}/{0})" } },
            { "story.postcard",            new[] { "Sawwer taswira fil 8roub (F2)", "Prends une photo à l'heure dorée (F2)", "Take a photo at golden hour (F2)" } },
            { "story.kharja",              new[] { "Okhrej lel kharja 3al Bourguiba (ba3d el 8roub, 3la sa9ik)", "Rejoins la kharja sur Bourguiba (après le coucher, à pied)", "Join the kharja on Bourguiba (after sunset, on foot)" } },
            { "story.stepdone",            new[] { "Mrigel!", "Parfait !", "Nice one!" } },
            { "msg.khalti.story",          new[] { "Sba7 el khir ya weldi! El 3amm Hédi y7eb ya5dem el taxi lyoum, w ba3d el 8roub nestannewk fil kharja 3al Bourguiba. Klit?",
                                                   "Bonjour mon fils ! Oncle Hédi veut que le taxi tourne aujourd'hui, et après le coucher du soleil on t'attend pour la kharja sur Bourguiba. Tu as mangé ?",
                                                   "Morning, son! Uncle Hédi wants the taxi working today, and after sunset we're waiting for you for the kharja on Bourguiba. Have you eaten?" } },
            { "msg.khalti.done",           new[] { "Ya 7anini, nhar mabrouk! Ghodwa ta3mel 9ahwa m3ana.", "Mon chéri, quelle belle journée ! Demain tu prends un café avec nous.", "My dear, what a lovely day! Tomorrow you'll have coffee with us." } },

            // Easter eggs
            { "egg.ahla",          new[] { "Bâchée 404, jdida (presque).", "Une 404 bâchée, comme neuve (presque).", "A 404 bâchée, good as new (almost)." } },
            { "egg.driver",        new[] { "Chauffeur taxi", "Chauffeur de taxi", "Taxi driver" } },
            { "egg.hail.hint",     new[] { "E: wa99ef el taxi", "E : héler le taxi", "E: hail the taxi" } },
            { "egg.hail.no1",      new[] { "Win? Lé, lé, mouch mechi l ghadi.", "Où ? Non, non, je ne vais pas par là.", "Where? No, no, not going that way." } },
            { "egg.hail.no2",      new[] { "Rani rawwa7, sa7bi.", "Je rentre chez moi, mon ami.", "I'm heading home, my friend." } },
            { "egg.hail.no3",      new[] { "Ghadi zham, ma nem7ich.", "Là-bas, c'est bouché, j'y vais pas.", "It's jammed over there, I'm not going." } },
            { "egg.hail.no4",      new[] { "Changement d'équipe, sme7li.", "Changement d'équipe, désolé.", "Shift change, sorry." } },
            { "egg.hail.yes",      new[] { "Erkeb! Win mechi?", "Monte ! Tu vas où ?", "Hop in! Where to?" } },
            { "egg.khalti.call",   new[] { "Alo? Klit? 3lech ma tjewebch?", "Allô ? Tu as mangé ? Pourquoi tu ne réponds pas ?", "Hello? Have you eaten? Why don't you answer?" } },
            { "egg.khalti.phone",  new[] { "Khalti (telifoun)", "Khalti (au téléphone)", "Khalti (on the phone)" } },
            { "egg.khalti.msg",    new[] { "Klit? Rani 7adhertlek couscous.", "Tu as mangé ? Je t'ai préparé un couscous.", "Have you eaten? I made you couscous." } },
            { "egg.pacha.hint",    new[] { "E: tmassa7 el Pacha", "E : caresser le Pacha", "E: pet Le Pacha" } },
            { "egg.pacha.name",    new[] { "El Pacha", "Le Pacha", "Le Pacha" } },
            { "egg.pacha.meow",    new[] { "Mnaw.", "Miaou.", "Meow." } },
            { "egg.pacha.found",   new[] { "L9it el Pacha ({0}/7)", "Le Pacha trouvé ({0}/7)", "Le Pacha found ({0}/7)" } },

            // Talking to people in the street
            { "talk.prompt",       new[] { "E: aslema", "E : dire bonjour", "E: say hello" } },
            { "talk.again",        new[] { "E: win fama 9ahwa 9rib?", "E : demander un café pas loin", "E: ask for a café nearby" } },
            { "talk.morning",      new[] { "Sba7 el khir! Nhar zin inchallah.", "Bonjour ! Belle journée, inchallah.", "Good morning! Have a good day, inchallah." } },
            { "talk.evening",      new[] { "Msa el khir. El kharja bdet, chouf ennes!", "Bonsoir. La sortie du soir commence, regarde ce monde !", "Good evening. The evening stroll has started, look at everyone!" } },
            { "talk.night",        new[] { "Mazelt sahran? Rawa7, el wa9t fet.", "Encore debout ? Rentre, il est tard.", "Still up? Head home, it's late." } },
            { "talk.friday",       new[] { "Jom3a mbarka!", "Bon vendredi !", "Blessed Friday!" } },
            { "talk.dir",          new[] { "{0}? Mouch b3id, {1} metre men hna. 7attitlek 3lama.", "{0} ? Pas loin, à {1} mètres d'ici. Je te l'ai marqué.", "{0}? Not far, {1} metres from here. I've marked it for you." } },
            { "talk.dir.none",     new[] { "Wallah ma na3ref, sme7li.", "Franchement, je ne sais pas, désolé.", "Honestly, I don't know, sorry." } },
            { "talk.dir.here",     new[] { "Hani wselt: {0}.", "Te voilà : {0}.", "You've arrived: {0}." } },
            { "react.hi.0",        new[] { "Aslema!", "Salut !", "Hi there!" } },
            { "react.hi.1",        new[] { "Labes?", "Ça va ?", "All good?" } },
            { "react.hi.2",        new[] { "Ahla bik!", "Bienvenue !", "Welcome!" } },
            { "errand.ask",        new[] { "Ya wlidi, tnajjem tjibli {0} men {1}? Rjliya t3abni.", "Mon enfant, tu peux m'apporter {0} de chez {1} ? Mes jambes sont fatiguées.", "Dear, could you fetch me {0} from {1}? My legs are tired." } },
            { "errand.accept",     new[] { "E: ey, nemchi njiblek", "E : d'accord, j'y vais", "E: sure, I'll go" } },
            { "errand.go",         new[] { "Jib {0} men {1}. Mestannik hna.", "Rapporte {0} de chez {1}. On t'attend ici.", "Fetch {0} from {1}. They're waiting for you." } },
            { "errand.got",        new[] { "Chrit {0}. Arja3 bih.", "Tu as {0}. Rapporte-le.", "You've got {0}. Take it back." } },
            { "errand.give",       new[] { "E: a3tih el kouffa", "E : donner le panier", "E: hand over the bag" } },
            { "errand.thanks",     new[] { "Rabbi ykhallik ya wlidi, ya7fdhek!", "Que Dieu te garde, mon enfant !", "Bless you, dear, thank you!" } },
            { "errand.rep",        new[] { "+1 sem3a fil 7ouma", "+1 réputation dans le quartier", "+1 neighbourhood reputation" } },
            { "errand.gone",       new[] { "Fet el wa9t, rawa7 l'darou.", "Trop tard, la personne est rentrée.", "Too late, they went home." } },
            { "errand.item.bread", new[] { "khobza", "du pain", "some bread" } },
            { "errand.item.milk",  new[] { "7lib", "du lait", "some milk" } },
            { "errand.item.sugar", new[] { "sokkor", "du sucre", "some sugar" } },
            { "errand.item.mint",  new[] { "na3na3", "de la menthe", "some mint" } },
            { "errand.item.jasmine", new[] { "mechmoum", "un bouquet de jasmin", "a jasmine posy" } },
            { "errand.item.tomatoes", new[] { "tmatem", "des tomates", "some tomatoes" } },
            { "who.default",       new[] { "Wa7ed mel 7ouma", "Un passant", "A passer-by" } },
            { "who.CafeRegular",   new[] { "Habitué mta3 el 9ahwa", "Un habitué", "A café regular" } },
            { "who.Commuter",      new[] { "Mouwadhef", "Un employé", "A commuter" } },
            { "who.Shopper",       new[] { "Jar", "Un voisin", "A neighbour" } },
            { "who.Tourist",       new[] { "Touriste", "Un touriste", "A tourist" } },
            { "who.Student",       new[] { "Taleb", "Un étudiant", "A student" } },
            { "who.Grandmother",   new[] { "Chibani", "Un ancien", "An elder" } },
            { "talk.CafeRegular.0", new[] { "Ija o93ed, el 9ahwa hna a7sen 9ahwa fil blad.", "Assieds-toi, le café ici est le meilleur du pays.", "Sit down, the coffee here is the best in the country." } },
            { "talk.CafeRegular.1", new[] { "Chkoun rbe7 el match el bera7? Ma 7abbitch nchouf.", "Qui a gagné le match hier ? Je n'ai pas osé regarder.", "Who won the match last night? I couldn't bear to watch." } },
            { "talk.CafeRegular.2", new[] { "Express wala capucin? Hedhi mas2la kbira.", "Express ou capucin ? Grande question.", "Espresso or capucin? That's a big question." } },
            { "talk.CafeRegular.3", new[] { "Na3ref kol wa7ed fil chera3 hedha, men tletin sna.", "Je connais tout le monde dans cette rue, depuis trente ans.", "I've known everyone on this street for thirty years." } },
            { "talk.CafeRegular.4", new[] { "El garçon hedha yjib el kas 9bal ma tetlbou.", "Ce serveur apporte ton verre avant que tu commandes.", "This waiter brings your drink before you even order." } },
            { "talk.CafeRegular.5", new[] { "Chabeb lyoum dima 3al telifoun. 7na kona net7adthou!", "Les jeunes sont toujours sur leur téléphone. Nous, on parlait !", "Young people are always on their phones. We used to talk!" } },
            { "talk.Commuter.0",   new[] { "Sme7li, mazroub, el métro ma yestannech.", "Pardon, je suis pressé, le métro n'attend pas.", "Sorry, I'm in a rush, the metro won't wait." } },
            { "talk.Commuter.1",   new[] { "Embouteillage men Bab Saadoun lel hna. Kif kol nhar.", "Des bouchons de Bab Saadoun jusqu'ici. Comme tous les jours.", "Traffic all the way from Bab Saadoun. Like every day." } },
            { "talk.Commuter.2",   new[] { "El chef 7ab el rapport lyoum. Lyoum!", "Le chef veut le rapport aujourd'hui. Aujourd'hui !", "The boss wants the report today. Today!" } },
            { "talk.Commuter.3",   new[] { "Ken l9it taxi fadhi, 9olli.", "Si tu trouves un taxi libre, dis-le-moi.", "If you find a free taxi, let me know." } },
            { "talk.Commuter.4",   new[] { "Aslema, aslema. Nchoufek ba3d, inchallah.", "Salut, salut. À plus tard, inchallah.", "Hi, hi. See you later, inchallah." } },
            { "talk.Commuter.5",   new[] { "Ya rabbi el weekend! Nemchi lel ba7r.", "Vivement le week-end ! J'irai à la plage.", "Can't wait for the weekend! I'm off to the beach." } },
            { "talk.Shopper.0",    new[] { "El tmatem ghalet barcha lyoum fil marché.", "Les tomates sont très chères au marché aujourd'hui.", "Tomatoes are really expensive at the market today." } },
            { "talk.Shopper.1",    new[] { "Mchit lel marché central, l9it 7out fresh.", "Je suis passé au Marché Central, le poisson était frais.", "I went to the Marché Central, the fish was fresh." } },
            { "talk.Shopper.2",    new[] { "Klit? Ija lel dar, fama couscous.", "Tu as mangé ? Passe à la maison, il y a du couscous.", "Have you eaten? Come by the house, there's couscous." } },
            { "talk.Shopper.3",    new[] { "Hedha b9adech? Lé, ghali, na3tik ness.", "Ça coûte combien ? Non, trop cher, je t'en donne la moitié.", "How much is this? No, too much, I'll give you half." } },
            { "talk.Shopper.4",    new[] { "El 7out yetchra s-sbe7. Ba3d, ma tal9a chay.", "Le poisson s'achète le matin. Après, il ne reste rien.", "You buy fish in the morning. Later there's nothing left." } },
            { "talk.Shopper.5",    new[] { "El 9ofaf t9al! Ama el khodhra fresh.", "Ces paniers sont lourds ! Mais les légumes sont frais.", "These baskets are heavy! But the vegetables are fresh." } },
            { "talk.Tourist.0",    new[] { "Aslema! ... C'est bien comme ça qu'on dit ?", "Aslema ! ... C'est bien comme ça qu'on dit ?", "Aslema! ... Is that how you say it?" } },
            { "talk.Tourist.1",    new[] { "Excusez-moi, la médina, c'est par là ?", "Excusez-moi, la médina, c'est par là ?", "Excuse me, is the medina this way?" } },
            { "talk.Tourist.2",    new[] { "Chokran! Les gens sont tellement accueillants ici.", "Chokran ! Les gens sont tellement accueillants ici.", "Chokran! People are so welcoming here." } },
            { "talk.Tourist.3",    new[] { "J'ai goûté le fricassé. Je crois que je vais rester.", "J'ai goûté le fricassé. Je crois que je vais rester.", "I tried a fricassé. I think I'm staying." } },
            { "talk.Tourist.4",    new[] { "L'avenue avec l'horloge, c'est Bourguiba ?", "L'avenue avec l'horloge, c'est Bourguiba ?", "The avenue with the clock, is that Bourguiba?" } },
            { "talk.Tourist.5",    new[] { "Je cherche une carte postale de la Porte de France.", "Je cherche une carte postale de la Porte de France.", "I'm looking for a postcard of the Porte de France." } },
            { "talk.Student.0",    new[] { "3andi examen ghodwa w ana hna. Normal.", "J'ai un examen demain et je suis là. Normal.", "I have an exam tomorrow and here I am. Normal." } },
            { "talk.Student.1",    new[] { "Ta3ref win fama wifi behi? El fac ma fihech.", "Tu sais où trouver un bon wifi ? À la fac, il n'y en a pas.", "Know where there's good wifi? There's none at uni." } },
            { "talk.Student.2",    new[] { "Mechin l Sidi Bou Said el weekend, tji m3ana?", "On va à Sidi Bou Saïd ce week-end, tu viens ?", "We're going to Sidi Bou Said this weekend, coming?" } },
            { "talk.Student.3",    new[] { "Kaskrout b tletha dinar, ahla 7aja fil dinya.", "Un casse-croûte à trois dinars, le meilleur truc au monde.", "A three-dinar kaskrout, the best thing in the world." } },
            { "talk.Student.4",    new[] { "El prof 9al ma tjiwch m3a9tin. W howa jé m3a9et!", "Le prof a dit de ne pas être en retard. Et lui est arrivé en retard !", "The prof said don't be late. Then he showed up late!" } },
            { "talk.Student.5",    new[] { "Taxi? Ghali 3liya. Ena nemchi 3la sa9iya.", "Le taxi ? Trop cher pour moi. Je marche.", "A taxi? Too expensive for me. I walk." } },
            { "talk.Grandmother.0", new[] { "Ya wildi, Tunis tbadlet barcha. Ama ma zelet tezzi.", "Mon enfant, Tunis a beaucoup changé. Mais elle reste belle.", "My child, Tunis has changed so much. But it's still beautiful." } },
            { "talk.Grandmother.1", new[] { "Rabbi yfar7ek w ystrek.", "Que Dieu te rende heureux et te protège.", "May God make you happy and keep you safe." } },
            { "talk.Grandmother.2", new[] { "Fi wa9ti, el tram kén yet3adda men hna.", "De mon temps, le tram passait par ici.", "In my day, the tram ran through here." } },
            { "talk.Grandmother.3", new[] { "Sallem 3la ommek.", "Salue ta mère pour moi.", "Say hello to your mother for me." } },
            { "talk.Grandmother.4", new[] { "Rod belek mel chams, 7amia lyoum.", "Fais attention au soleil, il tape fort aujourd'hui.", "Mind the sun, it's strong today." } },
            { "talk.Grandmother.5", new[] { "Tzawwejt? Ya wildi, el wa9t yjri!", "Tu es marié ? Mon enfant, le temps passe vite !", "Are you married? My child, time flies!" } },

            // Street events
            { "evt.louage.caller",  new[] { "Kerreya mta3 louage", "Rabatteur de louage", "Louage caller" } },
            { "evt.louage.call1",   new[] { "Sousse! Sousse! Wa7ed!", "Sousse ! Sousse ! Plus qu'une place !", "Sousse! Sousse! One seat left!" } },
            { "evt.louage.call2",   new[] { "Nabeul, Hammamet! Yalla, yalla!", "Nabeul, Hammamet ! On part, on part !", "Nabeul, Hammamet! Leaving now!" } },
            { "evt.louage.call3",   new[] { "Sfax direct! Ba9et blassa!", "Sfax direct ! Il reste une place !", "Sfax, non-stop! One seat left!" } },
            { "evt.zaffa.toast",    new[] { "Zaffa! 3ers t3addi fi chera3.", "Une zaffa ! Un cortège de mariage passe.", "A zaffa! A wedding convoy is passing." } },
            { "evt.zaffa.speaker",  new[] { "El 3ers", "Le cortège", "The wedding" } },
            { "evt.zaffa.honk",     new[] { "Pip pip piiiip! Youyouyouyou!", "Tut tut tuuuut ! (youyous)", "Beep beep beeeep! (ululations)" } },
            { "evt.tourist.speaker",new[] { "Touristet", "Les touristes", "The tourists" } },
            { "evt.tourist.ask",    new[] { "Excuse me… Médina? Bab Bhar?", "Excusez-moi… la Médina ? Bab Bhar ?", "Excuse me… the Medina? Bab Bhar?" } },
            { "evt.tourist.hint",   new[] { "E: 3awen el touristet", "E : aider les touristes", "E: help the tourists" } },
            { "evt.tourist.you",    new[] { "Enti", "Toi", "You" } },
            { "evt.tourist.answer", new[] { "Toul toul, Bab Bhar 9oddemkom, w ba3dha el souk!", "Tout droit, Bab Bhar est juste devant, et après c'est le souk !", "Straight on, Bab Bhar is right ahead, then the souk!" } },
            { "evt.tourist.thanks", new[] { "Merci! Shukran!", "Merci ! Choukran !", "Thank you! Shukran!" } },
            { "evt.tourist.rep",    new[] { "+1 sem3a fil 7ouma", "+1 réputation dans le quartier", "+1 neighbourhood reputation" } },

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
