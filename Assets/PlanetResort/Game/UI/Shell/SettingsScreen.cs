using System;
using UnityEngine;
using UnityEngine.UI;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Settings. Every control writes its field and applies it on the spot; there is no Save button and
    /// nothing to confirm. Sliders move in 5% steps so dragging one does not hammer the preferences file.
    /// </summary>
    public sealed class SettingsScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        const int VolumeSteps = 20;
        const float TextMin = 0.85f, TextStep = 0.05f;
        const int TextSteps = 10; // 85% .. 135%

        Slider master, music, effects, ambience, textSize;
        Text masterValue, musicValue, effectsValue, ambienceValue, textValue;
        ShellSegmented quality, frameRate, rotation;
        UIToggle batterySaver, autoBattery, idleSaver, snap, confirmDemolish, vibration, leftHanded, colourBlind, reduceMotion, captions, eventPopups, challenges;
        Text readout, saveStatus, saveWarning, playTime, purchaseStatus;
        UIButton firstClassButton, privacyButton;
        ScrollRect scroll;
        float tick;

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 980f, 1640f);
            ShellKit.Header(card, "Settings", Hide);
            scroll = ShellKit.BodyScroll(card, out RectTransform list);
            Settings s = App.Settings;

            // ---- Sound
            ShellKit.SectionTitle(list, "Sound", "volume_up");
            RectTransform sound = ShellKit.Group(list);
            master = VolumeRow(sound, "Everything", "graphic_eq", s.MasterVolume, out masterValue, v => App.Settings.MasterVolume = v);
            music = VolumeRow(sound, "Music", "music_note", s.MusicVolume, out musicValue, v => App.Settings.MusicVolume = v);
            effects = VolumeRow(sound, "Sound effects", "touch_app", s.SfxVolume, out effectsValue, v => { App.Settings.SfxVolume = v; Audio.Play(Sfx.Pop, 0.7f); });
            ambience = VolumeRow(sound, "Waves, wind and crowds", "waves", s.AmbienceVolume, out ambienceValue, v => App.Settings.AmbienceVolume = v);

            // ---- Graphics
            ShellKit.SectionTitle(list, "Graphics", "auto_awesome");
            RectTransform gfx = ShellKit.Group(list);
            UI.Label(gfx, "Detail", UITheme.Body);
            quality = ShellSegmented.Create(gfx, new[] { "Auto", "Low", "Medium", "High" }, (int)s.Quality, i =>
            {
                App.Settings.Quality = (QualityTier)Mathf.Clamp(i, 0, 3);
                Commit();
            });
            Hint(gfx, "Auto keeps things smooth by itself and never thins out the crowds unless it really has to.");
            UI.Label(gfx, "Frame rate", UITheme.Body);
            frameRate = ShellSegmented.Create(gfx, new[] { "30 fps", "60 fps" }, s.TargetFps >= 60 ? 1 : 0, i =>
            {
                App.Settings.TargetFps = i == 1 ? 60 : 30;
                Commit();
            });
            batterySaver = UI.Toggle(gfx, "Battery saver", s.BatterySaver, v => { App.Settings.BatterySaver = v; Commit(); });
            Hint(gfx, "30 fps and a slightly softer picture. Cooler phone, longer holiday.");
            autoBattery = UI.Toggle(gfx, "Switch it on when the phone saves power", s.AutoBatterySaver, v => { App.Settings.AutoBatterySaver = v; Commit(); });
            Hint(gfx, "Below 20% battery, or while the phone's own power saver or Low Power Mode is on.");
            idleSaver = UI.Toggle(gfx, "Rest when idle", s.IdleSaver, v => { App.Settings.IdleSaver = v; Commit(); });
            Hint(gfx, "Nobody touching the screen? 30 fps after " + Mathf.RoundToInt(Ergonomics.IdleFpsAfter) + " seconds, and after "
                + Mathf.RoundToInt(Ergonomics.IdleSleepAfter / 60f) + " minutes the screen may sleep as usual. One tap wakes everything.");
            RectTransform meter = UI.HStack(gfx, "Readout", 12f, 0f, TextAnchor.MiddleLeft);
            UI.Icon(meter, "speed", 36, UITheme.InkSoft).Size(36f, 36f);
            readout = UI.Line(meter, "", UITheme.Small, UITheme.InkSoft);

            // ---- Controls
            ShellKit.SectionTitle(list, "Controls", "touch_app");
            RectTransform controls = ShellKit.Group(list);
            snap = UI.Toggle(controls, "Snap to neighbours by default", s.SnapByDefault, v =>
            {
                App.Settings.SnapByDefault = v;
                if (App.Session != null && App.Session.Build != null) App.Session.Build.Snap = v;
                Commit();
            });
            confirmDemolish = UI.Toggle(controls, "Confirm before demolishing", s.ConfirmDemolish, v => { App.Settings.ConfirmDemolish = v; Commit(); });
            vibration = UI.Toggle(controls, "Vibration", s.Haptics, v =>
            {
                App.Settings.Haptics = v;
                Commit();
                if (v) Haptics.Light();
            });
            leftHanded = UI.Toggle(controls, "Left-handed layout", s.LeftHanded, v => { App.Settings.LeftHanded = v; Commit(); });
            UI.Label(controls, "Screen rotation", UITheme.Body);
            rotation = ShellSegmented.Create(controls, new[] { "Auto", "Portrait", "Landscape" }, (int)s.Rotation, i =>
            {
                App.Settings.Rotation = (RotationLock)Mathf.Clamp(i, 0, 2);
                Commit();
            });
            Hint(controls, "Lock it to play lying down without the planet spinning round.");

            // ---- Pace
            ShellKit.SectionTitle(list, "Pace", "notifications");
            RectTransform pace = ShellKit.Group(list);
            eventPopups = UI.Toggle(pace, "Story events pop up", s.EventPopups, v => { App.Settings.EventPopups = v; Commit(); });
            Hint(pace, "Off: events wait in a banner until you tap Decide. Ignored ones pass quietly.");
            challenges = UI.Toggle(pace, "Board challenges", s.Challenges, v => { App.Settings.Challenges = v; Commit(); });
            Hint(pace, "Optional timed goals for bonus cash. Turning them down never costs a thing.");

            // ---- Accessibility
            ShellKit.SectionTitle(list, "Accessibility", "accessibility_new");
            RectTransform access = ShellKit.Group(list);
            RectTransform head = UI.HStack(access, "Text size", 12f, 0f, TextAnchor.MiddleLeft);
            UI.Icon(head, "text_fields", 40, UITheme.InkSoft).Size(40f, 40f);
            UI.Line(head, "Text size", UITheme.Body).Size(-1f, -1f, 1f);
            textValue = UI.Line(head, "", UITheme.Small, UITheme.InkSoft, true, TextAnchor.MiddleRight);
            textSize = UI.Slider(access, 0f, TextSteps, TextToStep(s.TextScale), v =>
            {
                App.Settings.TextScale = TextMin + Mathf.RoundToInt(v) * TextStep;
                App.Settings.TextScaleCustom = true;
                textValue.text = Percent(App.Settings.TextScale);
                Commit();
            }, UITheme.Coral);
            textSize.wholeNumbers = true;
            UI.Label(access, "The quick brown alien jumps over the lazy sun lounger.", UITheme.Body, UITheme.InkSoft);
            Hint(access, "Starts at your phone's own text size, until you move the slider.");
            UI.Divider(access);
            colourBlind = UI.Toggle(access, "Colour-blind friendly build colours", s.ColourBlind, v => { App.Settings.ColourBlind = v; Commit(); });
            reduceMotion = UI.Toggle(access, "Reduce motion", s.ReduceMotion, v => { App.Settings.ReduceMotion = v; Commit(); });
            captions = UI.Toggle(access, "Radio captions", s.RadioCaptions, v => { App.Settings.RadioCaptions = v; Commit(); });

            // ---- Game
            ShellKit.SectionTitle(list, "Game", "sports_esports");
            RectTransform game = ShellKit.Group(list, null, 24f, 16f);
            RectTransform saveRow = UI.HStack(game, "Save", 14f, 0f, TextAnchor.MiddleLeft);
            UI.Icon(saveRow, "save", 40, UITheme.InkSoft).Size(40f, 40f);
            saveStatus = UI.Label(saveRow, "", UITheme.Body);
            saveStatus.Size(-1f, -1f, 1f);
            ShellKit.SoftButton(saveRow, "Save now", null, SaveNow, 84f).Size(250f);
            saveWarning = UI.Label(game, "The last save did not reach storage. Free up a little space, then tap Save now.", UITheme.Small, UITheme.Danger);
            Hint(game, "The game also saves by itself every " + Mathf.RoundToInt(SaveService.AutosaveInterval) + " seconds and whenever you leave.");
            ShellKit.SoftButton(game, "Replay the tutorial", "school", ReplayTutorial);
            playTime = UI.Label(game, "", UITheme.Small, UITheme.InkSoft, false, TextAnchor.MiddleCenter);

            // ---- Purchases & privacy
            ShellKit.SectionTitle(list, "Purchases & privacy", "workspace_premium");
            RectTransform buying = ShellKit.Group(list, null, 24f, 14f);
            purchaseStatus = UI.Label(buying, "", UITheme.Body, UITheme.Ink);
            firstClassButton = UI.Button(buying, "About First Class", "workspace_premium", ButtonStyle.Sun, () => ShellUI.OpenFirstClass(), 92f);
            ShellKit.SoftButton(buying, "Restore purchases", "restore", RestorePurchases, 92f);
            privacyButton = ShellKit.SoftButton(buying, "Advert privacy choices", "privacy_tip", () => App.Store?.ShowPrivacyOptions?.Invoke(), 92f);
            Hint(buying, "Bought something on another device? Restore purchases brings it back here.");

            // ---- About
            ShellKit.SectionTitle(list, "About", "info");
            RectTransform about = ShellKit.Group(list, null, 24f, 14f);
            UI.Label(about, "Planet Resort " + Application.version, UITheme.Body, UITheme.Ink, true);
            UI.Label(about, "Built with care, sunscreen and an unreasonable number of palm trees. No tourists were harmed, although several were mildly inconvenienced.",
                UITheme.Small, UITheme.InkSoft);
            UI.Divider(about);
            UI.Label(about, "Open-source notices", UITheme.Body, UITheme.Ink, true);
            UI.Label(about, "Fredoka typeface © The Fredoka Project Authors, used under the SIL Open Font License 1.1.", UITheme.Small, UITheme.InkSoft);
            UI.Label(about, "Material Icons by Google, used under the Apache License 2.0.", UITheme.Small, UITheme.InkSoft);
            RectTransform licences = UI.HStack(about, "Licences", 14f, 0f, TextAnchor.MiddleCenter);
            ShellKit.SoftButton(licences, "Font licence", "description", () => ShowLicence("SIL Open Font License 1.1", "Fonts/OFL-Fredoka"), 84f).Size(-1f, -1f, 1f);
            ShellKit.SoftButton(licences, "Icon licence", "description", () => ShowLicence("Apache License 2.0", "Fonts/LICENSE-MaterialIcons"), 84f).Size(-1f, -1f, 1f);
            UI.Divider(about);
            UI.Label(about, "Made with Unity. Unity is a trademark of Unity Technologies; Planet Resort is not sponsored by or affiliated with Unity Technologies.",
                UITheme.Small, UITheme.InkSoft);
            UI.Spacer(list, 0f, 8f);
        }

        // ------------------------------------------------------------------ rows

        static void Commit() { App.Settings.Apply(); }

        static string Percent(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }
        static int TextToStep(float scale) { return Mathf.Clamp(Mathf.RoundToInt((scale - TextMin) / TextStep), 0, TextSteps); }

        static void Hint(Transform parent, string text) { UI.Label(parent, text, UITheme.Small, UITheme.InkSoft); }

        static Slider VolumeRow(Transform parent, string label, string icon, float value, out Text valueText, Action<float> write)
        {
            RectTransform row = UI.VStack(parent, "Volume " + label, 0f, 0f);
            RectTransform head = UI.HStack(row, "Head", 12f, 0f, TextAnchor.MiddleLeft);
            UI.Icon(head, icon, 40, UITheme.InkSoft).Size(40f, 40f);
            UI.Line(head, label, UITheme.Body).Size(-1f, -1f, 1f);
            Text shown = valueText = UI.Line(head, Percent(value), UITheme.Small, UITheme.InkSoft, true, TextAnchor.MiddleRight);
            Slider slider = UI.Slider(row, 0f, VolumeSteps, Mathf.Round(value * VolumeSteps), v =>
            {
                float volume = Mathf.Clamp01(v / VolumeSteps);
                shown.text = Percent(volume);
                write(volume);
                Commit();
            });
            slider.wholeNumbers = true;
            return slider;
        }

        // ------------------------------------------------------------------ live state

        protected override void OnShow()
        {
            // Other screens (and the HUD) can change settings too, so re-read everything each time.
            Settings s = App.Settings;
            SetVolume(master, masterValue, s.MasterVolume);
            SetVolume(music, musicValue, s.MusicVolume);
            SetVolume(effects, effectsValue, s.SfxVolume);
            SetVolume(ambience, ambienceValue, s.AmbienceVolume);
            quality.Set((int)s.Quality);
            frameRate.Set(s.TargetFps >= 60 ? 1 : 0);
            batterySaver.Set(s.BatterySaver); autoBattery.Set(s.AutoBatterySaver); idleSaver.Set(s.IdleSaver);
            rotation.Set((int)s.Rotation);
            snap.Set(s.SnapByDefault); confirmDemolish.Set(s.ConfirmDemolish); vibration.Set(s.Haptics); leftHanded.Set(s.LeftHanded);
            textSize.SetValueWithoutNotify(TextToStep(s.TextScale));
            textValue.text = Percent(s.TextScale);
            colourBlind.Set(s.ColourBlind); reduceMotion.Set(s.ReduceMotion); captions.Set(s.RadioCaptions);
            eventPopups.Set(s.EventPopups); challenges.Set(s.Challenges);
            scroll.verticalNormalizedPosition = 1f;
            tick = 0f;
            RefreshPurchases();
            RefreshLive();
        }

        void RefreshPurchases()
        {
            Monetisation store = App.Store;
            bool first = store != null && store.HasFirstClass;
            purchaseStatus.text = first ? "You fly First Class: every planet, sandbox, every style and no adverts."
                : store != null && store.AdsRemoved ? "Supporter Pass: no adverts. First Class adds every planet, sandbox and more."
                : "Free game: " + FirstClass.FreePlanets.Length + " planets, with adverts.";
            firstClassButton.SetLabel(first ? "Your First Class perks" : "About First Class");
            // UMP (and similar consent tools) require a way back to the privacy form wherever it applies.
            bool privacy = store != null && !store.AdsRemoved && store.ShowPrivacyOptions != null && (store.PrivacyOptionsRequired == null || store.PrivacyOptionsRequired());
            privacyButton.gameObject.SetActive(privacy);
        }

        void RestorePurchases()
        {
            Monetisation store = App.Store;
            if (store == null || !store.StoreAvailable)
            {
                ShellToast.Show("The store is not available right now. Anything you own is kept on this device.", "info", 3.5f);
                return;
            }
            store.RestorePurchases(() =>
            {
                ShellToast.Show("Purchases checked and restored.", "restore", 3f);
                if (this != null && IsOpen) RefreshPurchases();
            });
        }

        static void SetVolume(Slider slider, Text label, float value)
        {
            slider.SetValueWithoutNotify(Mathf.Round(value * VolumeSteps));
            label.text = Percent(value);
        }

        void Update()
        {
            tick += Time.unscaledDeltaTime;
            if (tick < 0.5f) return;
            tick = 0f;
            RefreshLive();
        }

        void RefreshLive()
        {
            QualityManager q = App.Quality;
            if (q != null)
            {
                int fps = Mathf.RoundToInt(1000f / Mathf.Max(1f, q.AverageFrameMs));
                string tier = q.ActiveTier.ToString().ToLowerInvariant();
                string text = fps + " fps · " + tier + " detail";
                if (App.Settings.Quality == QualityTier.Auto) text += " (auto)";
                if (q.BatterySaverActive || App.Settings.BatterySaver) text += " · battery saver on";
                readout.text = text;
            }

            SaveService saves = App.Saves;
            float since = saves.SecondsSinceSave;
            if (since < 5f) saveStatus.text = "Saved just now";
            else if (since < 90f) saveStatus.text = "Saved " + Mathf.FloorToInt(since) + " seconds ago";
            else saveStatus.text = "Saved " + Mathf.FloorToInt(since / 60f) + " minutes ago";
            if (saveWarning.gameObject.activeSelf != saves.LastWriteFailed) saveWarning.gameObject.SetActive(saves.LastWriteFailed);
            if (saves.LastWriteFailed) saveStatus.text = "Not saved";

            double seconds = saves.Game.playSeconds;
            int hours = (int)(seconds / 3600.0), minutes = (int)(seconds / 60.0) % 60;
            playTime.text = hours > 0
                ? "Time on holiday so far: " + hours + " h " + minutes + " min"
                : "Time on holiday so far: " + Mathf.Max(1, minutes) + " min";
        }

        // ------------------------------------------------------------------ actions

        void SaveNow()
        {
            if (App.Session != null && App.Session.Ready) App.Saves.Capture(App.Session);
            else App.Saves.SaveNow();
            if (App.Saves.LastWriteFailed)
            {
                Audio.Play(Sfx.Error);
                ShellToast.Show("Saving failed. Is the device out of space?", "error_outline", 4f);
            }
            else
            {
                Haptics.Light();
                ShellToast.Show("Saved. Every last deckchair.", "save");
            }
            RefreshLive();
        }

        void ReplayTutorial()
        {
            Dialogs.Confirm("Replay the tutorial?",
                "The friendly walkthrough will greet you again the next time you start playing. Nothing you have built is affected.",
                "Replay it", () =>
                {
                    App.Saves.Game.tutorialDone = false;
                    App.Saves.SaveNow();
                    ShellToast.Show(App.State == AppState.Playing
                        ? "Done. The tutorial starts the next time you come back from the main menu."
                        : "Done. The tutorial starts when you next press Play.", "school", 3.5f);
                    RefreshLive();
                }, false, "Not now", "school");
        }

        void ShowLicence(string title, string resource)
        {
            TextAsset asset = Resources.Load<TextAsset>(resource);
            if (asset == null || string.IsNullOrEmpty(asset.text))
            {
                Dialogs.Info(title, "The full licence text ships with the game files, but it could not be opened just now.", null, null, "description");
                return;
            }
            ShellUI.ShowDocument(title, asset.text);
        }
    }

    /// <summary>Scrollable plain-text viewer (licences). Text is split into paragraphs so no single label gets huge.</summary>
    public sealed class DocumentScreen : UIScreen
    {
        public override ScreenKind Kind => ScreenKind.Modal;

        Text title;
        RectTransform list;
        ScrollRect scroll;
        string pendingTitle, pendingText;

        public void Open(string heading, string text)
        {
            pendingTitle = heading; pendingText = text;
            Show();
        }

        protected override void Build()
        {
            RectTransform card = ShellKit.ModalCard(Content, Root, 980f, 1640f);
            title = ShellKit.Header(card, "", Hide);
            scroll = ShellKit.BodyScroll(card, out list, 18f, 36f);
        }

        protected override void OnShow()
        {
            title.text = pendingTitle ?? "";
            ShellKit.Clear(list);
            string text = (pendingText ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            foreach (string block in text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                // Licence files are hard-wrapped for terminals; re-flow each paragraph to the width of the card.
                string paragraph = System.Text.RegularExpressions.Regex.Replace(block, @"\s*\n\s*", " ").Trim();
                if (paragraph.Length == 0) continue;
                // Very long paragraphs are split so each label stays far below the text mesh limit.
                while (paragraph.Length > 3000)
                {
                    int cut = paragraph.LastIndexOf(' ', 3000);
                    if (cut <= 0) cut = 3000;
                    Add(paragraph.Substring(0, cut));
                    paragraph = paragraph.Substring(cut).TrimStart();
                }
                Add(paragraph);
            }
            scroll.verticalNormalizedPosition = 1f;
        }

        void Add(string paragraph)
        {
            Text t = UI.Label(list, paragraph, UITheme.Tiny, UITheme.InkSoft, false, TextAnchor.UpperLeft);
            t.supportRichText = false;
        }
    }
}
