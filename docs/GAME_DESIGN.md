# Ahla Tunis: game design

A cozy, **non-violent** life-sim set in real Tunis (centre-ville and the eastern Medina). You play a young Tunisian coming home after years abroad. Family and friends keep handing you odd jobs, and through those jobs you rediscover the city. The city runs on a clock: cafés open at dawn, the midday heat empties the streets, the evening *kharja* fills Avenue Bourguiba, and the calendar brings Fridays, Ramadan nights and festivals.

**Target:** a 20–30 minute vertical slice called *"One day in Tunis"*, from dawn to night.

## Pillars: what Tunis is about
Every feature must serve at least one pillar.

| # | Pillar | Shows up as |
|---|---|---|
| 1 | **Two cities, 30 seconds apart** | The French-era Ville Nouvelle (Art Nouveau and Art Deco, ficus-shaded Bourguiba) against the UNESCO Medina (souks, studded blue doors). Bab el Bhar is the threshold. |
| 2 | **Café culture and the kharja** | Chairs facing the street, capucin and express, chkobba, shisha, people-watching on the evening promenade. |
| 3 | **Street food** | Brik à l'œuf, lablabi, fricassé, kaskrout, bambalouni, harissa on everything. |
| 4 | **Warm chaos** | Taxis jaunes, louage callers, Peugeot 103 mopeds, honking choruses, double parking. |
| 5 | **Light and colour** | White and blue, ficus shade, golden hour, starling murmurations at dusk, jasmine (*mechmoum*) in summer. |
| 6 | **Hospitality and family** | "Ahla w sahla", the aunt asking "klit?", everyone knows someone. |
| 7 | **Rhythm** | The adhan, Fridays, Ramadan nights, summer *zmagria* (the diaspora coming home), festivals (the JCC film festival in December). |

## Guardrails
- **No violence and no politics.** The Combat module has been removed. Satire stays gentle and everyday.
- **No real brands, companies or clubs.** Use fictional names and signage. Football clubs are shown by colour only (red-yellow, red-white) with no crests.
- **Religion is respected.** The adhan is ambience only. It is never the punchline of a joke and never a gameplay trigger.
- **Language:** dialogue and barks in Tunisian Derja, with FR and EN subtitles.
- **Assets:** CC0 or licensed only, logged in the licence list (`Assets/ThirdParty/LICENSES.md`).

## The protagonist and cast
- **Protagonist:** the existing original character (olive bomber jacket), back from abroad. Their name is not chosen yet.
  - The phone is the UI hub: map, jobs, messages, photo mode, achievements.
- **Khalti (the aunt):** errands, food, phone calls at the worst moments.
- **The cousin who runs the café:** the café job and the chkobba crowd.
- **The taxi-driver uncle:** taxi jaune shifts.
- **The chkobba grandmaster:** has a weakness for a kaskrout.
- **Street regulars:** a bambalouni seller, a jasmine seller, a shoe-shiner, a kiosk owner.
- **A lost tourist couple:** they keep turning up and ask for directions.

## Core loop: odd jobs
1. **Taxi jaune shift.** Fares, chatty passengers, arguments over the meter, a shortcut bonus.
2. **Mobylette delivery.** Lablabi and fricassé in the lunch rush through the Medina alleys.
3. **Khalti's errands.** A shopping list at Marché Central and a haggling mini-game in the souk.
4. **Tourist guide.** Lead the tourists to landmarks and answer short facts quizzes.
5. **Postcard hunt.** Photo-mode collectibles that need the right place *and* time.
6. **Café life.** The chkobba mini-game and ordering a capucin. Sitting at the café passes time.

**Taxi jaune, as built** (`Assets/Scripts/Game/Jobs`):
- Uncle Hédi's taxi is parked at the kerb on Avenue Bourguiba next to the spawn (`GameplaySetup`). Get in (Vehicle key), press **E** to start the shift, **E** again to end it; leaving the taxi ends it too.
- `TaxiShiftLogic` (pure, tested) offers a fare after a few seconds of cruising: a pickup 120–450 m away and a destination 300–1100 m further, named after the nearest POI or the street. A yellow beam and a waving passenger mark the pickup; a green beam marks the destination. Stop within 9 m (< 1.5 m/s) to pick up or drop off.
- Pay = the meter (`Prices.TaxiFare`: 0.900 DT + 0.650 DT/km, rounded up to 100 millimes) plus a tip: 15 % on time and smooth (20 % for someone in a hurry), nothing when late or after more than two bumps; tourists round up to the dinar. A tipped ride earns +1 reputation. A fare waiting 4 minutes gives up.
- Passengers speak Derja with a subtitle: hello, then a mood line (in a hurry, chatty, "is the meter on?", lost tourist), "easy, this isn't a rally!" on bumps, thanks or "you took your time…".
- Not yet: arguments over the meter, the shortcut bonus, the taxi lottery, real passenger models.

**HUD and phone** (`Tunisia.UI.GameHud`, UI Toolkit built in code, `Assets/UI/AhlaPanelSettings.asset`): clock with weekday and weather, wallet with the last change, the job panel, subtitles and notices; the phone (**P** / gamepad Start) has Jobs, Messages (Khalti and Uncle Hédi write on arrival) and Language (Derja / Français / English). All text comes from `Tunisia.Core.Loc`; Derja is written in the Latin chat alphabet (3 = ع, 7 = ح, 9 = ق, 5 = خ) until an Arabic-capable font is added. Everything reaches the HUD through EventBus events (`JobHudChanged`, `SubtitleShown`, `ToastShown`, `PhoneMessage`, `JobStatsChanged`).

**Progression:**
- Neighbourhood reputation ("wled el houma") instead of a wanted level.
- Dinars, used to buy unlocks (chechia, Friday jebba, a jersey in club colours).

## The simulation (main focus)
- **WorldClock**
  - Phases: Dawn, Morning, Midday lull, Afternoon, Maghrib, Evening kharja, Night.
  - It also tracks the weekday, the season, and Ramadan and festival flags.
  - Every system listens to it through the `EventBus`.
- **POIs:** cafés, kiosks, Marché Central, the theatre, Bab Bhar, souks. They come from OSM tags plus hand-authored places, and each has opening hours and slots.
- **NPC personas with daily plans.** Crowd density follows an hourly curve: the morning rush, the summer midday lull, the kharja peak, Friday noon in the Medina.
- **Traffic** on a lane graph built from OSM roads, with traffic lights, taxis, louages, buses, mopeds and the Peugeot 404 bâchée.
- **Weather:** mostly sun, rain showers with instant flooding, and the summer chehili (sirocco) dust haze.

## Events
- **Daily:** cafés open at dawn, adhan ambience, the midday lull, starlings at maghrib, the evening kharja, late-night shisha.
- **Weekly:** Friday in the Medina; Sunday family strolls on Bourguiba.
- **Calendar:**
  - Ramadan nights: iftar hush, then life; zlabia and mkharek; Medina Festival concerts.
  - JCC: a red carpet at the Théâtre Municipal.
  - Derby night: fan convoys in club colours.
  - Summer: jasmine sellers and zmagri cars.
- **Random:**
  - a wedding *zaffa* convoy with darbouka,
  - a cat stealing a fish at the market,
  - a honk chorus behind a double-parked car,
  - a lost tourist asking for directions,
  - a kids' football match,
  - a rain flash-flood,
  - a louage caller shouting "Sousse! Sousse! wa7ed!".

**Built so far** (`Assets/Scripts/Game/Events`, `EventDirector` on the `Jobs` object): every half game hour there's a 60 % chance to start one event around the player, picked by weight from those allowed in the current phase and weekday and past their cooldown (`StreetEvents`, pure and tested). One event runs at a time; the director shows its prompt and forwards Interact to it.
- **Louage caller** (morning to afternoon): a white louage at the kerb 25–70 m away; its caller shouts "Sousse! Sousse! Wa7ed!" (and Nabeul, Sfax…) when you pass.
- **Wedding zaffa** (maghrib and kharja, Thursday to Sunday, twice as likely in summer): five cars led by a ribboned car, sharing the lane graph with traffic (`TrafficManager.SpawnPinned`). Followers take the leader's turns (`TrafficCar.route`) and the convoy honks and ululates near you.
- **Lost tourists** (day and maghrib): two sun-hatted tourists on the pavement ask for the Medina. Help them (E) for +1 reputation.
- Not yet: the daily and weekly rhythm events, the calendar packs, and the other random events.

## Easter eggs (phone "achievements" tab)
1. **Taxi lottery.** Most taxis refuse your destination. Achievement: "First-try taxi".
2. **The Eid sheep** on a balcony, or in the lift, to return to its owner.
3. **"Professional Observer".** 10 in-game hours on café chairs facing the street.
4. **The paperwork quest.** "One more photocopy and a *timbre fiscal*." Reward: "Bureaucratic Black Belt".
5. **Starlings vs. your freshly washed car** under the ficus trees at dusk.
6. **Harissa power-up.** 30 s of turbo sprint, with sweat and a red screen tint.
7. **Khalti calls at the worst moment:** "Klit?"
8. **"Le Pacha".** A legendary orange cat hidden in 7 rotating spots.
9. **The chkobba grandmaster** only loses if you bring him a kaskrout first.
10. **Brik à l'œuf mini-game.** Don't drip the yolk on your shirt.
11. **The football on the balcony.** The grandmother throws it back… or keeps it.
12. **Cheat code `AHLA`** spawns a Peugeot 404 bâchée.
13. **"Radio Harissa FM".** A fictional car radio with parody ads.

**Built so far** (`Assets/Scripts/Game/EasterEggs`, on the `EasterEggs` object; unlocks are saved as `ach.<id>` collectibles and listed in the phone's Achievements app, `AchievementDefs`):
- **Taxi lottery** (`TaxiLottery`): on foot near a passing taxi jaune, press E to hail it. It keeps driving, and the driver refuses 88 % of the time with one of four excuses. "First-try taxi" needs a yes on your very first hail; "Taxi lottery" comes after ten refusals.
- **Khalti calls** (`KhaltiCalls`): between 08:00 and 22:00, at most every 2.5 game hours, always at a bad moment (mid-fare or in the rain), sometimes otherwise. Three calls mid-fare unlock "Klit?".
- **Le Pacha** (`LePacha`): the orange cat naps in a different one of seven spots each day (the market, theatre, church, gate, clock tower, a café and a hotel nearest the centre, snapped to the pavement). Pet him with E. Finding all seven spots unlocks "The Pacha's friend".
- **Cheat code AHLA** (`CheatCodes`): spawns a pale-blue Peugeot 404 bâchée you can drive (slowly).
- **Neighbourhood cabbie:** ten fares in Uncle Hédi's taxi.
- **Harissa power** (`FoodStalls`): any dish with harissa (lablabi, brik, kaskrout, fricassé) gives 30 s of +35 % running speed with a red flush on screen, easing off over the last 5 s.
- **Professional Observer** (`FoodStalls`): a café drink comes with a terrace seat facing the street. Ten in-game hours seated, across any number of visits, unlock it.

## Street food and cafés
**Built** (`FoodStalls` on the `Jobs` object; menus, prices and rules in `StreetFood`, `Assets/Scripts/Game/Food`).
- **Where:** every open café, restaurant or food counter, the Marché Central and the jasmine kiosks in the POI registry. Within 4.5 m, a prompt shows the item and its price. E buys; 1 and 2 go through the menu.
- **Menus** (prices from `Prices`):
  - cafés: capucin, express, citronnade;
  - food counters: lablabi, brik à l'œuf, kaskrout, fricassé;
  - the market: bambalouni, fricassé;
  - the kiosks: mechmoum (a jasmine posy).
- **A café drink seats you:** a terrace chair and table facing the street, the clock at ×8, and a running total towards Professional Observer. E, Space or moving gets you up.
- **The seller answers in Derja** ("Bsa77a w chfa!"), subtitled. Without enough money, a notice says so and nothing is sold.
- Wallet changes mark the save dirty, so purchases are kept.

## One day in Tunis (the vertical slice)
**Built** (`Assets/Scripts/Game/Story`, `DayStory` on the `Jobs` object; the logic is in `DayStoryLogic`, pure and tested). The current objective shows under the clock:
1. **Khalti's call.** Her morning message: the uncle wants the taxi working, and the family expects you at the kharja. Opening the phone (P) answers it.
2. **Two fares** in Uncle Hédi's taxi, counted from the call.
3. **A photo at golden hour** (the last 1.5 h before sunset), in photo mode.
4. **The kharja.** After sunset, on foot, within 160 m of the Clock Tower on Bourguiba.

Finishing unlocks "One day in Tunis", and Khalti sends a last message. The step is kept in the save counters (`story_step`, `story_fares0`).

## Photo mode and postcards
**Built** (`Assets/Scripts/Game/Photo`). Open it with F2 or the phone's Photo app. Time stops, the HUD and the IMGUI map button go away, and a free camera floats within 25 m of the player.
- **Controls:** WASD/ZQSD and the mouse (or both sticks); the wheel or triggers zoom; F or Y cycles five filters (natural, golden, sepia, Sidi Bou blue, black and white, as a URP Volume); Space or A shoots; Esc or B leaves.
- **Photos** are saved as PNGs in `Photos/` under `Application.persistentDataPath`.
- **Postcards** (`Postcards`): a landmark framed near the centre of the shot (4 m to about 120 m away) in its own light becomes a postcard:
  - the Clock Tower at golden hour,
  - the Cathedral at night,
  - Bab Bhar by day,
  - the Théâtre at golden hour,
  - Marché Central in the morning.
- Collecting all five unlocks "Picture postcard".

## Saving
**Built** (`SaveDirector` on the `Save` object; `SaveSystem` and `GameState` in `Assets/Scripts/Game/Save`). There is one slot: `ahla_tunis_save.json` in `Application.persistentDataPath`.
- **Load.** The save loads before any other system starts (execution order -450, just after the clock). Every system's `Start` therefore already sees the loaded wallet, counters and time.
- **What it restores:**
  - the clock, wallet, reputation and collectibles (achievements, postcards, Le Pacha's spots),
  - job progress and the counters (including the story step),
  - the language,
  - where the player and the uncle's taxi were left. A player saved inside a car is put back on the pavement beside it.
- **When it saves:**
  - after a fare, an achievement, a story step, a new day or a language change, at most once every 5 seconds;
  - every 3 minutes regardless;
  - when the game is paused, loses focus or quits.
  Each write goes to a temporary file first, so a crash never leaves a half-written save.
- **Phone, Partie app:** shows the last save time and has *Save now* and *New game*. New game asks for confirmation, wipes the slot and reloads the scene.
- **Returning players** don't get the welcome texts again.
- **Version handling:** version 1 saves (before the player position was stored) still load and start at the spawn. A broken file, or one from a newer build, starts a fresh game without touching the file.

## Menus, HUD and phone

- **Look.** Night-blue glass panels over the city, jasmine-white text, taxi yellow and Sidi Bou Said blue as accents. Type is Inter (SIL OFL, licence in `Assets/UI/Fonts`). All colours and sizes live in `Assets/UI/Ahla.uss`; the code (`GameHud`, `GameMenu`) only adds classes.
- **Title screen.** A slow crane shot over Avenue Bourguiba behind the menu: Continue (when there is a save) or Start, New game (asks first), Settings, Controls, Quit, and the language chips. The title never writes a save.
- **Pause menu (Esc, or the phone's Menu app).** It stops time and sound and offers Resume, Save, Settings, Controls, Main menu and Quit; the last two save first and ask first. A card shows the time, day and wallet.
- **Settings.** Language, volume, mouse sensitivity and fullscreen, kept in PlayerPrefs (the language also goes in the save).
- **HUD.** Clock card with the story's objective, wallet card with the last change, job card, subtitles with the speaker in yellow, notices as pills, and prompts with their key drawn as a keycap ("E: hail the taxi").
- **Phone (P / gamepad Start).** A dusk wallpaper over Sidi Bou Said, a big clock, the wallet, and app icons: Jobs, Messages (with an unread badge), Achievements, Camera, Language and Menu.
- **Camera under the trees.** The city build records every ficus canopy; the third-person camera stays under the leaves instead of inside them.
- **Escape** closes whatever is open first (the phone, the map, photo mode) and only then opens the pause menu.

## Sound
**Built so far** (`Assets/Scripts/Audio`, `AudioDirector` on the `Audio` object): every sound is generated in code at start-up by `ProceduralAudio`, so there are no third-party recordings to license yet. Gameplay code never touches audio: it publishes a `SoundCue` (Core) and the director plays it, in 2D or on a pool of eight 3D voices.
- **City bed:** low traffic rumble, looping, whose loudness follows the day (`AudioDirector.BedLevel`): quiet before dawn, morning rush, the midday lull, the evening rush, the kharja, then night.
- **Rain** fades in while it pours (`WeatherChanged`).
- **Cars:** each driveable car has an engine note whose pitch follows speed. H (gamepad left shoulder) honks. Traffic keeps rolling through tight gaps; a driver approaching the player honks now and then. The taxi you hail gives a short toot as it passes.
- **Wedding zaffa:** double-toot horns from the convoy and a maqsum darbouka from the second car.
- **Le Pacha** meows when petted. Coins sound when you are paid, the phone buzzes with each message, and a chime plays for an achievement.
- **The adhan** is never synthesised. `AudioDirector.adhan` is reserved for a licensed recording, to be played as distant ambience at prayer times (not wired yet).
- Not yet: area zones (souk calls, the copper souk), mixer snapshots, the café malouf radio, starlings, and swapping in CC0 field recordings.

## Milestones
**Order:** M0 → (M1 + M2 time of day) → NPC sim, traffic, taxi job, phone → events and easter eggs → audio → polish.

| Milestone | Scope |
|---|---|
| **M0 Foundations** | Skills, CLAUDE.md, scene hygiene, modules, combat removed, Input System. |
| **M1 Simulation core** | WorldClock, POI registry, pedestrian NavMesh, NPC personas, traffic lane graph, economy, weather, saves. |
| **M2 Graphics** | Time-of-day lighting, night emissives and pooled lights, facade richness and decals, covered souks, starlings and pigeons, GI evaluation, a 60 fps budget. |
| **M3 Characters** | The cast, NPC outfit variants, Derja / FR / EN dialogue tables. |
| **M4 Gameplay** | Activities (state machines), progression, the UI Toolkit HUD and phone, a minimap. |
| **M5 Events** | Daily, weekly and calendar events, and the random-event director. |
| **M6 Easter eggs** | The list above. |
| **M7 Audio** | Audio zones, mixer snapshots by area and phase, CC0 or licensed sources. |
| **M8 Polish** | The "One day in Tunis" slice, a Timeline trailer, photo mode, playtests. |
