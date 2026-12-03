using UnityEngine;
using Tunisia.Vehicles;

namespace Tunisia.UI
{
    /// <summary>
    /// Full GTA Vice City / San Andreas style on-screen HUD.
    /// Renders entirely via OnGUI:
    /// - Circular radar mini-map with player heading and Clock Tower / vehicle blips
    /// - Wanted level stars (1 to 6 stars)
    /// - Classic GTA green cash counter ($00035000)
    /// - Health bar (green) & Armor bar (blue)
    /// - Clock / In-game time display
    /// - Active weapon slot (Tennis Racket / Fists)
    /// - District notification banners ("AVENUE HABIB BOURGUIBA")
    /// - Vehicle carjack & driving interaction prompts
    /// </summary>
    public class GTA_HUD : MonoBehaviour
    {
        [Header("Player & Vehicle Status")]
        public float health = 100f;
        public float maxHealth = 100f;
        public float armor = 75f;
        public float maxArmor = 100f;
        public int cash = 35000;
        public int wantedStars = 1;
        public string currentDistrict = "AVENUE HABIB BOURGUIBA";
        public string weaponName = "TENNIS RACKET";

        private ThirdPersonPlayer player;
        private Texture2D texWhite;
        private Texture2D texRadarBg;
        private float districtBannerTimer = 5.0f;
        private string lastDistrict = "";

        void Awake()
        {
            player = FindAnyObjectByType<ThirdPersonPlayer>();
            texWhite = new Texture2D(1, 1);
            texWhite.SetPixel(0, 0, Color.white);
            texWhite.Apply();

            // Generate circular radar texture
            int rSize = 128;
            texRadarBg = new Texture2D(rSize, rSize, TextureFormat.RGBA32, false);
            float radius = rSize * 0.48f;
            Vector2 center = new Vector2(rSize * 0.5f, rSize * 0.5f);
            for (int y = 0; y < rSize; y++)
            {
                for (int x = 0; x < rSize; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d > radius)
                    {
                        texRadarBg.SetPixel(x, y, Color.clear);
                    }
                    else if (d > radius - 3.5f)
                    {
                        texRadarBg.SetPixel(x, y, new Color(0.85f, 0.85f, 0.85f, 0.95f)); // Outer border ring
                    }
                    else
                    {
                        texRadarBg.SetPixel(x, y, new Color(0.08f, 0.12f, 0.16f, 0.88f)); // Dark radar interior
                    }
                }
            }
            texRadarBg.Apply();
        }

        void Update()
        {
            if (player == null) player = FindAnyObjectByType<ThirdPersonPlayer>();

            if (player != null)
            {
                // Determine active district by coordinate
                string district = (player.transform.position.x > -40f)
                    ? "PLACE DU 14-JANVIER (CLOCK TOWER)"
                    : "AVENUE HABIB BOURGUIBA";

                if (district != lastDistrict)
                {
                    lastDistrict = district;
                    currentDistrict = district;
                    districtBannerTimer = 5.0f;
                }
            }

            if (districtBannerTimer > 0f) districtBannerTimer -= Time.deltaTime;

        }

        void OnGUI()
        {
            DrawTopRightStatusHUD();
            DrawRadarMiniMap();
            DrawDistrictBanner();
            DrawVehiclePrompt();
        }

        // -------------------------------------------------------------------------
        // 1. TOP-RIGHT GTA STATUS BARS, STARS, CASH & CLOCK
        // -------------------------------------------------------------------------
        private void DrawTopRightStatusHUD()
        {
            float sw = Screen.width;
            float startX = sw - 230f;
            float startY = 24f;

            // Clock Time (Vice City orange/white)
            GUIStyle timeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            timeStyle.normal.textColor = new Color(0.96f, 0.94f, 0.90f);
            GUI.Label(new Rect(startX - 80f, startY, 70f, 28f), "17:45", timeStyle);

            // Weapon Slot Box
            Rect weaponBox = new Rect(startX + 120f, startY, 95f, 55f);
            DrawBox(weaponBox, new Color(0.08f, 0.08f, 0.10f, 0.80f));
            DrawBorder(weaponBox, 2, new Color(0.80f, 0.80f, 0.80f, 0.85f));

            GUIStyle weaponStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            weaponStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(weaponBox.x, weaponBox.y + 6f, weaponBox.width, 22f), weaponName, weaponStyle);

            GUIStyle ammoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            ammoStyle.normal.textColor = new Color(0.95f, 0.80f, 0.10f);
            GUI.Label(new Rect(weaponBox.x, weaponBox.y + 26f, weaponBox.width, 24f), "8", ammoStyle); // Infinity

            // Health Bar (Thick Green Bar)
            float barW = 105f;
            float barH = 14f;
            Rect healthBg = new Rect(startX, startY + 4f, barW, barH);
            DrawBox(healthBg, new Color(0.35f, 0.05f, 0.05f, 0.85f)); // Dark red backing
            float healthPct = Mathf.Clamp01(health / maxHealth);
            DrawBox(new Rect(healthBg.x, healthBg.y, barW * healthPct, barH), new Color(0.20f, 0.85f, 0.25f, 0.95f)); // Bright green
            DrawBorder(healthBg, 1, Color.black);

            // Armor Bar (Thick Blue Bar)
            Rect armorBg = new Rect(startX, startY + 22f, barW, barH);
            DrawBox(armorBg, new Color(0.05f, 0.20f, 0.35f, 0.85f));
            float armorPct = Mathf.Clamp01(armor / maxArmor);
            DrawBox(new Rect(armorBg.x, armorBg.y, barW * armorPct, barH), new Color(0.25f, 0.70f, 0.95f, 0.95f)); // Bright blue
            DrawBorder(armorBg, 1, Color.black);

            // Classic GTA Green Cash Counter ($00035000)
            GUIStyle cashStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            cashStyle.normal.textColor = new Color(0.25f, 0.88f, 0.35f); // GTA green
            string cashText = "$" + cash.ToString("D8");
            // Drop shadow for cash
            GUIStyle cashShadow = new GUIStyle(cashStyle);
            cashShadow.normal.textColor = Color.black;
            GUI.Label(new Rect(startX - 98f, startY + 42f, 210f, 32f), cashText, cashShadow);
            GUI.Label(new Rect(startX - 100f, startY + 40f, 210f, 32f), cashText, cashStyle);

            // Wanted Stars (6 Stars)
            float starStartX = startX;
            float starY = startY + 76f;
            for (int i = 0; i < 6; i++)
            {
                GUIStyle starStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                bool isActive = i < wantedStars;
                starStyle.normal.textColor = isActive ? new Color(0.98f, 0.82f, 0.12f) : new Color(0.35f, 0.35f, 0.35f, 0.5f);
                GUI.Label(new Rect(starStartX + (i * 18f), starY, 18f, 22f), "*", starStyle);
            }
        }

        // -------------------------------------------------------------------------
        // 2. RADAR MINI-MAP (BOTTOM-LEFT)
        // -------------------------------------------------------------------------
        private void DrawRadarMiniMap()
        {
            float radarSize = 150f;
            float radarX = 30f;
            float radarY = Screen.height - radarSize - 30f;
            Rect radarRect = new Rect(radarX, radarY, radarSize, radarSize);

            // Draw Circular Radar Dish
            if (texRadarBg != null)
            {
                GUI.DrawTexture(radarRect, texRadarBg);
            }

            Vector2 radarCenter = new Vector2(radarRect.x + radarSize * 0.5f, radarRect.y + radarSize * 0.5f);

            // North indicator 'N' at top of rim
            GUIStyle nStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            nStyle.normal.textColor = new Color(0.92f, 0.25f, 0.25f);
            GUI.Label(new Rect(radarCenter.x - 10f, radarRect.y + 4f, 20f, 16f), "N", nStyle);

            if (player == null) return;

            // Player Forward Arrow in center of radar
            float playerRot = player.transform.eulerAngles.y;
            GUIStyle arrowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            arrowStyle.normal.textColor = new Color(0.98f, 0.45f, 0.15f); // Orange player blip
            GUI.Label(new Rect(radarCenter.x - 12f, radarCenter.y - 12f, 24f, 24f), "^", arrowStyle);

            // Clock Tower Landmark Blip (Yellow Star / Diamond)
            // Clock Tower is at (0, 0, 0)
            Vector3 playerPos = player.transform.position;
            Vector2 deltaToClock = new Vector2(0f - playerPos.x, 0f - playerPos.z);
            float mapScale = 0.55f; // pixels per world meter
            Vector2 clockScreenOffset = new Vector2(deltaToClock.x * mapScale, -deltaToClock.y * mapScale);
            if (clockScreenOffset.magnitude < (radarSize * 0.42f))
            {
                Vector2 clockBlipPos = radarCenter + clockScreenOffset;
                GUIStyle clockBlipStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                clockBlipStyle.normal.textColor = new Color(0.98f, 0.88f, 0.15f);
                GUI.Label(new Rect(clockBlipPos.x - 10f, clockBlipPos.y - 10f, 20f, 20f), "T", clockBlipStyle);
            }

            // Vehicle Blips (Small dots for nearby cars)
            var cars = FindObjectsByType<GTADriveableCar>(FindObjectsSortMode.None);
            foreach (var c in cars)
            {
                if (c == null) continue;
                Vector2 carDelta = new Vector2(c.transform.position.x - playerPos.x, c.transform.position.z - playerPos.z);
                Vector2 carScreenOffset = new Vector2(carDelta.x * mapScale, -carDelta.y * mapScale);
                if (carScreenOffset.magnitude < (radarSize * 0.40f) && carScreenOffset.magnitude > 4f)
                {
                    Vector2 blipPos = radarCenter + carScreenOffset;
                    DrawBox(new Rect(blipPos.x - 2.5f, blipPos.y - 2.5f, 5f, 5f), new Color(0.98f, 0.82f, 0.15f, 0.9f));
                }
            }
        }

        // -------------------------------------------------------------------------
        // 3. DISTRICT POPUP BANNER
        // -------------------------------------------------------------------------
        private void DrawDistrictBanner()
        {
            if (districtBannerTimer <= 0f) return;

            float alpha = Mathf.Clamp01(districtBannerTimer);
            float bannerW = 480f;
            float bannerH = 45f;
            float bx = (Screen.width - bannerW) * 0.5f;
            float by = Screen.height - 130f;

            GUIStyle distStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            distStyle.normal.textColor = new Color(0.96f, 0.94f, 0.88f, alpha);

            // Shadow
            GUIStyle shadow = new GUIStyle(distStyle);
            shadow.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.8f);
            GUI.Label(new Rect(bx + 2f, by + 2f, bannerW, bannerH), currentDistrict, shadow);
            GUI.Label(new Rect(bx, by, bannerW, bannerH), currentDistrict, distStyle);
        }

        // -------------------------------------------------------------------------
        // 4. VEHICLE INTERACTION PROMPT
        // -------------------------------------------------------------------------
        private void DrawVehiclePrompt()
        {
            if (player == null) return;

            // Check if player is driving
            var currentCar = player.GetComponentInParent<GTADriveableCar>();
            if (currentCar != null && currentCar.isOccupied)
            {
                // Speedometer & Exit Prompt
                float speedKmh = Mathf.Abs(currentCar.currentSpeed) * 3.6f;
                string speedText = Mathf.RoundToInt(speedKmh) + " KM/H";

                GUIStyle speedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                speedStyle.normal.textColor = new Color(0.98f, 0.85f, 0.15f);
                GUI.Label(new Rect(35f, Screen.height - 210f, 180f, 28f), speedText, speedStyle);

                GUIStyle exitStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                exitStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(35f, Screen.height - 185f, 220f, 22f), "[F] Exit Vehicle", exitStyle);
                return;
            }

            // Check nearest vehicle for entry prompt
            var cars = FindObjectsByType<GTADriveableCar>(FindObjectsSortMode.None);
            GTADriveableCar nearest = null;
            float minDist = 4.2f;

            foreach (var c in cars)
            {
                if (c == null || c.isOccupied) continue;
                float d = Vector3.Distance(player.transform.position, c.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = c;
                }
            }

            if (nearest != null)
            {
                float pw = 360f;
                float ph = 34f;
                float px = (Screen.width - pw) * 0.5f;
                float py = Screen.height - 180f;

                Rect promptBox = new Rect(px, py, pw, ph);
                DrawBox(promptBox, new Color(0.08f, 0.08f, 0.12f, 0.85f));
                DrawBorder(promptBox, 2, new Color(0.95f, 0.80f, 0.15f, 0.90f));

                GUIStyle pStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                pStyle.normal.textColor = Color.white;
                GUI.Label(promptBox, $"PRESS [F] TO DRIVE {nearest.vehicleName.ToUpper()}", pStyle);
            }
        }

        // -------------------------------------------------------------------------
        // HELPERS
        // -------------------------------------------------------------------------
        private void DrawBox(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, texWhite);
            GUI.color = prev;
        }

        private void DrawBorder(Rect r, int thickness, Color c)
        {
            DrawBox(new Rect(r.x, r.y, r.width, thickness), c); // Top
            DrawBox(new Rect(r.x, r.y + r.height - thickness, r.width, thickness), c); // Bottom
            DrawBox(new Rect(r.x, r.y, thickness, r.height), c); // Left
            DrawBox(new Rect(r.x + r.width - thickness, r.y, thickness, r.height), c); // Right
        }
    }
}
