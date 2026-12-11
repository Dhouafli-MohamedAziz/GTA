using Tunisia.Core;
using Tunisia.Player;
using Tunisia.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tunisia.Game
{
    /// Loads the save when the game starts and keeps it up to date: after anything worth keeping
    /// (a fare, an achievement, a story step, a new day, a language change) at most every few
    /// seconds, every few minutes regardless, and when the game is paused or closed. The phone can
    /// also save on demand or start a new game.
    [DefaultExecutionOrder(-450)]   // after WorldClock's Awake, before everyone else's Start
    public sealed class SaveDirector : MonoBehaviour
    {
        public float minGapSeconds = 5f;
        public float periodicMinutes = 3f;

        SaveData pending;
        ThirdPersonPlayer player;
        GTADriveableCar taxi;
        bool dirty, ready, wiping;
        float lastSave, periodic;

        void Awake()
        {
            // Game state first, so every system's Start already sees the loaded wallet, counters and time.
            pending = SaveSystem.Read();
            GameFlow.SaveExists = pending != null;
            if (pending != null) SaveSystem.Apply(pending);
        }

        void OnEnable()
        {
            EventBus.Subscribe<JobStatsChanged>(MarkJob);
            EventBus.Subscribe<AchievementUnlocked>(MarkAchievement);
            EventBus.Subscribe<StoryObjective>(MarkStory);
            EventBus.Subscribe<DayChanged>(MarkDay);
            EventBus.Subscribe<LanguageChanged>(MarkLanguage);
            EventBus.Subscribe<SaveRequested>(OnRequest);
            EventBus.Subscribe<WalletChanged>(MarkWallet);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<JobStatsChanged>(MarkJob);
            EventBus.Unsubscribe<AchievementUnlocked>(MarkAchievement);
            EventBus.Unsubscribe<StoryObjective>(MarkStory);
            EventBus.Unsubscribe<DayChanged>(MarkDay);
            EventBus.Unsubscribe<LanguageChanged>(MarkLanguage);
            EventBus.Unsubscribe<SaveRequested>(OnRequest);
            EventBus.Unsubscribe<WalletChanged>(MarkWallet);
        }

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            var t = GameObject.Find("PlayerTaxi");
            taxi = t != null ? t.GetComponent<GTADriveableCar>() : null;
            if (pending != null) Restore(pending);
            pending = null;
            ready = true;
            lastSave = Time.unscaledTime;
        }

        /// Puts the player and the taxi back where they were and the language as chosen. Runs before
        /// the player's own Start, which then snaps them onto the ground.
        void Restore(SaveData d)
        {
            if (d.language >= 0 && d.language <= (int)Language.En) Loc.Set((Language)d.language);
            if (d.hasTaxi && taxi != null)
            {
                var rb = taxi.GetComponent<Rigidbody>();
                taxi.transform.SetPositionAndRotation(d.taxiPosition, Quaternion.Euler(0f, d.taxiYaw, 0f));
                if (rb != null)
                {
                    rb.position = d.taxiPosition;
                    rb.rotation = taxi.transform.rotation;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
            if (d.hasPlayer && player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.SetPositionAndRotation(d.playerPosition, Quaternion.Euler(0f, d.playerYaw, 0f));
                if (cc != null) cc.enabled = true;
                CityStreamerHint(d.playerPosition);
            }
        }

        static void CityStreamerHint(Vector3 p) => Tunisia.World.City.CityStreamer.ForceLoadAround(p, 260f);

        void Update()
        {
            if (!ready) return;
            float now = Time.unscaledTime;
            periodic += Time.unscaledDeltaTime;
            if (periodic >= periodicMinutes * 60f) { periodic = 0f; dirty = true; }
            if (dirty && now - lastSave >= minGapSeconds) SaveNow(false);
        }

        /// Everything worth keeping, including where the player and the taxi are.
        public SaveData Capture()
        {
            var clock = WorldClock.Current;
            var d = GameState.Capture(clock != null ? clock.TotalHours : 0.0);
            d.language = (int)Loc.Current;
            if (taxi != null)
            {
                d.hasTaxi = true;
                d.taxiPosition = taxi.transform.position;
                d.taxiYaw = taxi.transform.eulerAngles.y;
            }
            if (player != null)
            {
                d.hasPlayer = true;
                // In a car, keep the player on the pavement beside it rather than inside it.
                var p = player.currentVehicle != null
                    ? player.currentVehicle.transform.position - player.currentVehicle.transform.right * 2.2f
                    : player.transform.position;
                d.playerPosition = p;
                d.playerYaw = player.transform.eulerAngles.y;
            }
            return d;
        }

        public void SaveNow(bool manual)
        {
            if (wiping) return;
            if (GameFlow.OnTitle) return;   // nothing has been played yet: keep the save as it is
            dirty = false;
            lastSave = Time.unscaledTime;
            periodic = 0f;
            try { SaveSystem.Write(Capture()); }
            catch (System.Exception e) { Debug.LogWarning("Could not save: " + e.Message); return; }
            GameFlow.SaveExists = true;
            var clock = WorldClock.Current;
            EventBus.Publish(new GameSaved { Clock = clock != null ? Loc.Clock(clock.Now.Hour) : "", Manual = manual });
        }

        public void NewGame()
        {
            wiping = true;
            GameFlow.SkipTitle = true;   // a new game goes straight into the city
            SaveSystem.Delete();
            GameState.Reset();
            GameFlow.SaveExists = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnRequest(SaveRequested e)
        {
            if (e.NewGame) { NewGame(); return; }
            SaveNow(!e.ToTitle && !e.Quit);
            if (e.ToTitle)
            {
                GameFlow.SkipTitle = false;
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else if (e.Quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        void MarkJob(JobStatsChanged e) => dirty = true;
        void MarkAchievement(AchievementUnlocked e) { if (!e.Silent) dirty = true; }
        void MarkStory(StoryObjective e) => dirty = true;
        void MarkDay(DayChanged e) => dirty = true;
        void MarkLanguage(LanguageChanged e) => dirty = true;
        void MarkWallet(WalletChanged e) => dirty = true;

        void OnApplicationPause(bool paused) { if (paused && ready) SaveNow(false); }
        void OnApplicationFocus(bool focused) { if (!focused && ready && dirty) SaveNow(false); }
        void OnApplicationQuit() { if (ready) SaveNow(false); }
    }
}
