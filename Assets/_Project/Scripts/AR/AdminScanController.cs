using System.Collections.Generic;
using BeachPleaseGo.Hunt;
using BeachPleaseGo.UI;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.AR
{
    /// <summary>
    /// Organizer mode: "scan the surroundings" using the coherent Beach Please Go nocturnal glass UI.
    /// 1. Stand where the audience will stand and move the phone slowly in an arc in front of the stage.
    /// 2. Tap the detected floor: the artist preview appears there.
    /// 3. When the map quality is at least "Suficientă", press HOST: the place is saved in Google's cloud
    ///    and the Cloud Anchor ID is stored on the phone (and copied to the clipboard).
    /// </summary>
    [RequireComponent(typeof(CloudAnchorService))]
    public class AdminScanController : MonoBehaviour
    {
        private enum Step
        {
            Scanning,
            Placed,
            Hosting,
            Hosted,
        }

        [SerializeField] private float hostTimeoutSeconds = 90f;

        private CloudAnchorService _cloud;
        private ARRaycastManager _raycastManager;
        private ARAnchorManager _anchorManager;
        private Camera _camera;

        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        private Step _step = Step.Scanning;
        private int _spotIndex;
        private ARAnchor _anchor;
        private FeatureMapQuality _quality = FeatureMapQuality.Insufficient;
        private float _nextQualityCheck;
        private float _lastInsufficientWarning = -100f;
        private string _message = "";
        private string _hostedId = "";

        private TextMeshProUGUI _trackingText;
        private Image _trackingDot;
        private Image _qualityPillBg;
        private Image _qualityPillBorder;
        private Image _qualityPillDot;
        private TextMeshProUGUI _qualityPillText;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _idText;
        private TextMeshProUGUI _spotLabel;
        private Button _hostButton;
        private Image _hostButtonBg;
        private TextMeshProUGUI _hostButtonLabel;

        private SpawnPoint CurrentSpot => SpawnPointStore.Spots[_spotIndex];

        private void Start()
        {
            _cloud = GetComponent<CloudAnchorService>();
            _raycastManager = FindFirstObjectByType<ARRaycastManager>();
            _anchorManager = FindFirstObjectByType<ARAnchorManager>();
            _camera = Camera.main;

            BuildUI();
            _message = "Mișcă telefonul încet în jur pentru a scana împrejurimile, apoi atinge podeaua ca să plasezi artistul.";
        }

        private void Update()
        {
            if (_step != Step.Hosting && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ReturnToMenu();
                return;
            }

            if (Time.time >= _nextQualityCheck && ARSession.state >= ARSessionState.SessionTracking)
            {
                _nextQualityCheck = Time.time + 0.5f;
                _quality = _cloud.EstimateQuality(_camera.transform);
            }

            if ((_step == Step.Scanning || _step == Step.Placed) && ARInput.TryGetTap(out var screenPos))
            {
                TryPlace(screenPos);
            }

            UpdateUI();
        }

        private void ReturnToMenu()
        {
            BeachPleaseNavigation.RequestScreen(BpgScreen.MainMenu);
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        private void TryPlace(Vector2 screenPos)
        {
            if (_raycastManager == null ||
                !_raycastManager.Raycast(screenPos, Hits, TrackableType.PlaneWithinPolygon))
            {
                _message = "Nu văd încă o suprafață acolo. Mișcă telefonul încet până apar planurile detectate.";
                return;
            }

            ClearAnchor();

            var hit = Hits[0];
            if (hit.trackable is ARPlane plane && _anchorManager != null)
            {
                _anchor = _anchorManager.AttachAnchor(plane, hit.pose);
            }

            if (_anchor == null)
            {
                var go = new GameObject("Admin Anchor");
                go.transform.SetPositionAndRotation(hit.pose.position, hit.pose.rotation);
                _anchor = go.AddComponent<ARAnchor>();
            }

            var artist = ArtistCatalog.Get(CurrentSpot.artistId, CurrentSpot.artistName);
            ArtistView.Spawn(artist, CurrentSpot.spotId, _anchor.transform, _camera.transform.position, previewFullColor: true);

            _step = Step.Placed;
            _message = "Artist plasat! Mergi în arc în jurul lui până calitatea e „Bună”, apoi apasă HOST.";
        }

        private void Host()
        {
            if (_step != Step.Placed || _anchor == null)
            {
                _message = "Întâi atinge podeaua ca să plasezi artistul.";
                return;
            }

            // Insufficient quality: the first press warns, a second press within 5 s hosts anyway.
            if (_quality == FeatureMapQuality.Insufficient && Time.time - _lastInsufficientWarning > 5f)
            {
                _lastInsufficientWarning = Time.time;
                _message = "Calitate insuficientă: mergi în arc în jurul artistului, la 1–3 m. " +
                           "Apasă HOST încă o dată în 5 secunde ca să încerci oricum.";
                return;
            }

            _step = Step.Hosting;
            _message = "Se salvează în cloud… ține telefonul îndreptat spre zonă.";
            StartCoroutine(_cloud.Host(_anchor, hostTimeoutSeconds, (success, id, state) =>
            {
                if (success)
                {
                    _hostedId = id;
                    SpawnPointStore.SetAnchor(CurrentSpot.spotId, id);
                    GUIUtility.systemCopyBuffer = id;
                    _step = Step.Hosted;
                    _message = "Salvat! Anchor ID-ul e salvat local și copiat în clipboard. Apasă Testează AR ca să verifici.";
                }
                else
                {
                    _step = Step.Placed;
                    _message = CloudAnchorService.Explain(state);
                }
            }));
        }

        private void NextSpot()
        {
            if (_step == Step.Hosting)
            {
                return;
            }

            _spotIndex = (_spotIndex + 1) % SpawnPointStore.Spots.Count;
            ClearAnchor();
            _step = Step.Scanning;
            _hostedId = "";
            _message = $"Spot schimbat: {CurrentSpot.displayName}. Atinge podeaua unde vrei artistul.";
        }

        private void ResetPlacement()
        {
            if (_step == Step.Hosting)
            {
                return;
            }

            ClearAnchor();
            _step = Step.Scanning;
            _hostedId = "";
            _message = "Resetat. Scanează suprafața și atinge din nou podeaua.";
        }

        private void ClearAnchor()
        {
            if (_anchor != null)
            {
                Destroy(_anchor.gameObject);
                _anchor = null;
            }
        }

        private void BuildUI()
        {
            var canvas = BpgUiKit.CreatePortraitCanvas("AdminScan UI", 10);
            var safeRoot = BpgUiKit.CreateSafeAreaRoot(canvas.transform);

            // Top floating HUD (raycastTarget = false on container & status card so AR floor taps pass straight through)
            var topStack = UIFactory.CreateRect("AdminTopHud", safeRoot);
            topStack.anchorMin = new Vector2(0f, 1f);
            topStack.anchorMax = new Vector2(1f, 1f);
            topStack.pivot = new Vector2(0.5f, 1f);
            topStack.anchoredPosition = Vector2.zero;
            topStack.offsetMin = Vector2.zero;
            topStack.offsetMax = Vector2.zero;

            var topVlg = topStack.gameObject.AddComponent<VerticalLayoutGroup>();
            topVlg.spacing = BpgTheme.Px(10);
            topVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(12)), 0);
            topVlg.childControlWidth = true;
            topVlg.childControlHeight = true;
            topVlg.childForceExpandWidth = true;
            topVlg.childForceExpandHeight = false;
            var topCsf = topStack.gameObject.AddComponent<ContentSizeFitter>();
            topCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Row 1: "< Meniu" pill + "• ADMIN · AR ACTIV" badge
            var navRow = UIFactory.CreateRect("TopNavRow", topStack);
            var navHlg = navRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            navHlg.childAlignment = TextAnchor.MiddleLeft;
            navHlg.childControlWidth = true;
            navHlg.childControlHeight = true;
            navHlg.childForceExpandWidth = false;
            navHlg.childForceExpandHeight = false;

            var backPill = BpgUiKit.CreateRoundedBox("BackToMenuPill", navRow, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderSubtle, 1.1f, true);
            var backBtn = backPill.gameObject.AddComponent<Button>();
            backBtn.targetGraphic = backPill;
            backBtn.transition = Selectable.Transition.None;
            backPill.gameObject.AddComponent<BpgPressScale>();
            backBtn.onClick.AddListener(ReturnToMenu);

            var backHlg = backPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            backHlg.spacing = BpgTheme.Px(5);
            backHlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(9)), Mathf.RoundToInt(BpgTheme.Px(9)));
            backHlg.childAlignment = TextAnchor.MiddleCenter;
            backHlg.childControlWidth = true;
            backHlg.childControlHeight = true;
            backHlg.childForceExpandWidth = false;
            backHlg.childForceExpandHeight = false;
            var backCsf = backPill.gameObject.AddComponent<ContentSizeFitter>();
            backCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            backCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var chevRt = UIFactory.CreateRect("Chevron", backPill.transform);
            BpgUiKit.SetPreferredSize(chevRt, BpgTheme.Px(14), BpgTheme.Px(14));
            var chevImg = chevRt.gameObject.AddComponent<Image>();
            chevImg.sprite = BpgSprites.BackChevronIcon();
            chevImg.color = BpgTheme.TextPrimary;
            chevImg.raycastTarget = false;
            BpgUiKit.CreateLabel("MenuLbl", backPill.transform, "Meniu", 12.5f, BpgTheme.TextPrimary, true);

            var navSp = UIFactory.CreateRect("Spacer", navRow);
            BpgUiKit.SetFlexibleWidth(navSp, 1f);

            var trackPill = BpgUiKit.CreateBadgePill("AdminTrackingPill", navRow, "ADMIN · AR", BpgTheme.BpLime,
                BpgTheme.WithAlpha(BpgTheme.BpOliveDark, 0.92f), true, 9.5f, 12f, 8f);
            _trackingText = trackPill.GetComponentInChildren<TextMeshProUGUI>();
            _trackingDot = trackPill.Find("Dot")?.GetComponent<Image>();

            // Row 2: Frosted dark status & map quality card (raycastTarget = false so taps don't block AR!)
            var statusCard = BpgUiKit.CreateRoundedBox("AdminStatusCard", topStack, BpgTheme.SurfaceGlass, 18, BpgTheme.BorderPurple, 1.15f, false);
            var scVlg = statusCard.gameObject.AddComponent<VerticalLayoutGroup>();
            scVlg.spacing = BpgTheme.Px(8);
            scVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(11)), Mathf.RoundToInt(BpgTheme.Px(11)));
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true;
            scVlg.childForceExpandHeight = false;

            var metaRow = UIFactory.CreateRect("AdminMetaRow", statusCard.transform);
            var mrHlg = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mrHlg.childAlignment = TextAnchor.MiddleLeft;
            mrHlg.childControlWidth = true;
            mrHlg.childControlHeight = true;
            mrHlg.childForceExpandWidth = false;
            mrHlg.childForceExpandHeight = false;

            var eyebrow = BpgUiKit.CreateLabel("Eyebrow", metaRow, "ADMIN · SCANARE", 9.5f, BpgTheme.SubPurpleSoft, true, TextAlignmentOptions.Left, 1.2f);
            BpgUiKit.SetFlexibleWidth(eyebrow.rectTransform, 1f);

            var qualPill = BpgUiKit.CreateBadgePill("QualityPill", metaRow, "HARTĂ: INSUFICIENTĂ", BpgTheme.Danger,
                BpgTheme.WithAlpha(BpgTheme.Danger, 0.16f), true, 8.5f, 9f, 4f);
            _qualityPillBg = qualPill.GetComponent<Image>();
            _qualityPillBorder = qualPill.Find("Border")?.GetComponent<Image>();
            _qualityPillDot = qualPill.Find("Dot")?.GetComponent<Image>();
            _qualityPillText = qualPill.GetComponentInChildren<TextMeshProUGUI>();

            _status = BpgUiKit.CreateLabel("StatusText", statusCard.transform, "", 12f, BpgTheme.TextPrimary, false, TextAlignmentOptions.Left, 0f, true);
            _status.lineSpacing = 5f;

            var div = UIFactory.CreateImage("Divider", statusCard.transform, BpgTheme.WithAlpha(BpgTheme.BorderSubtle, 0.7f));
            div.raycastTarget = false;
            BpgUiKit.SetPreferredSize(div.rectTransform, -1f, BpgTheme.Px(1));

            _idText = BpgUiKit.CreateLabel("AnchorIdText", statusCard.transform, "", 10.5f, BpgTheme.TextSecondary, false, TextAlignmentOptions.Left, 0.2f, true);

            // Bottom floating Glass Action Dock
            var dockWrap = UIFactory.CreateRect("AdminBottomDockWrap", safeRoot);
            dockWrap.anchorMin = new Vector2(0f, 0f);
            dockWrap.anchorMax = new Vector2(1f, 0f);
            dockWrap.pivot = new Vector2(0.5f, 0f);
            dockWrap.offsetMin = new Vector2(BpgTheme.Px(14), BpgTheme.Px(14));
            dockWrap.offsetMax = new Vector2(-BpgTheme.Px(14), BpgTheme.Px(14));

            var dockWrapVlg = dockWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            dockWrapVlg.childControlWidth = true;
            dockWrapVlg.childControlHeight = true;
            dockWrapVlg.childForceExpandWidth = true;
            dockWrapVlg.childForceExpandHeight = false;
            var dockWrapCsf = dockWrap.gameObject.AddComponent<ContentSizeFitter>();
            dockWrapCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var dock = BpgUiKit.CreateRoundedBox("AdminActionDock", dockWrap, BpgTheme.SurfaceGlassStrong, 26, BpgTheme.BorderSubtle, 1.1f, true);
            var dockVlg = dock.gameObject.AddComponent<VerticalLayoutGroup>();
            dockVlg.spacing = BpgTheme.Px(8);
            dockVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(10)), Mathf.RoundToInt(BpgTheme.Px(10)),
                Mathf.RoundToInt(BpgTheme.Px(10)), Mathf.RoundToInt(BpgTheme.Px(10)));
            dockVlg.childControlWidth = true;
            dockVlg.childControlHeight = true;
            dockVlg.childForceExpandWidth = true;
            dockVlg.childForceExpandHeight = false;

            // Row 1: Spot selector + Reset placement
            var row1 = UIFactory.CreateRect("AdminRow1", dock.transform);
            var r1Hlg = row1.gameObject.AddComponent<HorizontalLayoutGroup>();
            r1Hlg.spacing = BpgTheme.Px(8);
            r1Hlg.childControlWidth = true;
            r1Hlg.childControlHeight = true;
            r1Hlg.childForceExpandWidth = true;
            r1Hlg.childForceExpandHeight = false;

            BpgUiKit.CreatePillButton(
                "SpotBtn", row1, "Spot: Scena", 42f,
                BpgTheme.SurfaceElevated, BpgTheme.TextPrimary, BpgTheme.BorderIndigo,
                NextSpot, out _spotLabel, out _, 11.5f, true);

            BpgUiKit.CreatePillButton(
                "ResetBtn", row1, "Resetează", 42f,
                BpgTheme.SurfaceDark, BpgTheme.TextSecondary, BpgTheme.BorderSubtle,
                ResetPlacement, out _, out _, 11.5f, true);

            // Row 2: HOST (Primary CTA) + Testează AR
            var row2 = UIFactory.CreateRect("AdminRow2", dock.transform);
            var r2Hlg = row2.gameObject.AddComponent<HorizontalLayoutGroup>();
            r2Hlg.spacing = BpgTheme.Px(8);
            r2Hlg.childControlWidth = true;
            r2Hlg.childControlHeight = true;
            r2Hlg.childForceExpandWidth = true;
            r2Hlg.childForceExpandHeight = false;

            _hostButton = BpgUiKit.CreatePillButton(
                "HostBtn", row2, "HOST", 46f,
                BpgTheme.BpLime, BpgTheme.TextInverse, null,
                Host, out _hostButtonLabel, out _hostButtonBg, 13f, true);

            BpgUiKit.CreatePillButton(
                "TestHuntBtn", row2, "Testează AR", 46f,
                BpgTheme.SubPurpleDark, BpgTheme.SubPurpleSoft, BpgTheme.BorderPurple,
                () => SceneManager.LoadScene(SceneNames.Hunt), out _, out _, 12.5f, true);
        }

        private void UpdateUI()
        {
            bool isTracking = ARSession.state >= ARSessionState.SessionTracking;
            if (_trackingText != null)
            {
                _trackingText.text = isTracking ? "ADMIN · AR ACTIV" : $"AR · {ARSession.state.ToString().ToUpperInvariant()}";
                _trackingText.color = isTracking ? BpgTheme.BpLime : BpgTheme.SubBlueSoft;
            }
            if (_trackingDot != null)
            {
                _trackingDot.color = isTracking ? BpgTheme.BpLime : BpgTheme.SubBlueSoft;
            }

            Color qualColor;
            string qualLabel;
            switch (_quality)
            {
                case FeatureMapQuality.Good:
                    qualColor = BpgTheme.BpLime;
                    qualLabel = "HARTĂ: BUNĂ";
                    break;
                case FeatureMapQuality.Sufficient:
                    qualColor = BpgTheme.BpChartreuse;
                    qualLabel = "HARTĂ: SUFICIENTĂ";
                    break;
                default:
                    qualColor = BpgTheme.Danger;
                    qualLabel = "HARTĂ: INSUFICIENTĂ";
                    break;
            }

            if (_qualityPillText != null)
            {
                _qualityPillText.text = qualLabel;
                _qualityPillText.color = qualColor;
            }
            if (_qualityPillDot != null) _qualityPillDot.color = qualColor;
            if (_qualityPillBg != null) _qualityPillBg.color = BpgTheme.WithAlpha(qualColor, 0.16f);
            if (_qualityPillBorder != null) _qualityPillBorder.color = BpgTheme.WithAlpha(qualColor, 0.65f);

            if (_status != null)
            {
                _status.text = _message;
            }

            var saved = string.IsNullOrEmpty(_hostedId) ? CurrentSpot.cloudAnchorId : _hostedId;
            if (_idText != null)
            {
                _idText.text = string.IsNullOrEmpty(saved)
                    ? "<color=#6E799E>Niciun Cloud Anchor salvat pentru acest spot.</color>"
                    : $"<color=#6E799E>Anchor ID:</color> <color=#78A9F5><b>{saved}</b></color>";
            }

            if (_spotLabel != null)
            {
                _spotLabel.text = $"Spot: {CurrentSpot.displayName}";
            }

            if (_hostButton != null)
            {
                bool canHost = _step == Step.Placed;
                _hostButton.interactable = canHost;
                if (_hostButtonLabel != null && _hostButtonBg != null)
                {
                    if (_step == Step.Hosting)
                    {
                        _hostButtonLabel.text = "Se salvează…";
                        _hostButtonLabel.color = BpgTheme.SubPurpleSoft;
                        _hostButtonBg.color = BpgTheme.SubPurpleDark;
                    }
                    else if (canHost)
                    {
                        _hostButtonLabel.text = "HOST";
                        _hostButtonLabel.color = BpgTheme.TextInverse;
                        _hostButtonBg.color = BpgTheme.BpLime;
                    }
                    else
                    {
                        _hostButtonLabel.text = _step == Step.Hosted ? "SALVAT" : "HOST";
                        _hostButtonLabel.color = _step == Step.Hosted ? BpgTheme.BpLime : BpgTheme.TextMuted;
                        _hostButtonBg.color = _step == Step.Hosted ? BpgTheme.BpOliveDark : BpgTheme.SurfaceDark;
                    }
                }
            }
        }
    }
}
