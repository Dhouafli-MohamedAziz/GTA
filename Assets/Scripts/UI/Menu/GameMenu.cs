using Tunisia.Core;
using Tunisia.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tunisia.UI
{
    /// The title screen and the pause menu (Escape, or the phone's Menu app), with settings
    /// (language, volume, mouse sensitivity, fullscreen) and the controls. The title shows the
    /// living city behind it with a slow orbiting camera; the pause menu stops time and sound.
    /// Saving, loading and quitting go through SaveRequested, answered by the SaveDirector.
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(-300)]   // reads Escape before the phone, the map and the player
    public sealed class GameMenu : MonoBehaviour
    {
        public const string VolumeKey = "ahla.volume", SensitivityKey = "ahla.sensitivity";

        [Tooltip("Show the title screen when the scene starts (off for quick tests).")]
        public bool showTitle = true;

        static GameMenu instance;
        UIDocument doc;
        VisualElement root, layer;
        bool open, title, photoActive, playerWasLocked, relockCursor;
        float savedTimeScale = 1f, baseSensitivity = -1f, savedFlash;
        string page = "main";
        System.Action confirmYes;
        string confirmText, confirmLabel;
        string walletText = "—";
        ThirdPersonPlayer player;
        TitleCamera titleCam;

        public static bool IsOpen => instance != null && instance.open;

        /// Opens the pause menu (from the phone's Menu app).
        public static void OpenPause() { if (instance != null && !instance.open) instance.Open(false); }

        /// Closes the title or the pause menu, as Start / Resume do.
        public static void Resume() { if (instance != null && instance.open) instance.Close(); }

        void OnEnable()
        {
            instance = this;
            doc = GetComponent<UIDocument>();
            EventBus.Subscribe<LanguageChanged>(OnLanguage);
            EventBus.Subscribe<PhotoModeChanged>(OnPhoto);
            EventBus.Subscribe<WalletChanged>(OnWallet);
            EventBus.Subscribe<GameSaved>(OnSaved);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<LanguageChanged>(OnLanguage);
            EventBus.Unsubscribe<PhotoModeChanged>(OnPhoto);
            EventBus.Unsubscribe<WalletChanged>(OnWallet);
            EventBus.Unsubscribe<GameSaved>(OnSaved);
            if (open) Close();
            if (instance == this) instance = null;
        }

        void Start()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            ApplySettings();
            bool skip = GameFlow.SkipTitle;
            GameFlow.SkipTitle = false;
            if (showTitle && !skip) Open(true);
        }

        void OnLanguage(LanguageChanged e) { if (open) Render(); }
        void OnPhoto(PhotoModeChanged e) => photoActive = e.Active;
        void OnWallet(WalletChanged e) => walletText = Wallet.Format(e.Millimes);
        void OnSaved(GameSaved e) { if (open && e.Manual) { savedFlash = Time.unscaledTime + 2f; Render(); } }

        void Update()
        {
            if (!GameInput.PausePressed) return;
            if (open)
            {
                if (confirmYes != null) { confirmYes = null; Render(); }
                else if (page != "main") { page = "main"; Render(); }
                else if (!title) Close();
                return;
            }
            var hud = GameHud.Instance;
            if (hud != null && hud.PhoneOpen) { hud.SetPhone(false); relockCursor = true; return; }
            var map = MedinaMapManager.Instance;
            if (map != null && map.isMapOpen) return;   // the map closes itself
            if (photoActive) return;                    // and so does photo mode
            Open(false);
        }

        void LateUpdate()
        {
            // The player frees the cursor on Escape; when Escape only closed something, take it back.
            if (relockCursor && !open)
            {
                relockCursor = false;
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        // ------------------------------------------------------------------ open / close

        void Open(bool asTitle)
        {
            open = true; title = asTitle; page = "main"; confirmYes = null;
            GameFlow.MenuOpen = true;
            GameFlow.OnTitle = asTitle;
            GameInput.Blocked = true;
            if (player == null) player = FindAnyObjectByType<ThirdPersonPlayer>();
            if (player != null) { playerWasLocked = player.isInputLocked; player.isInputLocked = true; }
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            if (!asTitle)
            {
                savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
            {
                // The city lives behind the title, but the day doesn't start until the player does.
                if (WorldClock.Current != null) WorldClock.Current.Paused = true;
            }
            if (asTitle && player != null && Camera.main != null)
            {
                titleCam = Camera.main.gameObject.AddComponent<TitleCamera>();
                titleCam.target = player.transform;
            }
            Render();
            EventBus.Publish(new GameMenuChanged { Open = true, Title = asTitle });
        }

        void Close()
        {
            bool wasTitle = title;
            open = false; title = false;
            GameFlow.MenuOpen = false;
            GameFlow.OnTitle = false;
            GameInput.Blocked = false;
            if (player != null) player.isInputLocked = playerWasLocked;
            if (!wasTitle)
            {
                Time.timeScale = savedTimeScale;
                AudioListener.pause = false;
            }
            if (wasTitle && WorldClock.Current != null) WorldClock.Current.Paused = false;
            if (titleCam != null) Destroy(titleCam);
            titleCam = null;
            if (layer != null) layer.RemoveFromHierarchy();
            layer = null;
            relockCursor = true;
            EventBus.Publish(new GameMenuChanged { Open = false, Title = wasTitle });
        }

        // ------------------------------------------------------------------ settings

        void ApplySettings()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            if (player != null)
            {
                if (baseSensitivity < 0f) baseSensitivity = player.mouseSensitivity;
                player.mouseSensitivity = baseSensitivity * PlayerPrefs.GetFloat(SensitivityKey, 1f);
            }
        }

        // ------------------------------------------------------------------ drawing

        void Render()
        {
            if (doc == null || doc.rootVisualElement == null) return;
            root = doc.rootVisualElement;
            if (layer != null) layer.RemoveFromHierarchy();
            layer = GameHud.El("ah-menu-root");
            layer.pickingMode = PickingMode.Position;
            root.Add(layer);

            if (!title) layer.Add(GameHud.El("ah-menu-shade"));
            var side = GameHud.El("ah-menu-side");
            side.style.width = title ? 660 : 620;
            layer.Add(side);
            layer.Add(Feather());

            switch (page)
            {
                case "settings": Settings(side); break;
                case "controls": Controls(side); break;
                default: if (title) TitleMain(side); else PauseMain(side); break;
            }

            if (title) layer.Add(GameHud.L(Loc.Get("menu.credits"), "ah-menu-foot"));

            Button focus = null;
            if (confirmYes != null)
            {
                var dialog = GameHud.El("ah-dialog");
                dialog.pickingMode = PickingMode.Position;
                var card = GameHud.El("ah-dialog-card");
                card.Add(GameHud.L(confirmText, "ah-dialog-text", "ah-b"));
                var yes = confirmYes;
                focus = MenuButton(confirmLabel, () => { confirmYes = null; yes(); }, "ah-danger");
                card.Add(focus);
                card.Add(MenuButton(Loc.Get("game.no"), () => { confirmYes = null; Render(); }));
                dialog.Add(card);
                layer.Add(dialog);
            }

            // Keyboard and gamepad start on the dialog's answer when one is open (Enter used to hit
            // "Continue" behind the New game dialog), otherwise on the first button.
            var target = focus;
            var l = layer;
            l.schedule.Execute(() => (target ?? l.Q<Button>())?.Focus());
        }

        void TitleMain(VisualElement side)
        {
            side.Add(GameHud.L(Loc.Get("menu.kicker"), "ah-menu-kicker", "ah-b"));
            side.Add(GameHud.L("Ahla Tunis", "ah-menu-title", "ah-b"));
            side.Add(GameHud.El("ah-menu-rule"));
            side.Add(GameHud.L(Loc.Get("menu.tagline"), "ah-menu-tagline"));

            if (GameFlow.SaveExists)
            {
                side.Add(MenuButton(Loc.Get("menu.continue"), Close, "ah-primary"));
                side.Add(MenuButton(Loc.Get("game.new"), () => Confirm(Loc.Get("game.newconfirm"),
                    () => EventBus.Publish(new SaveRequested { NewGame = true }), Loc.Get("game.yes"))));
            }
            else side.Add(MenuButton(Loc.Get("menu.start"), Close, "ah-primary"));
            side.Add(MenuButton(Loc.Get("menu.settings"), () => Go("settings")));
            side.Add(MenuButton(Loc.Get("menu.controls"), () => Go("controls")));
            side.Add(MenuButton(Loc.Get("menu.quit"), QuitNow, "ah-danger"));

            var spacer = new VisualElement(); spacer.style.height = 26; side.Add(spacer);
            side.Add(LanguageChips());
        }

        void PauseMain(VisualElement side)
        {
            side.Add(GameHud.L(Loc.Get("menu.pause"), "ah-menu-kicker", "ah-b"));
            side.Add(GameHud.L(Loc.Get("menu.pause.heading"), "ah-menu-heading", "ah-b"));
            side.Add(MenuButton(Loc.Get("menu.resume"), Close, "ah-primary"));
            bool flash = Time.unscaledTime < savedFlash;
            side.Add(MenuButton(flash ? Loc.Get("menu.saved") : Loc.Get("game.save"), () => EventBus.Publish(new SaveRequested())));
            side.Add(MenuButton(Loc.Get("menu.settings"), () => Go("settings")));
            side.Add(MenuButton(Loc.Get("menu.controls"), () => Go("controls")));
            side.Add(MenuButton(Loc.Get("game.new"), () => Confirm(Loc.Get("game.newconfirm"), NewGame, Loc.Get("game.yes"))));
            side.Add(MenuButton(Loc.Get("menu.totitle"), () => Confirm(Loc.Get("menu.totitleconfirm"), ToTitle)));
            side.Add(MenuButton(Loc.Get("menu.quit"), () => Confirm(Loc.Get("menu.quitconfirm"), SaveAndQuit), "ah-danger"));

            // Bottom right: today at a glance.
            var card = GameHud.El("ah-panel", "ah-status-card");
            card.Add(GameHud.L(Loc.Get("menu.today"), "ah-caption", "ah-b"));
            var c = WorldClock.Current;
            if (c != null)
            {
                card.Add(Stat(Loc.Get("menu.time"), Loc.Clock(c.Now.Hour)));
                card.Add(Stat("", Loc.Weekday(c.Now.Weekday)));
            }
            card.Add(Stat(Loc.Get("hud.wallet"), walletText));
            layer.Add(card);
        }

        void Settings(VisualElement side)
        {
            side.Add(GameHud.L(Loc.Get("menu.settings"), "ah-menu-heading", "ah-b"));

            var lang = GameHud.El("ah-setting");
            lang.Add(GameHud.L(Loc.Get("menu.languagecaps"), "ah-setting-label", "ah-b"));
            lang.Add(LanguageChips());
            side.Add(lang);

            side.Add(SliderSetting(Loc.Get("menu.volume"), PlayerPrefs.GetFloat(VolumeKey, 0.8f), 0f, 1f,
                v => Mathf.RoundToInt(v * 100f) + "%",
                v => { PlayerPrefs.SetFloat(VolumeKey, v); ApplySettings(); }));
            side.Add(SliderSetting(Loc.Get("menu.sensitivity"), PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.3f, 2.5f,
                v => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "×",
                v => { PlayerPrefs.SetFloat(SensitivityKey, v); ApplySettings(); }));

            var fs = GameHud.El("ah-setting");
            fs.Add(GameHud.L(Loc.Get("menu.fullscreen"), "ah-setting-label", "ah-b"));
            var chips = GameHud.El("ah-chips");
            chips.pickingMode = PickingMode.Position;
            chips.Add(Chip(Loc.Get("menu.on"), Screen.fullScreen, () => { Screen.fullScreen = true; Render(); }));
            chips.Add(Chip(Loc.Get("menu.off"), !Screen.fullScreen, () => { Screen.fullScreen = false; Render(); }));
            fs.Add(chips);
            side.Add(fs);

            side.Add(MenuButton("‹  " + Loc.Get("phone.back"), () => Go("main")));
        }

        void Controls(VisualElement side)
        {
            side.Add(GameHud.L(Loc.Get("menu.controls"), "ah-menu-heading", "ah-b"));
            var list = GameHud.El("ah-controls");
            (string[] keys, string what)[] rows =
            {
                (new[] { "W A S D" }, "ctl.move"),
                (new[] { "Souris" }, "ctl.look"),
                (new[] { "Shift" }, "ctl.sprint"),
                (new[] { "Space" }, "ctl.jump"),
                (new[] { "E" }, "ctl.interact"),
                (new[] { "1", "2" }, "ctl.menu1"),
                (new[] { "F" }, "ctl.vehicle"),
                (new[] { "H" }, "ctl.horn"),
                (new[] { "P" }, "ctl.phone"),
                (new[] { "Tab", "M" }, "ctl.map"),
                (new[] { "F2" }, "ctl.photo"),
                (new[] { "B" }, "ctl.dance"),
                (new[] { "Esc" }, "ctl.pause"),
            };
            foreach (var (keys, what) in rows)
            {
                var row = GameHud.El("ah-control-row");
                var k = GameHud.El("ah-control-keys");
                foreach (var key in keys)
                {
                    string shown = key == "Souris" ? (Loc.Current == Language.En ? "Mouse" : "Souris") : key;
                    k.Add(GameHud.L(shown, "ah-control-key", "ah-b"));
                }
                row.Add(k);
                row.Add(GameHud.L(Loc.Get(what), "ah-control-text"));
                list.Add(row);
            }
            side.Add(list);
            var gap = new VisualElement(); gap.style.height = 16; side.Add(gap);
            side.Add(MenuButton("‹  " + Loc.Get("phone.back"), () => Go("main")));
        }

        // ------------------------------------------------------------------ actions

        void Go(string p) { page = p; Render(); }

        void Confirm(string text, System.Action yes, string yesLabel = null)
        {
            confirmText = text; confirmYes = yes; confirmLabel = yesLabel ?? Loc.Get("menu.yes");
            Render();
        }

        void ToTitle()
        {
            Close();
            EventBus.Publish(new SaveRequested { ToTitle = true });
        }

        void NewGame()
        {
            Close();
            EventBus.Publish(new SaveRequested { NewGame = true });
        }

        void SaveAndQuit()
        {
            Close();
            EventBus.Publish(new SaveRequested { Quit = true });
        }

        /// On the title nothing has been played yet, so there is nothing new to save.
        void QuitNow()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ widgets

        static Button MenuButton(string text, System.Action onClick, string extra = null)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("ah-menu-btn");
            b.AddToClassList("ah-b");
            if (extra != null) b.AddToClassList(extra);
            return b;
        }

        VisualElement LanguageChips()
        {
            var chips = GameHud.El("ah-chips");
            chips.pickingMode = PickingMode.Position;
            foreach (var (lang, label) in new[] { (Language.Derja, "Derja"), (Language.Fr, "Français"), (Language.En, "English") })
                chips.Add(Chip(label, Loc.Current == lang, () => Loc.Set(lang)));
            return chips;
        }

        static Button Chip(string text, bool selected, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("ah-chip");
            b.AddToClassList("ah-b");
            if (selected) b.AddToClassList("ah-selected");
            return b;
        }

        static VisualElement SliderSetting(string label, float value, float min, float max,
            System.Func<float, string> format, System.Action<float> changed)
        {
            var box = GameHud.El("ah-setting");
            box.pickingMode = PickingMode.Position;
            var head = GameHud.El();
            head.style.flexDirection = FlexDirection.Row;
            head.style.justifyContent = Justify.SpaceBetween;
            head.Add(GameHud.L(label, "ah-setting-label", "ah-b"));
            var shown = GameHud.L(format(value), "ah-setting-value", "ah-b");
            head.Add(shown);
            box.Add(head);
            var slider = new Slider(min, max) { value = value };
            slider.AddToClassList("ah-slider");
            slider.RegisterValueChangedCallback(e => { shown.text = format(e.newValue); changed(e.newValue); });
            box.Add(slider);
            return box;
        }

        static VisualElement Stat(string label, string value)
        {
            var row = GameHud.El("ah-stat-row");
            row.Add(GameHud.L(label, "ah-stat-label"));
            row.Add(GameHud.L(value, "ah-stat-value", "ah-b"));
            return row;
        }

        /// The menu's night-blue panel softens into the city over a few hundred pixels.
        static VisualElement Feather()
        {
            var f = GameHud.El();
            f.style.flexDirection = FlexDirection.Row;
            const int strips = 30;
            for (int i = 0; i < strips; i++)
            {
                var s = GameHud.El();
                s.style.width = 10;
                float a = MenuAlpha * (1f - Mathf.SmoothStep(0f, 1f, (i + 0.5f) / strips));
                s.style.backgroundColor = new Color(MenuBlue.r, MenuBlue.g, MenuBlue.b, a);
                f.Add(s);
            }
            return f;
        }

        static readonly Color MenuBlue = new Color(0.02f, 0.06f, 0.13f);
        const float MenuAlpha = 0.86f;
    }

    /// The title screen's camera: a slow orbit around the player, after the player's own camera.
    [DefaultExecutionOrder(1000)]
    public sealed class TitleCamera : MonoBehaviour
    {
        public Transform target;
        public float radius = 30f, height = 17f, degreesPerSecond = 2.5f;
        float angle = -1f, reach = -1f;

        /// A crane shot above the ficus canopy, slowly circling the player; it pulls in rather
        /// than pass through a facade.
        void LateUpdate()
        {
            if (target == null) return;
            if (angle < 0f) angle = target.eulerAngles.y + 150f;
            angle += degreesPerSecond * Time.unscaledDeltaTime;
            var centre = target.position + Vector3.up * 2f;
            var high = centre + Vector3.up * height;
            var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.back;
            float want = radius;
            if (Physics.SphereCast(high, 1.5f, dir, out var hit, radius, ~0, QueryTriggerInteraction.Ignore))
                want = Mathf.Max(6f, hit.distance - 2f);
            reach = reach < 0f ? want : Mathf.MoveTowards(reach, want, 12f * Time.unscaledDeltaTime);
            transform.position = high + dir * reach;
            // Look at the street just past the player, leaving the left of the frame to the menu.
            var look = Quaternion.LookRotation(centre + Vector3.up * 3f - transform.position, Vector3.up);
            transform.rotation = look * Quaternion.Euler(0f, -16f, 0f);
        }
    }
}
