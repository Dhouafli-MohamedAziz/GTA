using System;
using System.IO;
using Tunisia.Core;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tunisia.Game.Photo
{
    /// A photo was taken: in which light, and which postcard it made (null if none).
    public struct PhotoTaken : IGameEvent { public PhotoLight Light; public string PostcardId; public string Path; }

    /// Photo mode (F2, or the phone's camera app): time stops, the HUD goes away, and a free camera
    /// floats near the player. Five filters; Space takes the picture into Photos/ under the save
    /// folder. A landmark framed in its light (Postcards) becomes a collected postcard.
    public sealed class PhotoMode : MonoBehaviour
    {
        public float range = 25f;          // how far the camera may wander from the player
        public float moveSpeed = 6f;
        public float lookSpeed = 0.12f;

        static readonly string[] Filters = { "natural", "golden", "sepia", "sidibou", "noir" };

        public bool Active { get; private set; }
        public int Filter { get; private set; }

        ThirdPersonPlayer player;
        Camera cam;
        Volume volume;
        VolumeProfile profile;
        ColorAdjustments color;
        Vignette vignette;
        float savedTimeScale, savedFov, yaw, pitch;
        bool savedLock, playerWasEnabled;
        int cleanFrames;

        void OnEnable() => EventBus.Subscribe<PhotoModeRequested>(OnRequested);
        void OnDisable() { EventBus.Unsubscribe<PhotoModeRequested>(OnRequested); if (Active) Exit(); }

        void OnRequested(PhotoModeRequested e) { if (!Active) Enter(); }

        void Start()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            color = profile.Add<ColorAdjustments>(true);
            vignette = profile.Add<Vignette>(true);
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.sharedProfile = profile;
            volume.weight = 0f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (!Active)
            {
                if (kb != null && kb.f2Key.wasPressedThisFrame && !GameFlow.MenuOpen) Enter();
                return;
            }

            if (cleanFrames > 0 && --cleanFrames == 0) Publish(false);

            bool exit = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.f2Key.wasPressedThisFrame)) ||
                        (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (exit) { Exit(); return; }

            float dt = Time.unscaledDeltaTime;
            Vector2 look = Vector2.zero;
            if (Mouse.current != null) look += Mouse.current.delta.ReadValue() * lookSpeed;
            if (pad != null) look += pad.rightStick.ReadValue() * 120f * dt;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector2 move = GameInput.Move;
            Vector3 p = cam.transform.position + (cam.transform.forward * move.y + cam.transform.right * move.x) * moveSpeed * dt;
            Vector3 anchor = player != null ? player.transform.position + Vector3.up * 1.6f : p;
            Vector3 off = p - anchor;
            if (off.magnitude > range) p = anchor + off.normalized * range;
            p.y = Mathf.Max(p.y, 0.4f);
            cam.transform.position = p;

            float zoom = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (pad != null) zoom += (pad.leftTrigger.ReadValue() - pad.rightTrigger.ReadValue()) * 4f;
            if (zoom != 0f) cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - Mathf.Sign(zoom) * 2f, 15f, 80f);

            if ((kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                SetFilter((Filter + 1) % Filters.Length);

            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
                (pad != null && pad.buttonSouth.wasPressedThisFrame))
                Shoot();
        }

        public void Enter()
        {
            if (Active) return;
            cam = Camera.main;
            if (cam == null) return;
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            Active = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            savedFov = cam.fieldOfView;
            if (player != null)
            {
                playerWasEnabled = player.enabled;
                savedLock = player.isInputLocked;
                player.isInputLocked = true;
                player.enabled = false;   // stop it driving the camera
            }
            var e = cam.transform.eulerAngles;
            yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
            SetFilter(Filter);
            Publish(false);
        }

        public void Exit()
        {
            if (!Active) return;
            Active = false;
            Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
            if (cam != null) cam.fieldOfView = savedFov;
            if (player != null) { player.enabled = playerWasEnabled; player.isInputLocked = savedLock; }
            if (volume != null) volume.weight = 0f;
            cleanFrames = 0;
            EventBus.Publish(new PhotoModeChanged { Active = false });
        }

        public void SetFilter(int i)
        {
            Filter = i;
            if (color == null) return;
            string f = Filters[i];
            volume.weight = f == "natural" ? 0f : 1f;
            color.postExposure.Override(f == "golden" ? 0.15f : 0f);
            color.contrast.Override(f == "noir" ? 25f : f == "sepia" ? 10f : 5f);
            color.saturation.Override(f == "noir" ? -100f : f == "sepia" ? -75f : f == "golden" ? 10f : 15f);
            color.colorFilter.Override(f == "golden" ? new Color(1f, 0.9f, 0.74f) : f == "sepia" ? new Color(1f, 0.87f, 0.68f) : f == "sidibou" ? new Color(0.86f, 0.95f, 1f) : Color.white);
            vignette.intensity.Override(f == "noir" || f == "sepia" ? 0.35f : 0.22f);
            if (Active) Publish(false);
        }

        void Publish(bool clean) => EventBus.Publish(new PhotoModeChanged
        {
            Active = Active,
            Clean = clean,
            Hint = Loc.Get("photo.controls") + "\n" + Loc.Format("photo.filter", Loc.Get("photo.filter." + Filters[Filter])),
        });

        /// Takes the picture: hides the HUD for this frame, saves the PNG, and checks for a postcard.
        public PhotoTaken Shoot()
        {
            Publish(true);
            cleanFrames = 2;
            string dir = Path.Combine(Application.persistentDataPath, "Photos");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "ahla_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
            ScreenCapture.CaptureScreenshot(path);
            SoundCue.Play("shutter");

            var clock = WorldClock.Current;
            var light = clock != null ? Postcards.LightAt(clock.Now.Hour, clock.Now.Sunrise, clock.Now.Sunset) : PhotoLight.Day;
            var taken = new PhotoTaken { Light = light, Path = path };
            int i = Postcards.Match(Targets(), cam.transform.position, cam.transform.forward, cam.fieldOfView, light);
            if (i >= 0)
            {
                var def = Postcards.All[i];
                taken.PostcardId = def.id;
                GameState.Collectibles.Add("postcard." + def.id);
                int got = 0;
                foreach (var d in Postcards.All) if (GameState.Collectibles.Contains("postcard." + d.id)) got++;
                Speech.Toast(Loc.Format("postcard.found", Loc.Get(def.NameKey), got), 4f);
                if (got >= Postcards.All.Length) Achievements.Unlock("postcards_5");
            }
            else Speech.Toast(Loc.Get("photo.saved"), 2f);
            EventBus.Publish(taken);
            return taken;
        }

        /// Where each postcard's landmark stands: the nearest place of its kind to the Clock Tower.
        public static Vector3?[] Targets()
        {
            var t = new Vector3?[Postcards.All.Length];
            var db = CityPoiRegistry.Database;
            for (int i = 0; i < t.Length; i++)
            {
                var poi = db != null ? db.Nearest(Postcards.All[i].place, Vector3.zero) : null;
                // The building's centre when it has one (the Clock Tower's is the world origin).
                if (poi != null) t[i] = (poi.center - poi.position).sqrMagnitude < 150f * 150f ? poi.center : poi.position;
                else if (Postcards.All[i].place == PoiType.Landmark) t[i] = Vector3.zero;   // the Clock Tower is the origin
            }
            return t;
        }

        void OnDestroy() { if (profile != null) Destroy(profile); }
    }
}
