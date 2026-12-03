using Tunisia.Core;
using Tunisia.Game.Photo;
using Tunisia.Player;
using UnityEngine;

namespace Tunisia.Game.Story
{
    /// Runs "One day in Tunis" (DayStoryLogic) in the world: Khalti's morning message, fares
    /// counted from the taxi job, a golden-hour photo, and the kharja near the Clock Tower. The
    /// step is saved in the counters ("story_step", "story_fares0"), so a loaded game resumes.
    public sealed class DayStory : MonoBehaviour
    {
        const string StepKey = "story_step", FaresKey = "story_fares0";

        DayStoryLogic logic;
        ThirdPersonPlayer player;
        int fares;
        float poll;
        string shown;

        public DayStoryLogic Logic => logic;

        void OnEnable()
        {
            EventBus.Subscribe<PhoneToggled>(OnPhone);
            EventBus.Subscribe<JobStatsChanged>(OnJobStats);
            EventBus.Subscribe<PhotoTaken>(OnPhoto);
            EventBus.Subscribe<LanguageChanged>(OnLanguage);
        }

        void OnLanguage(LanguageChanged e) { shown = null; if (logic != null) Refresh(); }

        void OnDisable()
        {
            EventBus.Unsubscribe<PhoneToggled>(OnPhone);
            EventBus.Unsubscribe<JobStatsChanged>(OnJobStats);
            EventBus.Unsubscribe<PhotoTaken>(OnPhoto);
            EventBus.Unsubscribe<LanguageChanged>(OnLanguage);
        }

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            GameState.Jobs.TryGetValue("taxi", out var progress);
            fares = progress.completed;
            int step = GameState.Count(StepKey, 0);
            int fares0 = GameState.Count(FaresKey, 0) - 1;
            logic = new DayStoryLogic((DayStoryLogic.Step)Mathf.Clamp(step, 0, (int)DayStoryLogic.Step.Done), fares0);
            if (logic.Current == DayStoryLogic.Step.Call)
                EventBus.Publish(new PhoneMessage { FromKey = "msg.khalti.name", TextKey = "msg.khalti.story" });
            Refresh();
        }

        void Update()
        {
            if (logic == null || logic.Current != DayStoryLogic.Step.Kharja || (poll -= Time.deltaTime) > 0f) return;
            poll = 0.5f;
            var clock = WorldClock.Current;
            if (clock == null || player == null) return;
            bool kharja = clock.Now.Phase == DayPhase.EveningKharja;
            var p = player.transform.position;
            if (logic.OnKharja(kharja, player.currentVehicle == null, new Vector2(p.x, p.z).magnitude)) Advanced();
        }

        void OnPhone(PhoneToggled e) { if (e.Open && logic != null && logic.Answer(fares)) Advanced(); }

        void OnJobStats(JobStatsChanged e)
        {
            if (e.JobId != "taxi") return;
            fares = e.Completed;
            if (logic == null) return;
            if (logic.OnFares(fares)) Advanced(); else Refresh();
        }

        void OnPhoto(PhotoTaken e) { if (logic != null && logic.OnPostcard(e.Light == PhotoLight.Golden)) Advanced(); }

        void Advanced()
        {
            GameState.Counters[StepKey] = (int)logic.Current;
            GameState.Counters[FaresKey] = logic.FaresAtStart + 1;
            SoundCue.Play("chime");
            if (logic.Current == DayStoryLogic.Step.Done)
            {
                Achievements.Unlock("one_day");
                EventBus.Publish(new PhoneMessage { FromKey = "msg.khalti.name", TextKey = "msg.khalti.done" });
            }
            else if (logic.Current == DayStoryLogic.Step.Postcard) Speech.Toast(Loc.Get("story.stepdone"), 2f);   // the photo step has its own toast
            Refresh();
        }

        void Refresh()
        {
            string key = logic.ObjectiveKey;
            string text = key == null ? null
                : logic.Current == DayStoryLogic.Step.Fares ? Loc.Format(key, DayStoryLogic.FaresNeeded, Mathf.Min(logic.FaresDone(fares), DayStoryLogic.FaresNeeded))
                : Loc.Get(key);
            if (text == shown) return;
            shown = text;
            EventBus.Publish(new StoryObjective { Text = text });
        }
    }
}
