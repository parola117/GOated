using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeachPleaseGo.UI
{
    /// <summary>
    /// High-level Beach Please Go UGUI component builders matching our Figma design system:
    /// crisp SDF rounded cards with hairline strokes, pills, badges, toggleable filter chips,
    /// gradient progress bars, masked cover-cropped photos, and safe-area screen canvases.
    /// </summary>
    public static class BpgUiKit
    {
        public static Canvas CreatePortraitCanvas(string name, int sortingOrder, Transform parent = null)
        {
            UIFactory.EnsureEventSystem();

            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(BpgTheme.RefWidth, BpgTheme.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // Lock portrait width to 1080px so Figma 393px spacing maps 1:1

            return canvas;
        }

        public static RectTransform CreateSafeAreaRoot(Transform canvasTransform)
        {
            var rt = UIFactory.CreateRect("SafeArea", canvasTransform);
            var area = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                rt.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                rt.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
            }
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image CreateRoundedBox(
            string name, Transform parent, Color fillColor, int radiusFigmaPx,
            Color? borderColor = null, float borderFigmaPx = 1f, bool raycast = true)
        {
            int rPx = Mathf.Clamp(Mathf.RoundToInt(BpgTheme.Px(radiusFigmaPx)), 4, 120);
            var rt = UIFactory.CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = BpgSprites.RoundedRect(rPx);
            img.type = Image.Type.Sliced;
            img.color = fillColor;
            img.raycastTarget = raycast;

            if (borderColor.HasValue)
            {
                AddBorder(rt, borderColor.Value, radiusFigmaPx, borderFigmaPx);
            }
            return img;
        }

        public static Image AddBorder(RectTransform target, Color borderColor, int radiusFigmaPx, float borderFigmaPx = 1f)
        {
            int rPx = Mathf.Clamp(Mathf.RoundToInt(BpgTheme.Px(radiusFigmaPx)), 4, 120);
            int thick = Mathf.Clamp(Mathf.RoundToInt(BpgTheme.Px(borderFigmaPx)), 2, 10);
            var bRt = UIFactory.CreateRect("Border", target);
            UIFactory.Stretch(bRt);
            var le = bRt.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            var bImg = bRt.gameObject.AddComponent<Image>();
            bImg.sprite = BpgSprites.RoundedBorder(rPx, thick);
            bImg.type = Image.Type.Sliced;
            bImg.color = borderColor;
            bImg.raycastTarget = false;
            return bImg;
        }

        public static Image CreateCircle(string name, Transform parent, float diameterFigmaPx, Color fillColor, Color? strokeColor = null, float strokeFigmaPx = 1.5f)
        {
            float d = BpgTheme.Px(diameterFigmaPx);
            var rt = UIFactory.CreateRect(name, parent);
            rt.sizeDelta = new Vector2(d, d);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = BpgSprites.Circle();
            img.color = fillColor;
            img.raycastTarget = false;

            if (strokeColor.HasValue)
            {
                var ringRt = UIFactory.CreateRect("Stroke", rt);
                UIFactory.Stretch(ringRt);
                var sLe = ringRt.gameObject.AddComponent<LayoutElement>();
                sLe.ignoreLayout = true;
                var ring = ringRt.gameObject.AddComponent<Image>();
                int ringThick = Mathf.Clamp(Mathf.RoundToInt(strokeFigmaPx * 3.5f), 3, 14);
                ring.sprite = BpgSprites.CircleRing(ringThick, false, 16, 128);
                ring.color = strokeColor.Value;
                ring.raycastTarget = false;
            }
            return img;
        }

        public static TextMeshProUGUI CreateLabel(
            string name, Transform parent, string text, float figmaFontSize, Color color,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left,
            float letterSpacingFigma = 0f, bool wrap = false)
        {
            var tmp = UIFactory.CreateText(name, parent, text, BpgTheme.Px(figmaFontSize), color, align);
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.characterSpacing = letterSpacingFigma * 2.2f;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            return tmp;
        }

        public static Button CreatePillButton(
            string name, Transform parent, string label, float heightFigmaPx,
            Color fill, Color textColor, Color? borderColor,
            Action onClick, out TextMeshProUGUI labelText, out Image bgImage,
            float fontSizeFigma = 15f, bool bold = true)
        {
            int radius = Mathf.RoundToInt(heightFigmaPx * 0.5f);
            bgImage = CreateRoundedBox(name, parent, fill, radius, borderColor, 1.2f, true);
            SetPreferredSize(bgImage.rectTransform, -1f, BpgTheme.Px(heightFigmaPx));

            var btn = bgImage.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.transition = Selectable.Transition.None;
            bgImage.gameObject.AddComponent<BpgPressScale>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            labelText = CreateLabel("Label", bgImage.transform, label, fontSizeFigma, textColor, bold, TextAlignmentOptions.Center, 0.3f);
            UIFactory.Stretch(labelText.rectTransform, BpgTheme.Px(14), BpgTheme.Px(14), 0, 0);
            return btn;
        }

        public static Button CreateCircleIconButton(
            string name, Transform parent, float sizeFigmaPx, Sprite iconSprite, float iconFigmaPx,
            Color bgFill, Color borderColor, Color iconTint, Action onClick)
        {
            float sz = BpgTheme.Px(sizeFigmaPx);
            var bg = CreateRoundedBox(name, parent, bgFill, Mathf.RoundToInt(sizeFigmaPx * 0.5f), borderColor, 1.1f, true);
            bg.rectTransform.sizeDelta = new Vector2(sz, sz);
            SetPreferredSize(bg.rectTransform, sz, sz);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            bg.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.92f;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            if (iconSprite != null)
            {
                var ic = UIFactory.CreateRect("Icon", bg.transform);
                float isz = BpgTheme.Px(iconFigmaPx);
                ic.anchorMin = ic.anchorMax = new Vector2(0.5f, 0.5f);
                ic.sizeDelta = new Vector2(isz, isz);
                var icImg = ic.gameObject.AddComponent<Image>();
                icImg.sprite = iconSprite;
                icImg.color = iconTint;
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;
            }
            return btn;
        }

        public static RectTransform CreateBadgePill(
            string name, Transform parent, string text, Color accentColor, Color? bgOverride = null,
            bool showDot = true, float fontFigma = 10f, float padX = 10f, float padY = 4f)
        {
            Color bgCol = bgOverride ?? BpgTheme.WithAlpha(accentColor, 0.16f);
            var bg = CreateRoundedBox(name, parent, bgCol, 16, BpgTheme.WithAlpha(accentColor, 0.65f), 1f, false);
            var hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(6f);
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(padX)), Mathf.RoundToInt(BpgTheme.Px(padX)),
                Mathf.RoundToInt(BpgTheme.Px(padY)), Mathf.RoundToInt(BpgTheme.Px(padY)));
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = bg.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (showDot)
            {
                var dot = CreateCircle("Dot", bg.transform, 6f, accentColor);
                SetPreferredSize(dot.rectTransform, BpgTheme.Px(6f), BpgTheme.Px(6f));
            }

            CreateLabel("Text", bg.transform, text, fontFigma, accentColor, true, TextAlignmentOptions.Center, 0.8f);
            return bg.rectTransform;
        }

        public static RectTransform CreateTagChip(string name, Transform parent, string label, Color? accentOverride = null)
        {
            Color bgCol = accentOverride.HasValue ? BpgTheme.WithAlpha(accentOverride.Value, 0.14f) : BpgTheme.SurfaceElevated;
            Color borderCol = accentOverride.HasValue ? BpgTheme.WithAlpha(accentOverride.Value, 0.6f) : BpgTheme.BorderSubtle;
            Color txtCol = accentOverride ?? BpgTheme.TextSecondary;

            var bg = CreateRoundedBox(name, parent, bgCol, 16, borderCol, 1f, false);
            var hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)),
                Mathf.RoundToInt(BpgTheme.Px(5)), Mathf.RoundToInt(BpgTheme.Px(5)));
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = bg.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CreateLabel("Label", bg.transform, label, 11.5f, txtCol, false, TextAlignmentOptions.Center);
            return bg.rectTransform;
        }

        /// <summary>Creates a toggleable filter pill chip matching Figma's Interactive / Filter Chip.</summary>
        public static Button CreateInteractiveFilterChip(
            string name, Transform parent, string label, bool initialActive, Action<bool> onChanged)
        {
            var bg = CreateRoundedBox(name, parent, BpgTheme.SurfaceElevated, 18, BpgTheme.BorderSubtle, 1.2f, true);
            var borderImg = bg.transform.Find("Border")?.GetComponent<Image>();

            var hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(7)), Mathf.RoundToInt(BpgTheme.Px(7)));
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = bg.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var txt = CreateLabel("Label", bg.transform, label, 12f, BpgTheme.TextSecondary, false, TextAlignmentOptions.Center);
            var state = bg.gameObject.AddComponent<BpgFilterChipState>();
            state.Configure(bg, borderImg, txt, initialActive, onChanged);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            bg.gameObject.AddComponent<BpgPressScale>();
            btn.onClick.AddListener(state.Toggle);
            return btn;
        }

        /// <summary>Creates a gradient or solid rounded progress bar returning the fill RectTransform (anchorMax.x = 0..1).</summary>
        public static RectTransform CreateProgressBar(
            string name, Transform parent, float heightFigmaPx, float fillFraction,
            Color leftColor, Color rightColor, string gradTag, out RectTransform fillRect)
        {
            float h = BpgTheme.Px(heightFigmaPx);
            var track = CreateRoundedBox(name, parent, BpgTheme.BarTrack, Mathf.CeilToInt(heightFigmaPx * 0.5f), null, 0f, false);
            SetPreferredSize(track.rectTransform, -1f, h);
            track.gameObject.AddComponent<RectMask2D>();

            fillRect = UIFactory.CreateRect("Fill", track.transform);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(fillFraction), 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImg = fillRect.gameObject.AddComponent<Image>();
            fillImg.sprite = leftColor == rightColor
                ? BpgSprites.RoundedRect(Mathf.CeilToInt(h * 0.5f))
                : BpgSprites.HorizontalGradient(leftColor, rightColor, gradTag);
            fillImg.color = leftColor == rightColor ? leftColor : Color.white;
            fillImg.raycastTarget = false;

            return track.rectTransform;
        }

        /// <summary>Creates a cover-cropped photo container matching Figma's scaleMode: FILL (zero stretching).</summary>
        public static Image CreateCoverPhoto(string name, Transform parent, Sprite photoSprite, int cornerRadiusFigmaPx)
        {
            var maskBg = CreateRoundedBox(name, parent, BpgTheme.SurfaceDark, cornerRadiusFigmaPx, null, 0f, false);
            var mask = maskBg.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var photoRt = UIFactory.CreateRect("Photo", maskBg.transform);
            UIFactory.Stretch(photoRt);
            var img = photoRt.gameObject.AddComponent<Image>();
            img.sprite = photoSprite;
            img.color = photoSprite != null ? Color.white : BpgTheme.SurfaceElevated;
            img.preserveAspect = false;
            img.raycastTarget = false;

            var fitter = photoRt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = photoSprite != null && photoSprite.rect.height > 0f
                ? photoSprite.rect.width / photoSprite.rect.height
                : 1.45f;

            return img;
        }

        /// <summary>Creates a clean RN Avatar circle with Beach Please earthy-lime gradient.</summary>
        public static RectTransform CreateExplorerAvatar(Transform parent, float diameterFigmaPx, string initials = "RN")
        {
            float d = BpgTheme.Px(diameterFigmaPx);
            var maskRt = UIFactory.CreateRect("Avatar", parent);
            maskRt.sizeDelta = new Vector2(d, d);
            SetPreferredSize(maskRt, d, d);

            var maskImg = maskRt.gameObject.AddComponent<Image>();
            maskImg.sprite = BpgSprites.Circle();
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            var mask = maskRt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var gradRt = UIFactory.CreateRect("Gradient", maskRt);
            UIFactory.Stretch(gradRt);
            var gradImg = gradRt.gameObject.AddComponent<Image>();
            gradImg.sprite = BpgSprites.VerticalGradient(BpgTheme.AvatarGreenTop, BpgTheme.AvatarGreenBot, "avatar_green");
            gradImg.raycastTarget = false;

            var ringRt = UIFactory.CreateRect("Ring", maskRt);
            UIFactory.Stretch(ringRt);
            var ringImg = ringRt.gameObject.AddComponent<Image>();
            ringImg.sprite = BpgSprites.CircleRing(4, false, 16, 128);
            ringImg.color = BpgTheme.WithAlpha(BpgTheme.TextPrimary, 0.55f);
            ringImg.raycastTarget = false;

            var lbl = CreateLabel("Initials", maskRt, initials, diameterFigmaPx * 0.36f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Center);
            UIFactory.Stretch(lbl.rectTransform);
            return maskRt;
        }

        public static void SetPreferredSize(RectTransform rt, float widthPx, float heightPx)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            if (widthPx >= 0f) { le.preferredWidth = widthPx; le.minWidth = widthPx; }
            if (heightPx >= 0f) { le.preferredHeight = heightPx; le.minHeight = heightPx; }
        }

        public static void SetFlexibleWidth(RectTransform rt, float flex = 1f)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = flex;
        }
    }

    public class BpgFilterChipState : MonoBehaviour
    {
        private Image _bg;
        private Image _border;
        private TextMeshProUGUI _label;
        private Action<bool> _onChanged;

        public bool IsActive { get; private set; }

        public void Configure(Image bg, Image border, TextMeshProUGUI label, bool initialActive, Action<bool> onChanged)
        {
            _bg = bg;
            _border = border;
            _label = label;
            _onChanged = onChanged;
            SetActive(initialActive, false);
        }

        public void Toggle() => SetActive(!IsActive, true);

        public void SetActive(bool active, bool notify = false)
        {
            IsActive = active;
            if (_bg != null) _bg.color = active ? BpgTheme.WithAlpha(BpgTheme.SubPurple, 0.26f) : BpgTheme.SurfaceElevated;
            if (_border != null) _border.color = active ? BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.9f) : BpgTheme.BorderSubtle;
            if (_label != null)
            {
                _label.color = active ? BpgTheme.TextPrimary : BpgTheme.TextSecondary;
                _label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            }
            if (notify) _onChanged?.Invoke(IsActive);
        }
    }
}
