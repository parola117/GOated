using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// Builds a simple temporary UI from code (status text + buttons) for the AR scenes,
    /// so nothing has to be wired by hand in the Inspector.
    /// The colleague's real UI (prefabs) will replace it later.
    /// </summary>
    public class RuntimeUI
    {
        public readonly RectTransform Root;

        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color ButtonColor = new Color(1f, 0.45f, 0.1f, 0.95f);

        public RuntimeUI(string name)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            // Keep everything inside the safe area (notch, rounded corners, nav bar).
            var safe = new GameObject("SafeArea", typeof(RectTransform));
            Root = safe.GetComponent<RectTransform>();
            Root.SetParent(canvasGo.transform, false);
            var area = Screen.safeArea;
            Root.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            Root.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            Root.offsetMin = Vector2.zero;
            Root.offsetMax = Vector2.zero;
        }

        /// <summary>Text box anchored between two normalized points (0..1) of the safe area.</summary>
        public TextMeshProUGUI AddText(Vector2 anchorMin, Vector2 anchorMax, float fontSize, string text = "", bool background = true)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(Root, false);
            Place(rect, anchorMin, anchorMax);

            if (background)
            {
                var image = go.AddComponent<Image>();
                image.color = PanelColor;
                image.raycastTarget = false;
            }

            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            Place(textRect, Vector2.zero, Vector2.one);
            textRect.offsetMin = new Vector2(24, 12);
            textRect.offsetMax = new Vector2(-24, -12);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        public Button AddButton(Vector2 anchorMin, Vector2 anchorMax, string label, Action onClick)
        {
            var go = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(Root, false);
            Place(rect, anchorMin, anchorMax);
            rect.offsetMin = new Vector2(8, 8);
            rect.offsetMax = new Vector2(-8, -8);

            go.GetComponent<Image>().color = ButtonColor;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => onClick?.Invoke());

            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            Place(textRect, Vector2.zero, Vector2.one);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 40;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return button;
        }

        public static void SetLabel(Button button, string label)
        {
            var tmp = button.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = label;
            }
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
