using System.Collections.Generic;
using System.Text.RegularExpressions;
using Tunisia.Core;
using Tunisia.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tunisia.UI
{
    /// The in-game HUD (UI Toolkit, built in code, styled by Assets/UI/Ahla.uss): clock and
    /// weather, wallet, the current job's panel, spoken lines with subtitles, short notices, the
    /// interaction prompt with its keycap, and the phone (P / gamepad Start) with its apps.
    /// Everything arrives through EventBus events, so the HUD depends on no gameplay module.
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHud : MonoBehaviour
    {
        static readonly Color Blue = new Color(0.18f, 0.56f, 0.85f);
        static readonly Color Yellow = new Color(0.96f, 0.77f, 0.19f);
        static readonly Color Green = new Color(0.2f, 0.66f, 0.42f);
        static readonly Color Purple = new Color(0.56f, 0.36f, 0.78f);
        static readonly Color Orange = new Color(0.93f, 0.48f, 0.24f);
        static readonly Color Teal = new Color(0.12f, 0.62f, 0.64f);
        static readonly Color Slate = new Color(0.22f, 0.27f, 0.36f);

        static readonly Regex KeyPrefix = new Regex(@"^\s*([A-Z0-9]{1,5}(?:/[A-Z0-9]{1,5})?)\s*:\s*(.+)$");

        UIDocument doc;
        VisualElement root, hud, jobPanel, subtitleBox, toastBox, phone, phoneScreen, promptBox, photoBar, timeBox, walletBox;
        Label objective, photoHint, walletLabel, promptKey, prompt, clock, dayLine, wallet, walletDelta;
        Label jobTitle, jobObjective, jobMeter, jobHint, subSpeaker, subSpoken, subText, toast;
        string storyText, walletText = "—";
        bool photoActive, photoClean, menuOpen;
        Minimap minimap;
        float subtitleUntil, toastUntil, deltaUntil, promptUntil;
        readonly HashSet<string> achievements = new HashSet<string>();
        int lastMinute = -1;
        bool built, phoneOpen, hasWeather;
        WeatherKind weather;
        string screen = "home";
        readonly List<PhoneMessage> messages = new List<PhoneMessage>();
        readonly Dictionary<string, JobStatsChanged> jobs = new Dictionary<string, JobStatsChanged>();
        int unread;
        static Texture2D wallpaper;

        public bool PhoneOpen => phoneOpen;
        public static GameHud Instance { get; private set; }

        void OnEnable()
        {
            Instance = this;
            doc = GetComponent<UIDocument>();
            built = false;
            EventBus.Subscribe<WalletChanged>(OnWallet);
            EventBus.Subscribe<WeatherChanged>(OnWeather);
            EventBus.Subscribe<JobHudChanged>(OnJob);
            EventBus.Subscribe<SubtitleShown>(OnSubtitle);
            EventBus.Subscribe<ToastShown>(OnToast);
            EventBus.Subscribe<PhoneMessage>(OnMessage);
            EventBus.Subscribe<JobStatsChanged>(OnJobStats);
            EventBus.Subscribe<LanguageChanged>(OnLanguage);
            EventBus.Subscribe<PromptShown>(OnPrompt);
            EventBus.Subscribe<AchievementUnlocked>(OnAchievement);
            EventBus.Subscribe<StoryObjective>(OnStory);
            EventBus.Subscribe<PhotoModeChanged>(OnPhotoMode);
            EventBus.Subscribe<GameMenuChanged>(OnMenu);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            EventBus.Unsubscribe<WalletChanged>(OnWallet);
            EventBus.Unsubscribe<WeatherChanged>(OnWeather);
            EventBus.Unsubscribe<JobHudChanged>(OnJob);
            EventBus.Unsubscribe<SubtitleShown>(OnSubtitle);
            EventBus.Unsubscribe<ToastShown>(OnToast);
            EventBus.Unsubscribe<PhoneMessage>(OnMessage);
            EventBus.Unsubscribe<JobStatsChanged>(OnJobStats);
            EventBus.Unsubscribe<LanguageChanged>(OnLanguage);
            EventBus.Unsubscribe<PromptShown>(OnPrompt);
            EventBus.Unsubscribe<AchievementUnlocked>(OnAchievement);
            EventBus.Unsubscribe<StoryObjective>(OnStory);
            EventBus.Unsubscribe<PhotoModeChanged>(OnPhotoMode);
            EventBus.Unsubscribe<GameMenuChanged>(OnMenu);
            if (phoneOpen) SetPhone(false);
        }

        void Update()
        {
            if (!built) Build();
            if (!built) return;

            var c = WorldClock.Current;
            if (c != null)
            {
                var now = c.Now;
                int minute = (int)(now.Hour * 60f);
                bool fast = c.Boost > 1.01f;
                if (fast) minute += 100000;   // redraw when the fast-forward starts or stops
                if (minute != lastMinute)
                {
                    lastMinute = minute;
                    clock.text = Loc.Clock(now.Hour) + (fast ? "  ×" + Mathf.RoundToInt(c.Boost) : "");
                    dayLine.text = Loc.Weekday(now.Weekday) + (hasWeather ? "  ·  " + Loc.Get("weather." + weather) : "");
                    if (phoneOpen) RenderPhone();   // the phone's clock
                }
            }

            if (minimap != null)
            {
                bool show = World.City.Gps.Graph != null && !photoActive && !phoneOpen;
                minimap.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show) minimap.Tick();
            }

            float t = Time.unscaledTime;
            subtitleBox.style.display = t < subtitleUntil && !photoActive ? DisplayStyle.Flex : DisplayStyle.None;
            toastBox.style.display = t < toastUntil && !photoClean ? DisplayStyle.Flex : DisplayStyle.None;
            promptBox.style.display = t < promptUntil && !phoneOpen && !photoActive ? DisplayStyle.Flex : DisplayStyle.None;
            walletDelta.style.opacity = Mathf.Clamp01((deltaUntil - t) / 0.6f);

            if (GameInput.PhonePressed && !photoActive && !menuOpen) SetPhone(!phoneOpen);
        }

        // ------------------------------------------------------------------ events

        void OnWallet(WalletChanged e)
        {
            walletText = Wallet.Format(e.Millimes);
            if (!built) Build();
            if (!built) return;
            wallet.text = walletText;
            if (e.Delta != 0)
            {
                walletDelta.text = (e.Delta > 0 ? "+" : "−") + Wallet.Format(Mathf.Abs(e.Delta));
                walletDelta.EnableInClassList("ah-up", e.Delta > 0);
                walletDelta.EnableInClassList("ah-down", e.Delta < 0);
                deltaUntil = Time.unscaledTime + 3f;
            }
        }

        void OnWeather(WeatherChanged e) { weather = e.Weather.kind; hasWeather = true; lastMinute = -1; }

        void OnJob(JobHudChanged e)
        {
            if (!built) return;
            jobPanel.style.display = e.Active ? DisplayStyle.Flex : DisplayStyle.None;
            if (!e.Active) return;
            jobTitle.text = (e.Title ?? "").ToUpperInvariant();
            Set(jobObjective, e.Objective);
            Set(jobMeter, e.Meter);
            Set(jobHint, e.Hint);
        }

        void OnSubtitle(SubtitleShown e)
        {
            if (!built) return;
            subSpeaker.text = (e.Speaker ?? "").ToUpperInvariant();
            subSpoken.text = e.Spoken;
            Set(subText, e.Subtitle);
            subtitleUntil = Time.unscaledTime + Mathf.Max(1f, e.Seconds);
        }

        void OnToast(ToastShown e)
        {
            if (!built) return;
            toast.text = e.Text;
            toastUntil = Time.unscaledTime + Mathf.Max(1f, e.Seconds);
        }

        void OnMessage(PhoneMessage e)
        {
            messages.Insert(0, e);
            if (!(phoneOpen && screen == "messages")) unread++;
            if (built) { OnToast(new ToastShown { Text = Loc.Format("phone.newmessage", Loc.Get(e.FromKey)), Seconds = 3f }); RenderPhone(); }
        }

        void OnPrompt(PromptShown e)
        {
            if (!built) return;
            var (key, text) = SplitKey(e.Text);
            promptKey.text = key ?? "";
            promptKey.style.display = key != null ? DisplayStyle.Flex : DisplayStyle.None;
            prompt.text = text;
            promptUntil = Time.unscaledTime + 0.25f;
        }

        /// "E: hail the taxi" → ("E", "hail the taxi"); text without a leading key is left whole.
        public static (string key, string text) SplitKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return (null, "");
            var m = KeyPrefix.Match(s);
            return m.Success ? (m.Groups[1].Value, m.Groups[2].Value) : (null, s);
        }

        void OnAchievement(AchievementUnlocked e)
        {
            achievements.Add(e.Id);
            if (!e.Silent && built) OnToast(new ToastShown { Text = Loc.Format("ach.unlocked", Loc.Get(AchievementDefs.NameKey(e.Id))), Seconds = 5f });
            if (phoneOpen) RenderPhone();
        }

        void OnStory(StoryObjective e)
        {
            storyText = e.Text;
            if (built) Set(objective, storyText);
        }

        /// The title screen hides the whole HUD; the pause menu covers it.
        void OnMenu(GameMenuChanged e)
        {
            menuOpen = e.Open;
            if (e.Open && phoneOpen) SetPhone(false);
            if (hud != null) hud.style.display = e.Open ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// Photo mode: only the notices and a controls bar stay; nothing at all in the shot itself.
        void OnPhotoMode(PhotoModeChanged e)
        {
            bool entering = e.Active && !photoActive;
            photoActive = e.Active; photoClean = e.Active && e.Clean;
            if (e.Active && phoneOpen) SetPhone(false);
            if (!built) return;
            var chrome = photoActive ? DisplayStyle.None : DisplayStyle.Flex;
            timeBox.style.display = chrome;
            walletBox.style.display = chrome;
            jobPanel.style.visibility = photoActive ? Visibility.Hidden : Visibility.Visible;
            photoBar.style.display = photoActive && !photoClean ? DisplayStyle.Flex : DisplayStyle.None;
            if (!string.IsNullOrEmpty(e.Hint)) photoHint.text = e.Hint;
            if (entering) { toastUntil = 0f; subtitleUntil = 0f; }
        }

        void OnJobStats(JobStatsChanged e) { jobs[e.JobId] = e; if (phoneOpen) RenderPhone(); }

        void OnLanguage(LanguageChanged e)
        {
            lastMinute = -1;
            if (walletLabel != null) walletLabel.text = Loc.Get("hud.wallet").ToUpperInvariant();
            RenderPhone();
        }

        static void Set(Label l, string text)
        {
            l.text = text ?? "";
            l.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ------------------------------------------------------------------ phone

        public void SetPhone(bool open)
        {
            phoneOpen = open;
            if (built) phone.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) { screen = "home"; RenderPhone(); }
            var player = FindAnyObjectByType<ThirdPersonPlayer>();
            if (player != null && player.currentVehicle == null) player.isInputLocked = open;
            UnityEngine.Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            UnityEngine.Cursor.visible = open;
            EventBus.Publish(new PhoneToggled { Open = open });
        }

        void Show(string s) { screen = s; if (s == "messages") unread = 0; RenderPhone(); }

        void RenderPhone()
        {
            if (!built || phoneScreen == null) return;
            phoneScreen.Clear();
            bool home = screen == "home";
            phoneScreen.style.backgroundImage = home ? new StyleBackground(Wallpaper()) : new StyleBackground(StyleKeyword.None);

            // Status bar: time, the notch, signal and battery.
            var c = WorldClock.Current;
            string time = c != null ? Loc.Clock(c.Now.Hour) : "";
            var status = El("ah-status");
            string tone = home ? "ah-on-wall" : "ah-on-light";
            status.Add(L(time, "ah-status-text", "ah-b", tone));
            status.Add(L("Ahla 4G  ▮▮▮", "ah-status-text", tone));
            phoneScreen.Add(status);

            if (home) RenderHome();
            else RenderApp();

            var bar = El("ah-home-bar");
            bar.style.backgroundColor = home ? new Color(1f, 1f, 1f, 0.85f) : new Color(0.07f, 0.12f, 0.2f, 0.55f);
            phoneScreen.Add(bar);
            var notch = El("ah-notch");
            phoneScreen.Add(notch);
        }

        void RenderHome()
        {
            var c = WorldClock.Current;
            var widget = El("ah-widget");
            widget.Add(L(c != null ? Loc.Clock(c.Now.Hour) : "--:--", "ah-widget-time", "ah-b"));
            if (c != null) widget.Add(L(Loc.Weekday(c.Now.Weekday) + (hasWeather ? "  ·  " + Loc.Get("weather." + weather) : ""), "ah-widget-day"));
            widget.Add(L(walletText, "ah-widget-money", "ah-b"));
            phoneScreen.Add(widget);

            var grid = El("ah-grid");
            grid.Add(App(Loc.Get("phone.jobs"), "K", Yellow, 0, () => Show("jobs")));
            grid.Add(App(Loc.Get("phone.messages"), "M", Green, unread, () => Show("messages")));
            grid.Add(App(Loc.Get("phone.achievements"), achievements.Count.ToString(), Purple, 0, () => Show("achievements")));
            grid.Add(App(Loc.Get("phone.photo"), "◉", Orange, 0, () => { SetPhone(false); EventBus.Publish(new PhotoModeRequested()); }));
            grid.Add(App(Loc.Get("phone.language"), "Aa", Teal, 0, () => Show("language")));
            grid.Add(App(Loc.Get("phone.menu"), "≡", Slate, 0, () => { SetPhone(false); GameMenu.OpenPause(); }));
            phoneScreen.Add(grid);

            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1;
            phoneScreen.Add(spacer);
            var hint = L(Loc.Get("phone.close"), "ah-app-label");
            hint.style.marginBottom = 22;
            hint.style.opacity = 0.75f;
            phoneScreen.Add(hint);
        }

        void RenderApp()
        {
            var header = El("ah-app-header");
            var back = new Button(() => Show("home")) { text = "‹" };
            back.AddToClassList("ah-back");
            back.AddToClassList("ah-b");
            header.Add(back);
            header.Add(L(Loc.Get("phone." + screen), "ah-app-title", "ah-b"));
            phoneScreen.Add(header);

            var body = new ScrollView();
            body.AddToClassList("ah-app-body");
            body.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            phoneScreen.Add(body);

            switch (screen)
            {
                case "jobs":
                {
                    var card = Card();
                    card.Add(L(Loc.Get("job.taxi.name"), "ah-card-title", "ah-b"));
                    card.Add(L(Loc.Get("job.taxi.desc"), "ah-card-muted"));
                    jobs.TryGetValue("taxi", out var s);
                    card.Add(L(Loc.Format("job.taxi.stats", s.Completed, Wallet.Format(s.Earned)), "ah-card-accent", "ah-b"));
                    body.Add(card);
                    break;
                }

                case "messages":
                    if (messages.Count == 0) body.Add(L(Loc.Get("phone.nomessages"), "ah-card-muted"));
                    foreach (var m in messages)
                    {
                        var row = El("ah-msg");
                        row.style.marginBottom = 12;
                        string from = Loc.Get(m.FromKey);
                        var avatar = El("ah-avatar");
                        avatar.style.backgroundColor = AvatarColor(m.FromKey);
                        avatar.Add(L(from.Length > 0 ? from.Substring(0, 1).ToUpperInvariant() : "?", "ah-avatar-text", "ah-b"));
                        row.Add(avatar);
                        var bubble = El("ah-bubble");
                        bubble.Add(L(from, "ah-card-accent", "ah-b"));
                        var (spoken, sub) = Loc.Line(m.TextKey);
                        bubble.Add(L(spoken, "ah-card-text"));
                        if (sub != null) bubble.Add(L(sub, "ah-card-muted"));
                        row.Add(bubble);
                        body.Add(row);
                    }
                    break;

                case "achievements":
                    body.Add(L(achievements.Count + " / " + AchievementDefs.All.Length, "ah-card-muted"));
                    foreach (var id in AchievementDefs.All)
                    {
                        bool got = achievements.Contains(id);
                        var a = Card();
                        if (!got) a.AddToClassList("ah-locked");
                        a.Add(L(got ? Loc.Get(AchievementDefs.NameKey(id)) : Loc.Get("ach.locked"), "ah-card-title", "ah-b"));
                        if (got) a.Add(L(Loc.Get(AchievementDefs.DescKey(id)), "ah-card-muted"));
                        body.Add(a);
                    }
                    break;

                case "language":
                    foreach (var (lang, label) in new[] { (Language.Derja, "Derja"), (Language.Fr, "Français"), (Language.En, "English") })
                    {
                        var b = new Button(() => { Loc.Set(lang); Show("language"); }) { text = label };
                        b.AddToClassList("ah-choice");
                        b.AddToClassList("ah-b");
                        if (Loc.Current == lang) b.AddToClassList("ah-selected");
                        body.Add(b);
                    }
                    break;
            }
        }

        static Color AvatarColor(string key)
        {
            var palette = new[] { Blue, Orange, Green, Purple, Teal };
            return palette[Mathf.Abs((key ?? "").GetHashCode()) % palette.Length];
        }

        VisualElement App(string label, string glyph, Color color, int badge, System.Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("ah-app");
            var icon = El("ah-icon");
            icon.style.backgroundColor = color;
            icon.Add(L(glyph, "ah-icon-glyph", "ah-b"));
            if (badge > 0) { var dot = L(badge.ToString(), "ah-badge", "ah-b"); icon.Add(dot); }
            b.Add(icon);
            b.Add(L(label, "ah-app-label", "ah-b"));
            return b;
        }

        /// Sidi Bou Said at dusk: deep blue sky to a warm sea horizon, drawn once.
        static Texture2D Wallpaper()
        {
            if (wallpaper != null) return wallpaper;
            const int w = 64, h = 256;
            wallpaper = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "PhoneWallpaper" };
            var top = new Color(0.06f, 0.16f, 0.34f);
            var mid = new Color(0.16f, 0.45f, 0.7f);
            var low = new Color(0.95f, 0.62f, 0.42f);
            var sea = new Color(0.07f, 0.3f, 0.5f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);   // 0 = bottom
                Color c;
                if (v > 0.55f) c = Color.Lerp(mid, top, (v - 0.55f) / 0.45f);
                else if (v > 0.3f) c = Color.Lerp(low, mid, (v - 0.3f) / 0.25f);
                else c = Color.Lerp(sea * 0.7f, sea, v / 0.3f);
                for (int x = 0; x < w; x++)
                {
                    // A low sun just above the horizon.
                    float dx = (x - w * 0.68f) / w, dy = (v - 0.34f) * h / w * 0.9f;
                    float sun = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.09f);
                    var p = v > 0.3f ? Color.Lerp(c, new Color(1f, 0.88f, 0.6f), Mathf.SmoothStep(0f, 1f, sun)) : c;
                    px[y * w + x] = p;
                }
            }
            wallpaper.SetPixels(px);
            wallpaper.Apply(false, true);
            return wallpaper;
        }

        // ------------------------------------------------------------------ layout

        void Build()
        {
            if (doc == null || doc.rootVisualElement == null || doc.panelSettings == null) return;
            root = doc.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;

            hud = new VisualElement { name = "hud", pickingMode = PickingMode.Ignore };
            hud.style.position = Position.Absolute;
            hud.style.left = 0; hud.style.right = 0; hud.style.top = 0; hud.style.bottom = 0;
            root.Add(hud);

            // Top left: time, weekday and weather, the story's objective.
            timeBox = El("ah-panel");
            Place(timeBox, left: 28, top: 24);
            clock = L("--:--", "ah-clock", "ah-b");
            dayLine = L("", "ah-day");
            objective = L("", "ah-objective", "ah-b");
            timeBox.Add(clock); timeBox.Add(dayLine); timeBox.Add(objective);
            Set(objective, storyText);
            hud.Add(timeBox);

            // Top right: wallet.
            walletBox = El("ah-panel");
            Place(walletBox, right: 28, top: 24);
            walletBox.style.alignItems = Align.FlexEnd;
            walletLabel = L(Loc.Get("hud.wallet").ToUpperInvariant(), "ah-caption", "ah-b");
            wallet = L(walletText, "ah-money", "ah-b");
            walletDelta = L("", "ah-delta", "ah-b");
            walletBox.Add(walletLabel); walletBox.Add(wallet); walletBox.Add(walletDelta);
            hud.Add(walletBox);

            // Right: the current job.
            jobPanel = El("ah-panel", "ah-job");
            Place(jobPanel, right: 28, top: 178);
            jobTitle = L("", "ah-job-title", "ah-b");
            jobObjective = L("", "ah-job-objective");
            jobMeter = L("", "ah-job-meter", "ah-b");
            jobHint = L("", "ah-job-hint");
            jobPanel.Add(jobTitle); jobPanel.Add(jobObjective); jobPanel.Add(jobMeter); jobPanel.Add(jobHint);
            jobPanel.style.display = DisplayStyle.None;
            hud.Add(jobPanel);

            // Bottom centre: spoken line with subtitle.
            subtitleBox = Centered(bottom: 44);
            var subPanel = El("ah-subtitles");
            subPanel.style.maxWidth = 1100;
            subSpeaker = L("", "ah-speaker", "ah-b");
            subSpoken = L("", "ah-spoken", "ah-b");
            subText = L("", "ah-translation");
            subPanel.Add(subSpeaker); subPanel.Add(subSpoken); subPanel.Add(subText);
            subtitleBox.Add(subPanel);
            subtitleBox.style.display = DisplayStyle.None;
            hud.Add(subtitleBox);

            // Above the subtitles: the interaction prompt, with its key drawn as a keycap.
            promptBox = Centered(bottom: 200);
            var pill = El("ah-prompt");
            promptKey = L("E", "ah-key", "ah-b");
            prompt = L("", "ah-prompt-text", "ah-b");
            pill.Add(promptKey); pill.Add(prompt);
            promptBox.Add(pill);
            promptBox.style.display = DisplayStyle.None;
            hud.Add(promptBox);

            // Top centre: notices.
            toastBox = Centered(top: 28);
            var tpill = El("ah-toast");
            tpill.Add(El("ah-toast-dot"));
            toast = L("", "ah-toast-text", "ah-b");
            toast.style.maxWidth = 620;
            tpill.Add(toast);
            toastBox.Add(tpill);
            toastBox.style.display = DisplayStyle.None;
            hud.Add(toastBox);

            // Bottom: photo-mode controls and the current filter.
            photoBar = Centered(bottom: 24);
            var pbar = El("ah-photobar");
            photoHint = L("", "ah-prompt-text");
            photoHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            pbar.Add(photoHint);
            photoBar.Add(pbar);
            photoBar.style.display = DisplayStyle.None;
            hud.Add(photoBar);

            // Bottom left: the minimap (roads around the player, the GPS route and the next stop).
            minimap = new Minimap();
            Place(minimap, left: 28, bottom: 28);
            hud.Add(minimap);

            // Bottom right: the phone.
            phone = El("ah-phone");
            phone.pickingMode = PickingMode.Position;
            Place(phone, right: 40, bottom: 24);
            phoneScreen = El("ah-screen");
            phoneScreen.pickingMode = PickingMode.Position;
            phoneScreen.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            phone.Add(phoneScreen);
            phone.style.display = phoneOpen ? DisplayStyle.Flex : DisplayStyle.None;
            hud.Add(phone);

            hud.style.display = menuOpen ? DisplayStyle.None : DisplayStyle.Flex;
            built = true;
            lastMinute = -1;
            RenderPhone();
        }

        /// A full-width strip that centres its child horizontally.
        static VisualElement Centered(float? top = null, float? bottom = null)
        {
            var strip = new VisualElement { pickingMode = PickingMode.Ignore };
            strip.style.position = Position.Absolute;
            strip.style.left = 0; strip.style.right = 0;
            if (top.HasValue) strip.style.top = top.Value;
            if (bottom.HasValue) strip.style.bottom = bottom.Value;
            strip.style.alignItems = Align.Center;
            return strip;
        }

        static VisualElement Card() => El("ah-card");

        internal static VisualElement El(params string[] classes)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        internal static Label L(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.whiteSpace = WhiteSpace.Normal;
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        static void Place(VisualElement e, float? left = null, float? right = null, float? top = null, float? bottom = null)
        {
            e.style.position = Position.Absolute;
            if (left.HasValue) e.style.left = left.Value;
            if (right.HasValue) e.style.right = right.Value;
            if (top.HasValue) e.style.top = top.Value;
            if (bottom.HasValue) e.style.bottom = bottom.Value;
        }
    }
}
