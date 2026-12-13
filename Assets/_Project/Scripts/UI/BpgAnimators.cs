using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeachPleaseGo.UI
{
    /// <summary>
    /// Seamless, infinite 4-wave outward sonar radar pulse for the Player Beacon on the map.
    /// Zero breaks, constant radial velocity, smooth fade in/out.
    /// </summary>
    public class BpgSonarPulse : MonoBehaviour
    {
        private readonly List<RectTransform> _waveRects = new List<RectTransform>();
        private readonly List<Image> _waveFills = new List<Image>();
        private readonly List<Image> _waveStrokes = new List<Image>();

        private float _minSize;
        private float _maxSize;
        private float _cycleSeconds = 2.6f;

        public void Configure(float minSize, float maxSize, int waveCount, float cycleSeconds, Color fillColor, Color strokeColor)
        {
            _minSize = minSize;
            _maxSize = maxSize;
            _cycleSeconds = Mathf.Max(0.4f, cycleSeconds);

            var circle = BpgSprites.Circle();
            var ring = BpgSprites.CircleRing(4, false);

            for (int i = 0; i < waveCount; i++)
            {
                var go = new GameObject($"SonarWave_{i}", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;

                var fillImg = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fillImg.transform.SetParent(rt, false);
                UIFactory.Stretch(fillImg.rectTransform);
                fillImg.sprite = circle;
                fillImg.color = fillColor;
                fillImg.raycastTarget = false;

                var strokeImg = new GameObject("Stroke", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                strokeImg.transform.SetParent(rt, false);
                UIFactory.Stretch(strokeImg.rectTransform);
                strokeImg.sprite = ring;
                strokeImg.color = strokeColor;
                strokeImg.raycastTarget = false;

                _waveRects.Add(rt);
                _waveFills.Add(fillImg);
                _waveStrokes.Add(strokeImg);
            }
        }

        private void Update()
        {
            int count = _waveRects.Count;
            if (count == 0) return;

            float baseT = Time.unscaledTime / _cycleSeconds;
            for (int i = 0; i < count; i++)
            {
                float p = (baseT + (float)i / count) % 1f;
                float size = Mathf.Lerp(_minSize, _maxSize, p);
                _waveRects[i].sizeDelta = new Vector2(size, size);

                // Smooth fade-in from center (0..0.18), steady decay out to 0 at edge (0.18..1.0)
                float alphaEnv = p < 0.18f ? (p / 0.18f) : Mathf.Pow(1f - ((p - 0.18f) / 0.82f), 1.35f);
                var fc = _waveFills[i].color;
                fc.a = 0.13f * alphaEnv;
                _waveFills[i].color = fc;

                var sc = _waveStrokes[i].color;
                sc.a = 0.68f * alphaEnv;
                _waveStrokes[i].color = sc;
            }
        }
    }

    /// <summary>
    /// Continuous organic breathing halo pulse for Mystery Points (staggered per pin so beacons breathe naturally).
    /// </summary>
    public class BpgBeaconPulse : MonoBehaviour
    {
        private RectTransform _outerRect;
        private Image _outerFill;
        private Image _outerStroke;
        private RectTransform _innerRect;
        private Image _innerStroke;

        private float _minSize;
        private float _maxSize;
        private float _period = 1.8f;
        private float _phaseOffset;
        private float _maxFillAlpha;
        private float _maxStrokeAlpha;

        public void Configure(
            RectTransform outerRect, Image outerFill, Image outerStroke,
            RectTransform innerRect, Image innerStroke,
            float minSize, float maxSize, float periodSeconds, float phaseOffset,
            float maxFillAlpha = 0.16f, float maxStrokeAlpha = 0.65f)
        {
            _outerRect = outerRect;
            _outerFill = outerFill;
            _outerStroke = outerStroke;
            _innerRect = innerRect;
            _innerStroke = innerStroke;
            _minSize = minSize;
            _maxSize = maxSize;
            _period = Mathf.Max(0.4f, periodSeconds);
            _phaseOffset = phaseOffset;
            _maxFillAlpha = maxFillAlpha;
            _maxStrokeAlpha = maxStrokeAlpha;
        }

        private void Update()
        {
            if (_outerRect == null) return;
            // Smooth continuous 0..1 sine wave with zero stop/break
            float s = 0.5f + 0.5f * Mathf.Sin((Time.unscaledTime / _period) * Mathf.PI * 2f + _phaseOffset);
            float sz = Mathf.Lerp(_minSize, _maxSize, s);
            _outerRect.sizeDelta = new Vector2(sz, sz);

            if (_outerFill != null)
            {
                var c = _outerFill.color;
                c.a = Mathf.Lerp(_maxFillAlpha, _maxFillAlpha * 0.25f, s);
                _outerFill.color = c;
            }
            if (_outerStroke != null)
            {
                var c = _outerStroke.color;
                c.a = Mathf.Lerp(_maxStrokeAlpha, _maxStrokeAlpha * 0.28f, s);
                _outerStroke.color = c;
            }
            if (_innerRect != null)
            {
                float isz = Mathf.Lerp(_minSize * 0.84f, _maxSize * 0.82f, s);
                _innerRect.sizeDelta = new Vector2(isz, isz);
                if (_innerStroke != null)
                {
                    var ic = _innerStroke.color;
                    ic.a = Mathf.Lerp(_maxStrokeAlpha * 0.9f, _maxStrokeAlpha * 0.35f, s);
                    _innerStroke.color = ic;
                }
            }
        }
    }

    /// <summary>
    /// Live continuous 32-bar scanning signal frequency wave for Screen 03 (Mystery Point Encounter).
    /// </summary>
    public class BpgSignalWave : MonoBehaviour
    {
        private readonly List<RectTransform> _bars = new List<RectTransform>();
        private float _maxHeight;
        private float _minHeight;

        public void Configure(List<RectTransform> bars, float minHeight, float maxHeight)
        {
            _bars.Clear();
            _bars.AddRange(bars);
            _minHeight = minHeight;
            _maxHeight = maxHeight;
        }

        private void Update()
        {
            float t = Time.unscaledTime * 4.2f;
            int n = _bars.Count;
            for (int i = 0; i < n; i++)
            {
                float norm = (float)i / Mathf.Max(1, n - 1);
                float envelope = 0.35f + 0.65f * Mathf.Sin(norm * Mathf.PI);
                float wave = 0.5f
                           + 0.32f * Mathf.Sin(t + i * 0.65f)
                           + 0.18f * Mathf.Cos(t * 1.6f - i * 1.15f);
                float h = Mathf.Lerp(_minHeight, _maxHeight, Mathf.Clamp01(wave * envelope));
                var rt = _bars[i];
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            }
        }
    }

    /// <summary>
    /// Interactive Play/Pause FE!N audio preview equalizer on Screen 04 (Artist Revealed).
    /// Tap to toggle between calm resting bars and a continuous dancing 28-bar beat equalizer + scrubber + timer.
    /// </summary>
    public class BpgTrackEqualizer : MonoBehaviour
    {
        private readonly List<RectTransform> _bars = new List<RectTransform>();
        private readonly List<Image> _barImages = new List<Image>();
        private readonly float[] _restingHeights =
        {
            0.22f, 0.45f, 0.32f, 0.58f, 0.38f, 0.68f, 0.40f, 0.56f, 0.28f, 0.46f,
            0.62f, 0.30f, 0.44f, 0.24f, 0.40f, 0.56f, 0.34f, 0.52f, 0.64f, 0.30f,
            0.40f, 0.52f, 0.25f, 0.36f, 0.46f, 0.28f, 0.40f, 0.22f
        };

        private Image _containerBg;
        private Image _containerBorder;
        private Image _playCircleBg;
        private Image _playGlyph;
        private RectTransform _pulseRing;
        private Image _pulseRingImg;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _timeText;
        private RectTransform _progressFill;
        private RectTransform _playheadDot;
        private Image _playheadImg;

        private string _trackTitle = "FE!N";
        private float _barMaxH;
        private float _barMinH;
        private float _railWidth;
        private bool _isPlaying;
        private float _elapsed;
        private const float PreviewDuration = 42f;

        public bool IsPlaying => _isPlaying;

        public void Configure(
            string trackTitle,
            Image containerBg, Image containerBorder,
            Image playCircleBg, Image playGlyph,
            RectTransform pulseRing, Image pulseRingImg,
            TextMeshProUGUI titleText, TextMeshProUGUI timeText,
            List<RectTransform> bars, List<Image> barImages,
            float barMinH, float barMaxH,
            RectTransform progressFill, RectTransform playheadDot, Image playheadImg, float railWidth)
        {
            _trackTitle = trackTitle;
            _containerBg = containerBg;
            _containerBorder = containerBorder;
            _playCircleBg = playCircleBg;
            _playGlyph = playGlyph;
            _pulseRing = pulseRing;
            _pulseRingImg = pulseRingImg;
            _titleText = titleText;
            _timeText = timeText;
            _bars.Clear();
            _bars.AddRange(bars);
            _barImages.Clear();
            _barImages.AddRange(barImages);
            _barMinH = barMinH;
            _barMaxH = barMaxH;
            _progressFill = progressFill;
            _playheadDot = playheadDot;
            _playheadImg = playheadImg;
            _railWidth = railWidth;
            ApplyState(false);
        }

        public void SetTrackTitle(string title)
        {
            _trackTitle = string.IsNullOrEmpty(title) ? "FE!N" : title;
            if (_titleText != null) _titleText.text = _isPlaying ? $"Playing · {_trackTitle}" : _trackTitle;
        }

        public void TogglePlay()
        {
            ApplyState(!_isPlaying);
        }

        public void StopPlayback()
        {
            _elapsed = 0f;
            ApplyState(false);
        }

        private void ApplyState(bool playing)
        {
            _isPlaying = playing;
            if (_containerBg != null) _containerBg.color = playing ? BpgTheme.Hex("#131830") : BpgTheme.SurfaceDark;
            if (_containerBorder != null) _containerBorder.color = playing ? BpgTheme.BorderPurple : BpgTheme.BorderSubtle;
            if (_playCircleBg != null) _playCircleBg.color = playing ? BpgTheme.BpLime : BpgTheme.BpGreen;
            if (_playGlyph != null) _playGlyph.sprite = playing ? BpgSprites.PauseIcon() : BpgSprites.PlayIcon();
            if (_titleText != null) _titleText.text = playing ? $"Playing · {_trackTitle}" : _trackTitle;
            if (_timeText != null) _timeText.color = playing ? BpgTheme.SubBlueSoft : BpgTheme.TextMuted;
            if (_playheadImg != null) _playheadImg.color = playing ? BpgTheme.BpChartreuse : Color.clear;

            if (!playing)
            {
                if (_timeText != null) _timeText.text = "0:42";
                if (_pulseRingImg != null) _pulseRingImg.color = Color.clear;
                if (_progressFill != null) _progressFill.sizeDelta = new Vector2(0f, _progressFill.sizeDelta.y);
                for (int i = 0; i < _bars.Count; i++)
                {
                    float frac = _restingHeights[i % _restingHeights.Length];
                    _bars[i].sizeDelta = new Vector2(_bars[i].sizeDelta.x, Mathf.Lerp(_barMinH, _barMaxH, frac));
                    _barImages[i].color = i < 10 ? BarAccent(i) : BpgTheme.EqMuted;
                }
            }
        }

        private void Update()
        {
            if (!_isPlaying) return;

            _elapsed = (_elapsed + Time.unscaledDeltaTime) % PreviewDuration;
            float progress = _elapsed / PreviewDuration;

            if (_timeText != null)
            {
                int sec = Mathf.FloorToInt(_elapsed);
                _timeText.text = $"0:{sec:00} / 0:42";
            }

            if (_progressFill != null)
            {
                var railRt = _progressFill.parent as RectTransform;
                float railW = railRt != null && railRt.rect.width > 10f ? railRt.rect.width : _railWidth;
                float w = Mathf.Max(2f, railW * progress);
                _progressFill.sizeDelta = new Vector2(w, _progressFill.sizeDelta.y);
                if (_playheadDot != null)
                {
                    _playheadDot.anchoredPosition = new Vector2(w, 0f);
                }
            }

            // Beat-synced pulse halo around Pause circle
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);
            if (_pulseRing != null && _pulseRingImg != null)
            {
                float s = Mathf.Lerp(BpgTheme.Px(38f), BpgTheme.Px(46f), beat);
                _pulseRing.sizeDelta = new Vector2(s, s);
                _pulseRingImg.color = BpgTheme.WithAlpha(BpgTheme.BpLime, Mathf.Lerp(0.18f, 0.55f, beat));
            }

            // 28 dancing equalizer bars
            int activeLimit = Mathf.Clamp(Mathf.RoundToInt(progress * _bars.Count) + 6, 6, _bars.Count);
            float t = Time.unscaledTime * 9.5f;
            for (int i = 0; i < _bars.Count; i++)
            {
                float wave = 0.45f
                           + 0.35f * Mathf.Sin(t + i * 0.72f)
                           + 0.20f * Mathf.Cos(t * 1.45f - i * 1.1f);
                float h = Mathf.Lerp(_barMinH, _barMaxH, Mathf.Clamp01(wave));
                _bars[i].sizeDelta = new Vector2(_bars[i].sizeDelta.x, h);
                _barImages[i].color = i < activeLimit ? BarAccent(i) : BpgTheme.EqMuted;
            }
        }

        private static Color BarAccent(int i)
        {
            if (i < 8) return BpgTheme.SubBlue;
            if (i < 17) return BpgTheme.SubPurpleSoft;
            return BpgTheme.BpLime;
        }
    }

    /// <summary>Subtle tactile press-scale spring on touch for crisp mobile buttons &amp; cards.</summary>
    public class BpgPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 _target = Vector3.one;
        public float PressedScale = 0.96f;

        public void OnPointerDown(PointerEventData eventData) => _target = Vector3.one * PressedScale;
        public void OnPointerUp(PointerEventData eventData) => _target = Vector3.one;

        private void OnDisable()
        {
            _target = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if ((transform.localScale - _target).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _target, Mathf.Min(1f, Time.unscaledDeltaTime * 18f));
            }
        }
    }
}
