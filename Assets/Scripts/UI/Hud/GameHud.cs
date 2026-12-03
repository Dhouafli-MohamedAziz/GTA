using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tunisia.UI
{
    /// The in-game HUD (UI Toolkit, built in code): clock and weather, wallet, the current job's
    /// panel, spoken lines with subtitles, short notices, and the phone (P / gamepad Start) with
    /// its Jobs, Messages and Language apps. Everything arrives through EventBus events, so the
    /// HUD depends on no gameplay module. Replaces the old IMGUI GTA_HUD.
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHud : MonoBehaviour
    {
        // Palette: whitewashed walls, Sidi Bou Said blue, taxi yellow.
        static readonly Color Cream = new Color(1f, 0.973f, 0.925f, 0.93f);
        static readonly Color Ink = new Color(0.114f, 0.208f, 0.341f);
        static readonly Color Blue = new Color(0.16f, 0.44f, 0.64f);
        static readonly Color Yellow = new Color(0.95f, 0.76f, 0.19f);
        static readonly Color Green = new Color(0.18f, 0.55f, 0.3f);
        static readonly Color Red = new Color(0.75f, 0.22f, 0.17f);
        static readonly Color Muted = new Color(0.114f, 0.208f, 0.341f, 0.7f);

        UIDocument doc;
        VisualElement root, jobPanel, subtitleBox, toastBox, phone, phoneScreen, promptBox;
        Label objective, photoHint, walletLabel;
        VisualElement photoBar, timeBox, walletBox;
        string storyText, lastSave;
        bool photoActive, photoClean;
        Label prompt, clock, dayLine, wallet, walletDelta, jobTitle, jobObjective, jobMeter, jobHint, subSpeaker, subSpoken, subText, toast;
        float subtitleUntil, toastUntil, deltaUntil, promptUntil;
        readonly HashSet<string> achievements = new HashSet<string>();
        int lastMinute = -1;
        bool built, phoneOpen, hasWeather;
        WeatherKind weather;
        string screen = "home";
        readonly List<PhoneMessage> messages = new List<PhoneMessage>();
        readonly Dictionary<string, JobStatsChanged> jobs = new Dictionary<string, JobStatsChanged>();
        int unread;

        public bool PhoneOpen => phoneOpen;

        void OnEnable()
        {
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
            EventBus.Subscribe<GameSaved>(OnSaved);
        }

        void OnDisable()
        {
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
            EventBus.Unsubscribe<GameSaved>(OnSaved);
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
                if (minute != lastMinute)
                {
                    lastMinute = minute;
                    clock.text = Loc.Clock(now.Hour);
                    dayLine.text = Loc.Weekday(now.Weekday) + (hasWeather ? "  ·  " + Loc.Get("weather." + weather) : "");
                }
            }

            float t = Time.unscaledTime;
            subtitleBox.style.display = t < subtitleUntil && !photoActive ? DisplayStyle.Flex : DisplayStyle.None;
            toastBox.style.display = t < toastUntil && !photoClean ? DisplayStyle.Flex : DisplayStyle.None;
            promptBox.style.display = t < promptUntil && !phoneOpen && !photoActive ? DisplayStyle.Flex : DisplayStyle.None;
            walletDelta.style.opacity = Mathf.Clamp01((deltaUntil - t) / 0.6f);

            if (GameInput.PhonePressed && !photoActive) SetPhone(!phoneOpen);
        }

        // ------------------------------------------------------------------ events

        void OnWallet(WalletChanged e)
        {
            if (!built) Build();
            if (!built) return;
            wallet.text = Wallet.Format(e.Millimes);
            if (e.Delta != 0)
            {
                walletDelta.text = (e.Delta > 0 ? "+" : "-") + Wallet.Format(Mathf.Abs(e.Delta));
                walletDelta.style.color = e.Delta > 0 ? Green : Red;
                deltaUntil = Time.unscaledTime + 3f;
            }
        }

        void OnWeather(WeatherChanged e) { weather = e.Weather.kind; hasWeather = true; lastMinute = -1; }

        void OnJob(JobHudChanged e)
        {
            if (!built) return;
            jobPanel.style.display = e.Active ? DisplayStyle.Flex : DisplayStyle.None;
            if (!e.Active) return;
            jobTitle.text = e.Title;
            Set(jobObjective, e.Objective);
            Set(jobMeter, e.Meter);
            Set(jobHint, e.Hint);
        }

        void OnSubtitle(SubtitleShown e)
        {
            if (!built) return;
            subSpeaker.text = e.Speaker;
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
            prompt.text = e.Text;
            promptUntil = Time.unscaledTime + 0.25f;
        }

        void OnAchievement(AchievementUnlocked e)
        {
            achievements.Add(e.Id);
            if (!e.Silent && built) OnToast(new ToastShown { Text = Loc.Format("ach.unlocked", Loc.Get(AchievementDefs.NameKey(e.Id))), Seconds = 5f });
            if (phoneOpen) RenderPhone();
        }

        void OnSaved(GameSaved e)
        {
            lastSave = e.Clock;
            if (e.Manual && built) OnToast(new ToastShown { Text = Loc.Format("game.saved", e.Clock), Seconds = 2.5f });
            if (phoneOpen && screen == "game") RenderPhone();
        }

        void OnStory(StoryObjective e)
        {
            storyText = e.Text;
            if (built) Set(objective, storyText);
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
            if (photoActive) jobPanel.style.visibility = Visibility.Hidden; else jobPanel.style.visibility = Visibility.Visible;
            photoBar.style.display = photoActive && !photoClean ? DisplayStyle.Flex : DisplayStyle.None;
            if (!string.IsNullOrEmpty(e.Hint)) photoHint.text = e.Hint;
            if (entering) { toastUntil = 0f; subtitleUntil = 0f; }
        }

        void OnJobStats(JobStatsChanged e) { jobs[e.JobId] = e; if (phoneOpen) RenderPhone(); }

        void OnLanguage(LanguageChanged e)
        {
            lastMinute = -1;
            if (walletLabel != null) walletLabel.text = Loc.Get("hud.wallet");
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
            var header = Row();
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.marginBottom = 14;
            header.Add(Text(screen == "home" ? Loc.Get("phone.title") : Loc.Get("phone." + screen), 22, Ink, true));
            var c = WorldClock.Current;
            header.Add(Text(c != null ? Loc.Clock(c.Now.Hour) : "", 16, Muted, false));
            phoneScreen.Add(header);

            switch (screen)
            {
                case "home":
                    phoneScreen.Add(AppButton(Loc.Get("phone.jobs"), Yellow, () => Show("jobs")));
                    phoneScreen.Add(AppButton(Loc.Get("phone.messages") + (unread > 0 ? "  (" + unread + ")" : ""), Blue, () => Show("messages")));
                    phoneScreen.Add(AppButton(Loc.Get("phone.achievements") + "  " + achievements.Count + "/" + AchievementDefs.All.Length, new Color(0.55f, 0.3f, 0.55f), () => Show("achievements")));
                    phoneScreen.Add(AppButton(Loc.Get("phone.photo"), new Color(0.85f, 0.45f, 0.25f), () => { SetPhone(false); EventBus.Publish(new PhotoModeRequested()); }));
                    phoneScreen.Add(AppButton(Loc.Get("phone.language"), Green, () => Show("language")));
                    phoneScreen.Add(AppButton(Loc.Get("phone.game"), Muted, () => Show("game")));
                    break;

                case "game":
                    var g = Card();
                    g.Add(Text(Loc.Format("game.lastsave", lastSave ?? Loc.Get("game.never")), 15, Ink, true));
                    g.Add(Text(Loc.Get("game.autosave"), 13, Muted, false));
                    phoneScreen.Add(g);
                    phoneScreen.Add(AppButton(Loc.Get("game.save"), Blue, () => EventBus.Publish(new SaveRequested())));
                    phoneScreen.Add(AppButton(Loc.Get("game.new"), Red, () => Show("newgame")));
                    break;

                case "newgame":
                    var w = Card();
                    w.Add(Text(Loc.Get("game.newconfirm"), 16, Ink, true));
                    phoneScreen.Add(w);
                    phoneScreen.Add(AppButton(Loc.Get("game.yes"), Red, () => { SetPhone(false); EventBus.Publish(new SaveRequested { NewGame = true }); }));
                    phoneScreen.Add(AppButton(Loc.Get("game.no"), Muted, () => Show("game")));
                    break;

                case "jobs":
                    var card = Card();
                    card.Add(Text(Loc.Get("job.taxi.name"), 18, Ink, true));
                    card.Add(Text(Loc.Get("job.taxi.desc"), 14, Muted, false));
                    jobs.TryGetValue("taxi", out var s);
                    card.Add(Text(Loc.Format("job.taxi.stats", s.Completed, Wallet.Format(s.Earned)), 14, Blue, true));
                    phoneScreen.Add(card);
                    break;

                case "messages":
                    if (messages.Count == 0) phoneScreen.Add(Text(Loc.Get("phone.nomessages"), 14, Muted, false));
                    foreach (var m in messages)
                    {
                        var card2 = Card();
                        card2.Add(Text(Loc.Get(m.FromKey), 15, Blue, true));
                        var (spoken, sub) = Loc.Line(m.TextKey);
                        card2.Add(Text(spoken, 14, Ink, false));
                        if (sub != null) card2.Add(Text(sub, 13, Muted, false));
                        phoneScreen.Add(card2);
                    }
                    break;

                case "achievements":
                    var list = new ScrollView();
                    list.style.flexGrow = 1;
                    foreach (var id in AchievementDefs.All)
                    {
                        bool got = achievements.Contains(id);
                        var a = Card();
                        a.style.marginBottom = 6; a.style.paddingTop = 8; a.style.paddingBottom = 8;
                        a.style.opacity = got ? 1f : 0.55f;
                        a.Add(Text(got ? Loc.Get(AchievementDefs.NameKey(id)) : Loc.Get("ach.locked"), 15, got ? Ink : Muted, true));
                        a.Add(Text(got ? Loc.Get(AchievementDefs.DescKey(id)) : "", 12, Muted, false));
                        list.Add(a);
                    }
                    phoneScreen.Add(list);
                    break;

                case "language":
                    foreach (var (lang, label) in new[] { (Language.Derja, "Derja"), (Language.Fr, "Français"), (Language.En, "English") })
                    {
                        var b = AppButton((Loc.Current == lang ? "» " : "") + label, Loc.Current == lang ? Blue : Muted, () => { Loc.Set(lang); Show("language"); });
                        phoneScreen.Add(b);
                    }
                    break;
            }

            var spacer = new VisualElement(); spacer.style.flexGrow = 1; phoneScreen.Add(spacer);
            var footer = Row();
            footer.style.justifyContent = Justify.SpaceBetween;
            if (screen != "home") footer.Add(SmallButton("« " + Loc.Get("phone.back"), () => Show("home")));
            else footer.Add(new VisualElement());
            footer.Add(Text(Loc.Get("phone.close"), 12, Muted, false));
            phoneScreen.Add(footer);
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

            // Top left: time, weekday and weather.
            timeBox = Panel();
            Place(timeBox, left: 28, top: 24);
            clock = Text("--:--", 36, Ink, true);
            dayLine = Text("", 16, Muted, false);
            objective = Text("", 15, Blue, true);
            objective.style.maxWidth = 420; objective.style.marginTop = 6;
            timeBox.Add(clock); timeBox.Add(dayLine); timeBox.Add(objective);
            Set(objective, storyText);
            root.Add(timeBox);

            // Top right: wallet.
            walletBox = Panel();
            Place(walletBox, right: 28, top: 24);
            walletBox.style.alignItems = Align.FlexEnd;
            walletLabel = Text(Loc.Get("hud.wallet"), 13, Muted, false);
            walletBox.Add(walletLabel);
            wallet = Text("—", 28, Ink, true);
            walletDelta = Text("", 16, Green, true);
            walletBox.Add(wallet); walletBox.Add(walletDelta);
            root.Add(walletBox);

            // Right: the current job.
            jobPanel = Panel();
            Place(jobPanel, right: 28, top: 150);
            jobPanel.style.width = 380;
            jobPanel.style.borderLeftWidth = 6; jobPanel.style.borderLeftColor = Yellow;
            jobTitle = Text("", 20, Ink, true);
            jobObjective = Text("", 16, Ink, false);
            jobMeter = Text("", 22, Blue, true);
            jobHint = Text("", 13, Muted, false);
            jobPanel.Add(jobTitle); jobPanel.Add(jobObjective); jobPanel.Add(jobMeter); jobPanel.Add(jobHint);
            jobPanel.style.display = DisplayStyle.None;
            root.Add(jobPanel);

            // Bottom centre: spoken line with subtitle.
            subtitleBox = Panel();
            subtitleBox.style.position = Position.Absolute;
            subtitleBox.style.bottom = 48; subtitleBox.style.left = Length.Percent(20); subtitleBox.style.right = Length.Percent(20);
            subtitleBox.style.alignItems = Align.Center;
            subSpeaker = Text("", 14, Blue, true);
            subSpoken = Text("", 20, Ink, true);
            subText = Text("", 16, Muted, false);
            subSpoken.style.unityTextAlign = TextAnchor.MiddleCenter; subText.style.unityTextAlign = TextAnchor.MiddleCenter;
            subtitleBox.Add(subSpeaker); subtitleBox.Add(subSpoken); subtitleBox.Add(subText);
            subtitleBox.style.display = DisplayStyle.None;
            root.Add(subtitleBox);

            // Above the subtitles: interaction prompt ("E: hail the taxi").
            promptBox = Panel();
            promptBox.style.position = Position.Absolute;
            promptBox.style.bottom = 150; promptBox.style.left = Length.Percent(40); promptBox.style.right = Length.Percent(40);
            promptBox.style.alignItems = Align.Center;
            promptBox.style.backgroundColor = new Color(0.114f, 0.208f, 0.341f, 0.85f);
            prompt = Text("", 16, Color.white, true);
            promptBox.Add(prompt);
            promptBox.style.display = DisplayStyle.None;
            root.Add(promptBox);

            // Top centre: notices.
            toastBox = Panel();
            toastBox.style.position = Position.Absolute;
            toastBox.style.top = 24; toastBox.style.left = Length.Percent(32); toastBox.style.right = Length.Percent(32);
            toastBox.style.alignItems = Align.Center;
            toast = Text("", 17, Ink, true);
            toast.style.unityTextAlign = TextAnchor.MiddleCenter;
            toastBox.Add(toast);
            toastBox.style.display = DisplayStyle.None;
            root.Add(toastBox);

            // Bottom: photo-mode controls and the current filter.
            photoBar = Panel();
            photoBar.style.position = Position.Absolute;
            photoBar.style.bottom = 24; photoBar.style.left = Length.Percent(22); photoBar.style.right = Length.Percent(22);
            photoBar.style.alignItems = Align.Center;
            photoBar.style.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.7f);
            photoHint = Text("", 15, Color.white, false);
            photoHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            photoBar.Add(photoHint);
            photoBar.style.display = DisplayStyle.None;
            root.Add(photoBar);

            // Bottom right: the phone.
            phone = new VisualElement();
            Place(phone, right: 36, bottom: 36);
            phone.style.width = 340; phone.style.height = 600;
            phone.style.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            Radius(phone, 34);
            Pad(phone, 12);
            phoneScreen = new VisualElement();
            phoneScreen.style.flexGrow = 1;
            phoneScreen.style.backgroundColor = new Color(0.98f, 0.96f, 0.92f);
            Radius(phoneScreen, 24);
            Pad(phoneScreen, 18);
            phone.Add(phoneScreen);
            phone.style.display = phoneOpen ? DisplayStyle.Flex : DisplayStyle.None;
            root.Add(phone);

            built = true;
            lastMinute = -1;
            RenderPhone();
        }

        static VisualElement Panel()
        {
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            p.style.backgroundColor = Cream;
            Radius(p, 14);
            p.style.paddingLeft = 18; p.style.paddingRight = 18; p.style.paddingTop = 10; p.style.paddingBottom = 12;
            return p;
        }

        static VisualElement Card()
        {
            var p = new VisualElement();
            p.style.backgroundColor = Color.white;
            Radius(p, 14);
            Pad(p, 12);
            p.style.marginBottom = 10;
            return p;
        }

        static VisualElement Row()
        {
            var r = new VisualElement();
            r.style.flexDirection = FlexDirection.Row;
            r.style.alignItems = Align.Center;
            return r;
        }

        static Label Text(string text, int size, Color color, bool bold)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginTop = 1; l.style.marginBottom = 1;
            return l;
        }

        static Button AppButton(string text, Color color, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.style.height = 54;
            b.style.fontSize = 18;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.style.color = Color.white;
            b.style.backgroundColor = color;
            Radius(b, 16);
            b.style.borderTopWidth = 0; b.style.borderBottomWidth = 0; b.style.borderLeftWidth = 0; b.style.borderRightWidth = 0;
            b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginBottom = 10;
            b.style.paddingLeft = 18;
            return b;
        }

        static Button SmallButton(string text, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.style.fontSize = 14;
            b.style.color = Ink;
            b.style.backgroundColor = new Color(0.9f, 0.88f, 0.83f);
            Radius(b, 10);
            b.style.borderTopWidth = 0; b.style.borderBottomWidth = 0; b.style.borderLeftWidth = 0; b.style.borderRightWidth = 0;
            return b;
        }

        static void Place(VisualElement e, float? left = null, float? right = null, float? top = null, float? bottom = null)
        {
            e.style.position = Position.Absolute;
            if (left.HasValue) e.style.left = left.Value;
            if (right.HasValue) e.style.right = right.Value;
            if (top.HasValue) e.style.top = top.Value;
            if (bottom.HasValue) e.style.bottom = bottom.Value;
        }

        static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        static void Pad(VisualElement e, float p)
        {
            e.style.paddingLeft = p; e.style.paddingRight = p; e.style.paddingTop = p; e.style.paddingBottom = p;
        }
    }
}
