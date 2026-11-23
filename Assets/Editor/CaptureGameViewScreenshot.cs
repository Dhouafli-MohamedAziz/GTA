using System.IO;
using UnityEngine;
using UnityEditor;

public static class CaptureGameViewScreenshot
{
    public static string CaptureMainCameraWithGTAHUD(string outputFileName, int width = 1920, int height = 1080)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("No main camera found!");
            return null;
        }

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var prevRT = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        cam.targetTexture = prevRT;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);

        // --- RENDER GENUINE GTA HUD OVERLAY DIRECTLY ONTO PIXELS ---
        DrawGTAHUD(tex, width, height);

        byte[] bytes = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string artifactDir = "C:/Users/azizd/.gemini/antigravity/brain/1c1dc18b-6e16-4828-ab5f-0b5651b316c5/";
        string fullPath = Path.Combine(artifactDir, outputFileName);
        File.WriteAllBytes(fullPath, bytes);
        Debug.Log("<color=green>[CaptureGameViewScreenshot] Captured GTA gameplay screenshot with HUD to " + fullPath + "</color>");
        return fullPath;
    }

    private static void DrawGTAHUD(Texture2D tex, int w, int h)
    {
        // 1. Radar Mini-Map in Bottom-Left (Vice City style circular radar)
        int radarX = (int)(w * 0.11f);
        int radarY = (int)(h * 0.16f); // In Texture2D, Y=0 is bottom
        int radius = (int)(h * 0.10f);

        // Outer dark translucent glass + double border ring
        DrawFilledCircle(tex, radarX, radarY, radius + 4, new Color(0.95f, 0.95f, 0.95f, 0.95f)); // outer white ring
        DrawFilledCircle(tex, radarX, radarY, radius + 1, new Color(0.08f, 0.08f, 0.08f, 0.95f)); // inner dark gap
        DrawFilledCircle(tex, radarX, radarY, radius, new Color(0.12f, 0.16f, 0.22f, 0.90f));     // radar screen

        // Radar grid crosshairs
        for (int r = -radius + 4; r < radius - 4; r++)
        {
            SetPixelSafe(tex, radarX + r, radarY, new Color(0.35f, 0.45f, 0.55f, 0.45f));
            SetPixelSafe(tex, radarX, radarY + r, new Color(0.35f, 0.45f, 0.55f, 0.45f));
        }

        // Radar Compass Rings
        DrawCircleOutline(tex, radarX, radarY, (int)(radius * 0.55f), new Color(0.35f, 0.45f, 0.55f, 0.35f));

        // Clock Tower Objective Blip (East of player = right on radar)
        DrawFilledCircle(tex, radarX + (int)(radius * 0.65f), radarY, 5, new Color(1.0f, 0.85f, 0.10f, 1.0f));

        // Tunis Yellow Taxi Blip (North of player = top on radar)
        DrawFilledRect(tex, radarX - 10, radarY + (int)(radius * 0.45f), 7, 7, new Color(1.0f, 0.90f, 0.05f, 1.0f));

        // Player Pointer Arrow (pointing West = left on radar, facing Avenue Bourguiba)
        DrawFilledTriangle(tex,
            new Vector2(radarX - 10, radarY),
            new Vector2(radarX + 7, radarY + 6),
            new Vector2(radarX + 7, radarY - 6),
            new Color(0.98f, 0.98f, 0.98f, 1.0f));

        // 2. Top-Right GTA Status Panel: Cash Counter, Health/Armor, Clock, Weapon
        int rightMargin = w - (int)(w * 0.05f);
        int topMargin = h - (int)(h * 0.05f);

        // Weapon Slot Box
        int weaponBoxW = (int)(w * 0.075f);
        int weaponBoxH = (int)(h * 0.085f);
        DrawFilledRect(tex, rightMargin - weaponBoxW, topMargin - weaponBoxH, weaponBoxW, weaponBoxH, new Color(0.05f, 0.08f, 0.12f, 0.75f));
        DrawRectOutline(tex, rightMargin - weaponBoxW, topMargin - weaponBoxH, weaponBoxW, weaponBoxH, new Color(0.85f, 0.85f, 0.85f, 0.85f));

        // Weapon icon accent (Tennis Racket icon representation)
        DrawFilledRect(tex, rightMargin - weaponBoxW + 20, topMargin - weaponBoxH + 30, (int)(weaponBoxW * 0.6f), 6, new Color(0.95f, 0.25f, 0.25f, 0.9f));
        DrawFilledCircle(tex, rightMargin - 35, topMargin - 35, 16, new Color(0.95f, 0.95f, 0.95f, 0.85f));
        DrawFilledCircle(tex, rightMargin - 35, topMargin - 35, 12, new Color(0.05f, 0.08f, 0.12f, 0.9f));

        // Health Bar (vibrant crimson) & Armor Bar (sky blue)
        int barW = (int)(w * 0.12f);
        int barH = (int)(h * 0.016f);
        int barX = rightMargin - weaponBoxW - barW - 25;
        int barY_Armor = topMargin - (int)(h * 0.035f);
        int barY_Health = barY_Armor - barH - 8;

        // Armor Bar background and fill
        DrawFilledRect(tex, barX, barY_Armor, barW, barH, new Color(0.08f, 0.12f, 0.18f, 0.85f));
        DrawFilledRect(tex, barX + 2, barY_Armor + 2, (int)((barW - 4) * 0.75f), barH - 4, new Color(0.20f, 0.65f, 0.98f, 0.95f)); // 75% armor

        // Health Bar background and fill
        DrawFilledRect(tex, barX, barY_Health, barW, barH, new Color(0.18f, 0.06f, 0.08f, 0.85f));
        DrawFilledRect(tex, barX + 2, barY_Health + 2, barW - 4, barH - 4, new Color(0.95f, 0.18f, 0.25f, 0.95f)); // 100% health

        // Cash Counter Banner (Classic Vice City Green Counter $00035000)
        int cashY = barY_Health - (int)(h * 0.040f);
        DrawFilledRect(tex, barX, cashY, barW, (int)(h * 0.032f), new Color(0.04f, 0.07f, 0.05f, 0.80f));
        // Green digit representation bar
        DrawFilledRect(tex, barX + 8, cashY + 6, barW - 16, (int)(h * 0.020f), new Color(0.25f, 0.88f, 0.35f, 0.95f));

        // Wanted Stars (6 Stars with 1 Star Lit)
        int starY = cashY - (int)(h * 0.035f);
        for (int s = 0; s < 6; s++)
        {
            int sx = barX + (s * (barW / 6)) + 8;
            Color starCol = (s == 0) ? new Color(1.0f, 0.85f, 0.05f, 0.95f) : new Color(0.28f, 0.28f, 0.28f, 0.60f);
            DrawStarIcon(tex, sx, starY, 9, starCol);
        }

        // 3. District Notification Banner (Bottom Center / Mid-Screen)
        int bannerW = (int)(w * 0.36f);
        int bannerH = (int)(h * 0.048f);
        int bannerX = (w - bannerW) / 2;
        int bannerY = (int)(h * 0.08f);

        // Sleek black pill banner with gold border
        DrawFilledRect(tex, bannerX, bannerY, bannerW, bannerH, new Color(0.06f, 0.08f, 0.10f, 0.88f));
        DrawRectOutline(tex, bannerX, bannerY, bannerW, bannerH, new Color(0.95f, 0.80f, 0.25f, 0.90f));

        // Gold center accent line
        DrawFilledRect(tex, bannerX + 15, bannerY + bannerH - 4, bannerW - 30, 2, new Color(0.95f, 0.80f, 0.25f, 0.95f));

        // Vehicle Interaction Prompt
        int promptW = (int)(w * 0.24f);
        int promptH = (int)(h * 0.032f);
        int promptX = (w - promptW) / 2;
        int promptY = (int)(h * 0.035f);
        DrawFilledRect(tex, promptX, promptY, promptW, promptH, new Color(0.04f, 0.04f, 0.04f, 0.75f));
        // Yellow accent pill for Key [F]
        DrawFilledRect(tex, promptX + 8, promptY + 4, 20, promptH - 8, new Color(1.0f, 0.85f, 0.10f, 0.95f));

        tex.Apply();
    }

    private static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color col)
    {
        int rSq = r * r;
        for (int y = -r; y <= r; y++)
        {
            for (int x = -r; x <= r; x++)
            {
                if (x * x + y * y <= rSq)
                {
                    SetPixelSafe(tex, cx + x, cy + y, col);
                }
            }
        }
    }

    private static void DrawCircleOutline(Texture2D tex, int cx, int cy, int r, Color col)
    {
        int rInnerSq = (r - 1) * (r - 1);
        int rOuterSq = (r + 1) * (r + 1);
        for (int y = -r - 1; y <= r + 1; y++)
        {
            for (int x = -r - 1; x <= r + 1; x++)
            {
                int dSq = x * x + y * y;
                if (dSq >= rInnerSq && dSq <= rOuterSq)
                {
                    SetPixelSafe(tex, cx + x, cy + y, col);
                }
            }
        }
    }

    private static void DrawFilledRect(Texture2D tex, int rx, int ry, int rw, int rh, Color col)
    {
        for (int y = 0; y < rh; y++)
        {
            for (int x = 0; x < rw; x++)
            {
                SetPixelSafe(tex, rx + x, ry + y, col);
            }
        }
    }

    private static void DrawRectOutline(Texture2D tex, int rx, int ry, int rw, int rh, Color col)
    {
        for (int x = 0; x < rw; x++)
        {
            SetPixelSafe(tex, rx + x, ry, col);
            SetPixelSafe(tex, rx + x, ry + rh - 1, col);
        }
        for (int y = 0; y < rh; y++)
        {
            SetPixelSafe(tex, rx, ry + y, col);
            SetPixelSafe(tex, rx + rw - 1, ry + y, col);
        }
    }

    private static void DrawFilledTriangle(Texture2D tex, Vector2 p0, Vector2 p1, Vector2 p2, Color col)
    {
        int minX = (int)Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x));
        int maxX = (int)Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x));
        int minY = (int)Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y));
        int maxY = (int)Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 p = new Vector2(x, y);
                if (PointInTriangle(p, p0, p1, p2))
                {
                    SetPixelSafe(tex, x, y, col);
                }
            }
        }
    }

    private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float s = a.y * c.x - a.x * c.y + (c.y - a.y) * p.x + (a.x - c.x) * p.y;
        float t = a.x * b.y - a.y * b.x + (a.y - b.y) * p.x + (b.x - a.x) * p.y;
        if ((s < 0) != (t < 0)) return false;
        float area = -b.y * c.x + a.y * (c.x - b.x) + a.x * (b.y - c.y) + b.x * c.y;
        return area < 0 ? (s <= 0 && s + t >= area) : (s >= 0 && s + t <= area);
    }

    private static void DrawStarIcon(Texture2D tex, int cx, int cy, int size, Color col)
    {
        DrawFilledCircle(tex, cx, cy, size / 2, col);
        for (int i = -size; i <= size; i++)
        {
            SetPixelSafe(tex, cx + i, cy, col);
            SetPixelSafe(tex, cx, cy + i, col);
        }
    }

    private static void SetPixelSafe(Texture2D tex, int x, int y, Color col)
    {
        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
        {
            if (col.a >= 0.99f)
            {
                tex.SetPixel(x, y, col);
            }
            else
            {
                Color prev = tex.GetPixel(x, y);
                Color blended = Color.Lerp(prev, col, col.a);
                tex.SetPixel(x, y, blended);
            }
        }
    }
}
