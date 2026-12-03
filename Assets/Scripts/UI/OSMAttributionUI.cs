using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tunisia.UI
{
    /// Displays mandatory attribution for OpenStreetMap.
    public class OSMAttributionUI : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawnOnPlay()
        {
            if (Object.FindAnyObjectByType<OSMAttributionUI>() == null)
            {
                var go = new GameObject("OSMAttributionUI");
                go.AddComponent<OSMAttributionUI>();
            }
        }

        void Awake()
        {
            SetupUI();
        }

        void SetupUI()
        {
            if (transform.Find("AttributionCanvas") != null) return;

            var canvasGO = new GameObject("AttributionCanvas");
            canvasGO.transform.SetParent(transform, false);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Background pill
            var pillGO = new GameObject("Pill");
            pillGO.transform.SetParent(canvasGO.transform, false);
            var pillRect = pillGO.AddComponent<RectTransform>();
            pillRect.anchorMin = new Vector2(1f, 0f);
            pillRect.anchorMax = new Vector2(1f, 0f);
            pillRect.pivot = new Vector2(1f, 0f);
            pillRect.anchoredPosition = new Vector2(-12f, 12f);
            pillRect.sizeDelta = new Vector2(280f, 24f);

            var pillImg = pillGO.AddComponent<Image>();
            pillImg.color = new Color(0.05f, 0.05f, 0.08f, 0.75f);

            // TextMeshPro Attribution text
            var textGO = new GameObject("AttributionText");
            textGO.transform.SetParent(pillGO.transform, false);
            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(6f, 0f);
            textRect.offsetMax = new Vector2(-6f, 0f);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Map data (c) OpenStreetMap contributors";
            tmp.fontSize = 11;
            tmp.alignment = TextAlignmentOptions.MidlineRight;
            tmp.color = new Color(0.85f, 0.85f, 0.88f, 0.9f);
        }
    }
}
