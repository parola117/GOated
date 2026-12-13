using System.Collections;
using System.Collections.Generic;
using BeachPleaseGo.AR;
using BeachPleaseGo.Core;
using BeachPleaseGo.Progression;
using BeachPleaseGo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// Player AR mode. Automatically places the artist without requiring manual placement:
    /// 1. Resolves any Cloud Anchor saved via AdminScan (from SpawnPointStore) to place the artist on the scanned spot.
    /// 2. If no Cloud Anchor resolves within <see cref="autoSpawnAfterSeconds"/> (or resolving fails / no anchor exists),
    ///    automatically spawns the artist in front of the player (on a detected floor plane if available, otherwise ~2.5 m ahead).
    ///    If a Cloud Anchor finishes resolving later, the artist snaps seamlessly onto the scanned anchor.
    /// Tap the artist to start the catch challenge.
    /// </summary>
    [RequireComponent(typeof(CloudAnchorService))]
    public class HuntController : MonoBehaviour
    {
        [SerializeField] private float autoSpawnAfterSeconds = 4f;
        [SerializeField] private float fallbackDistanceMeters = 2.5f;

        private CloudAnchorService _cloud;
        private ARRaycastManager _raycastManager;
        private ARAnchorManager _anchorManager;
        private ARPlaneManager _planeManager;
        private Camera _camera;

        private readonly Dictionary<string, ArtistView> _spawned = new Dictionary<string, ArtistView>();
        private readonly HashSet<string> _cloudResolved = new HashSet<string>();
        private readonly HashSet<string> _discovered = new HashSet<string>();
        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        private RectTransform _huntHudRoot;
        private TextMeshProUGUI _trackingText;
        private Image _trackingDot;
        private TextMeshProUGUI _status;
        private string _lastError;
        private float _nextPlaneHide;

        private void Start()
        {
            _cloud = GetComponent<CloudAnchorService>();
            _raycastManager = FindFirstObjectByType<ARRaycastManager>();
            _anchorManager = FindFirstObjectByType<ARAnchorManager>();
            _planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (_planeManager != null)
            {
                // No visual for planes in player mode: they are still detected (for grounding), but never drawn.
                _planeManager.planePrefab = null;
            }

            _camera = Camera.main;

            BuildUI();
            Shelly.Say("Mișcă telefonul încet, îl aduc pe artist în fața ta!", ShellyMood.Normal);

            bool hasAnyCloudAnchor = false;
            foreach (var spot in SpawnPointStore.Spots)
            {
                if (!string.IsNullOrEmpty(spot.cloudAnchorId))
                {
                    hasAnyCloudAnchor = true;
                    StartCoroutine(ResolveSpot(spot));
                }
            }

            StartCoroutine(AutoSpawnMissingSpots(hasAnyCloudAnchor ? autoSpawnAfterSeconds : 1.2f));
        }

        private IEnumerator ResolveSpot(SpawnPoint spot)
        {
            // Wait until AR tracking is running, resolving needs camera frames.
            while (ARSession.state < ARSessionState.SessionTracking)
            {
                yield return null;
            }

            yield return _cloud.Resolve(
                spot.cloudAnchorId,
                () => _cloudResolved.Contains(spot.spotId),
                (anchor, state) =>
                {
                    if (anchor != null)
                    {
                        _cloudResolved.Add(spot.spotId);
                        _lastError = null;
                        // Replace any temporary auto-spawned artist with the exact Admin-scanned Cloud Anchor.
                        RemoveArtist(spot.spotId);
                        SpawnArtist(spot, anchor.transform, true);
                    }
                    else
                    {
                        // Cloud anchor couldn't resolve (e.g., different room or unauthorized) -> spawn in front immediately.
                        if (!_spawned.ContainsKey(spot.spotId))
                        {
                            SpawnAutomaticallyInFront(spot);
                        }
                    }
                });
        }

        private IEnumerator AutoSpawnMissingSpots(float delaySeconds)
        {
            float waitStart = Time.time;
            // Wait for AR tracking, or proceed after 2.5s if running in Editor without AR hardware.
            while (ARSession.state < ARSessionState.SessionTracking && Time.time - waitStart < 2.5f)
            {
                yield return null;
            }

            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            foreach (var spot in SpawnPointStore.Spots)
            {
                if (!_spawned.ContainsKey(spot.spotId))
                {
                    SpawnAutomaticallyInFront(spot);
                }
            }
        }

        private void Update()
        {
            if (!CatchFlow.IsRunning && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                BeachPleaseNavigation.RequestScreen(BpgScreen.Map);
                SceneManager.LoadScene(SceneNames.MainMenu);
                return;
            }

            HidePlanes();
            HandleTap();
            UpdateStatus();
        }

        /// <summary>Planes are still detected (needed for grounding), they are just not drawn.</summary>
        private void HidePlanes()
        {
            if (_planeManager == null || Time.time < _nextPlaneHide)
            {
                return;
            }

            // Safety net for planes created before Start: the visualizer re-enables renderers by itself,
            // so it is switched off first, then the renderers.
            _nextPlaneHide = Time.time + 0.25f;
            foreach (var plane in _planeManager.trackables)
            {
                foreach (var visualizer in plane.GetComponentsInChildren<ARPlaneMeshVisualizer>())
                {
                    visualizer.enabled = false;
                }

                foreach (var r in plane.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = false;
                }
            }
        }

        private void HandleTap()
        {
            if (CatchFlow.IsRunning || _camera == null || !ARInput.TryGetTap(out var screenPos))
            {
                return;
            }

            // Tapped an artist -> catch challenge.
            var ray = _camera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 50f))
            {
                var view = hit.collider.GetComponentInParent<ArtistView>();
                if (view != null)
                {
                    StartCatch(view);
                }
            }
        }

        private void StartCatch(ArtistView view)
        {
            CatchFlow.Begin(view.Artist, success =>
            {
                view.Refresh();
                if (success)
                {
                    view.Celebrate();
                    Shelly.Say($"L-ai prins pe {view.Artist.displayName}! +{view.Artist.xpReward} XP", ShellyMood.Happy);
                }
                else
                {
                    Shelly.Say("A scăpat... mai încearcă!", ShellyMood.Sad);
                }
            });
        }

        private void SpawnArtist(SpawnPoint spot, Transform anchor, bool fromCloudAnchor)
        {
            if (_spawned.ContainsKey(spot.spotId))
            {
                return;
            }

            var artist = ArtistCatalog.Get(spot.artistId, spot.artistName);
            var lookTarget = _camera != null ? _camera.transform.position : Vector3.zero;
            _spawned[spot.spotId] = ArtistView.Spawn(artist, spot.spotId, anchor, lookTarget);

            if (_discovered.Add(spot.spotId))
            {
                GameEvents.RaiseSpotDiscovered(spot.spotId);
            }

            var shown = !PlayerProgress.IsCaught(artist.id) ? "un artist secret" : artist.displayName;
            var where = fromCloudAnchor ? $"pe {spot.displayName}" : "chiar în fața ta";
            Shelly.Say($"Uite-l pe {shown} {where}! Atinge-l ca să-l prinzi.", ShellyMood.Surprised);
        }

        private void RemoveArtist(string spotId)
        {
            if (!_spawned.TryGetValue(spotId, out var view))
            {
                return;
            }

            _spawned.Remove(spotId);
            if (view != null)
            {
                // The anchor is the artist's parent: removing it removes both.
                Destroy(view.transform.parent != null ? view.transform.parent.gameObject : view.gameObject);
            }
        }

        /// <summary>Automatically places the artist on the floor in front of the camera (or ~2.5 m ahead if no plane is ready).</summary>
        private void SpawnAutomaticallyInFront(SpawnPoint spot)
        {
            if (spot == null || _camera == null || _spawned.ContainsKey(spot.spotId))
            {
                return;
            }

            // Prefer a real detected floor surface right in front of the user if ARCore already found one.
            if (_raycastManager != null)
            {
                var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);
                if (_raycastManager.Raycast(center, Hits, TrackableType.PlaneWithinPolygon))
                {
                    var floorAnchor = CreateAnchor(Hits[0]);
                    if (floorAnchor != null)
                    {
                        SpawnArtist(spot, floorAnchor.transform, false);
                        return;
                    }
                }
            }

            var forward = _camera.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude < 0.001f ? Vector3.forward : forward.normalized;
            var position = _camera.transform.position + forward * fallbackDistanceMeters;
            position.y = _camera.transform.position.y - 1.35f; // roughly floor level for a phone held at chest height

            var go = new GameObject($"Anchor {spot.spotId}");
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            go.AddComponent<ARAnchor>();
            SpawnArtist(spot, go.transform, false);
        }

        private ARAnchor CreateAnchor(ARRaycastHit hit)
        {
            if (_anchorManager != null && hit.trackable is ARPlane plane)
            {
                return _anchorManager.AttachAnchor(plane, hit.pose);
            }

            var go = new GameObject("Anchor");
            go.transform.SetPositionAndRotation(hit.pose.position, hit.pose.rotation);
            return go.AddComponent<ARAnchor>();
        }

        private void BuildUI()
        {
            var canvas = BpgUiKit.CreatePortraitCanvas("Hunt UI", 10);
            _huntHudRoot = BpgUiKit.CreateSafeAreaRoot(canvas.transform);

            // Top floating HUD stack (no full-screen raycast blocker so AR artist taps pass straight through!)
            var topStack = UIFactory.CreateRect("HuntTopHud", _huntHudRoot);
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

            // Row 1: "< Map" pill + "• AR ACTIV" badge
            var navRow = UIFactory.CreateRect("TopNavRow", topStack);
            var navHlg = navRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            navHlg.childAlignment = TextAnchor.MiddleLeft;
            navHlg.childControlWidth = true;
            navHlg.childControlHeight = true;
            navHlg.childForceExpandWidth = false;
            navHlg.childForceExpandHeight = false;

            var backPill = BpgUiKit.CreateRoundedBox("BackToMapPill", navRow, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderSubtle, 1.1f, true);
            var backBtn = backPill.gameObject.AddComponent<Button>();
            backBtn.targetGraphic = backPill;
            backBtn.transition = Selectable.Transition.None;
            backPill.gameObject.AddComponent<BpgPressScale>();
            backBtn.onClick.AddListener(() =>
            {
                BeachPleaseNavigation.RequestScreen(BpgScreen.Map);
                SceneManager.LoadScene(SceneNames.MainMenu);
            });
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
            BpgUiKit.CreateLabel("MapLbl", backPill.transform, "Map", 12.5f, BpgTheme.TextPrimary, true);

            var navSp = UIFactory.CreateRect("Spacer", navRow);
            BpgUiKit.SetFlexibleWidth(navSp, 1f);

            var trackPill = BpgUiKit.CreateBadgePill("ArTrackingPill", navRow, "AR SCANNING", BpgTheme.BpLime,
                BpgTheme.WithAlpha(BpgTheme.BpOliveDark, 0.92f), true, 9.5f, 12f, 8f);
            _trackingText = trackPill.GetComponentInChildren<TextMeshProUGUI>();
            _trackingDot = trackPill.Find("Dot")?.GetComponent<Image>();

            // Row 2: Frosted dark status & Shelly whisper card (raycastTarget = false so taps don't block AR!)
            var statusCard = BpgUiKit.CreateRoundedBox("StatusCard", topStack, BpgTheme.SurfaceGlass, 18, BpgTheme.BorderSubtle, 1.1f, false);
            var scVlg = statusCard.gameObject.AddComponent<VerticalLayoutGroup>();
            scVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(10)), Mathf.RoundToInt(BpgTheme.Px(10)));
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true;
            scVlg.childForceExpandHeight = false;

            _status = BpgUiKit.CreateLabel("StatusText", statusCard.transform, "", 12f, BpgTheme.TextPrimary, false, TextAlignmentOptions.Left, 0f, true);
            _status.lineSpacing = 6f;

            // Minimal bottom floating dock: clean "Meniu" pill only (no manual placement buttons)
            var dockWrap = UIFactory.CreateRect("HuntBottomDockWrap", _huntHudRoot);
            dockWrap.anchorMin = new Vector2(0.5f, 0f);
            dockWrap.anchorMax = new Vector2(0.5f, 0f);
            dockWrap.pivot = new Vector2(0.5f, 0f);
            dockWrap.anchoredPosition = new Vector2(0f, BpgTheme.Px(16));
            dockWrap.sizeDelta = new Vector2(BpgTheme.Px(176), BpgTheme.Px(58));

            var dock = BpgUiKit.CreateRoundedBox("HuntActionDock", dockWrap, BpgTheme.SurfaceGlassStrong, 28, BpgTheme.BorderSubtle, 1.1f, true);
            UIFactory.Stretch(dock.rectTransform);

            var dockHlg = dock.gameObject.AddComponent<HorizontalLayoutGroup>();
            dockHlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(8)), Mathf.RoundToInt(BpgTheme.Px(8)),
                Mathf.RoundToInt(BpgTheme.Px(6)), Mathf.RoundToInt(BpgTheme.Px(6)));
            dockHlg.childAlignment = TextAnchor.MiddleCenter;
            dockHlg.childControlWidth = true;
            dockHlg.childControlHeight = true;
            dockHlg.childForceExpandWidth = true;
            dockHlg.childForceExpandHeight = false;

            BpgUiKit.CreatePillButton(
                "MenuBtn", dock.transform, "Meniu", 44f,
                BpgTheme.SurfaceElevated, BpgTheme.TextPrimary, BpgTheme.BorderIndigo,
                () =>
                {
                    BeachPleaseNavigation.RequestScreen(BpgScreen.MainMenu);
                    SceneManager.LoadScene(SceneNames.MainMenu);
                }, out _, out _, 12.5f, true);
        }

        private void UpdateStatus()
        {
            if (_huntHudRoot != null)
            {
                bool hudVisible = !CatchFlow.IsRunning;
                if (_huntHudRoot.gameObject.activeSelf != hudVisible)
                {
                    _huntHudRoot.gameObject.SetActive(hudVisible);
                }
            }

            bool isTracking = ARSession.state >= ARSessionState.SessionTracking;
            if (_trackingText != null)
            {
                _trackingText.text = isTracking ? "AR ACTIV" : $"AR · {ARSession.state.ToString().ToUpperInvariant()}";
                _trackingText.color = isTracking ? BpgTheme.BpLime : BpgTheme.SubBlueSoft;
            }
            if (_trackingDot != null)
            {
                _trackingDot.color = isTracking ? BpgTheme.BpLime : BpgTheme.SubBlueSoft;
            }

            string mode;
            if (_spawned.Count == 0)
            {
                mode = "caut artistul în AR…";
            }
            else if (_cloudResolved.Count > 0)
            {
                mode = "artistul e pe scenă — atinge-l!";
            }
            else
            {
                mode = "artistul e în fața ta — atinge-l!";
            }

            var text = $"<color=#A6B1D4>AR SCAN ·</color> <b>{mode}</b>\n<color=#BAF13C><b>Shelly:</b></color> {Shelly.LastLine}";
            if (!string.IsNullOrEmpty(_lastError) && _spawned.Count == 0)
            {
                text += $"\n<color=#FF5A5F>{_lastError}</color>";
            }

            _status.text = text;
        }
    }
}
