using System.Collections;
using System.Collections.Generic;
using BeachPleaseGo.AR;
using BeachPleaseGo.Core;
using BeachPleaseGo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// Player mode. Resolves the Cloud Anchors from SpawnPointStore and puts the artist on the stage.
    /// Detected planes are invisible here (the player only sees the artist).
    /// Backup: after <see cref="manualAfterSeconds"/> (or the "Plasează manual" button) a target ring
    /// appears on the floor in the middle of the screen; tapping the screen places the artist on it.
    /// Tapping again moves a manually placed artist. Tap the artist to start the catch challenge.
    /// </summary>
    [RequireComponent(typeof(CloudAnchorService))]
    public class HuntController : MonoBehaviour
    {
        [SerializeField] private float manualAfterSeconds = 20f;

        private CloudAnchorService _cloud;
        private ARRaycastManager _raycastManager;
        private ARAnchorManager _anchorManager;
        private ARPlaneManager _planeManager;
        private Camera _camera;

        private readonly Dictionary<string, ArtistView> _spawned = new Dictionary<string, ArtistView>();
        private readonly HashSet<string> _manuallyPlaced = new HashSet<string>();
        private readonly HashSet<string> _discovered = new HashSet<string>();
        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        private TextMeshProUGUI _status;
        private Button _manualButton;
        private bool _manualMode;
        private string _lastError;
        private float _startTime;
        private float _nextPlaneHide;

        private GameObject _reticle;
        private bool _reticleOnFloor;
        private ARRaycastHit _reticleHit;

        private void Start()
        {
            _cloud = GetComponent<CloudAnchorService>();
            _raycastManager = FindFirstObjectByType<ARRaycastManager>();
            _anchorManager = FindFirstObjectByType<ARAnchorManager>();
            _planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (_planeManager != null)
            {
                // No visual for planes in player mode: they are still detected (for placing), but never drawn.
                _planeManager.planePrefab = null;
            }

            _camera = Camera.main;
            _startTime = Time.time;

            BuildUI();
            _reticle = CreateReticle();
            Shelly.Say("Mișcă telefonul încet spre scenă, îl caut pe Travis!", ShellyMood.Normal);

            foreach (var spot in SpawnPointStore.Spots)
            {
                if (!string.IsNullOrEmpty(spot.cloudAnchorId))
                {
                    StartCoroutine(ResolveSpot(spot));
                }
            }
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
                () => _spawned.ContainsKey(spot.spotId),
                (anchor, state) =>
                {
                    if (anchor != null)
                    {
                        SpawnArtist(spot, anchor.transform, false);
                    }
                    else
                    {
                        _lastError = CloudAnchorService.Explain(state);
                        EnableManualMode();
                    }
                });
        }

        private void Update()
        {
            if (!_manualMode && Time.time - _startTime > manualAfterSeconds && HasMissingArtists())
            {
                EnableManualMode();
            }

            HidePlanes();
            UpdateReticle();
            HandleTap();
            UpdateStatus();
        }

        /// <summary>Planes are still detected (needed for placing), they are just not drawn.</summary>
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

        private void UpdateReticle()
        {
            _reticleOnFloor = false;
            var wanted = _manualMode && (HasMissingArtists() || _manuallyPlaced.Count > 0) && !CatchFlow.IsRunning;
            if (wanted && _raycastManager != null)
            {
                var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
                if (_raycastManager.Raycast(center, Hits, TrackableType.PlaneWithinPolygon))
                {
                    _reticleHit = Hits[0];
                    _reticleOnFloor = true;
                    _reticle.transform.position = _reticleHit.pose.position + Vector3.up * 0.005f;
                    _reticle.transform.localScale = new Vector3(0.6f, 0.004f, 0.6f) * (0.95f + 0.05f * Mathf.Sin(Time.time * 4f));
                }
            }

            _reticle.SetActive(_reticleOnFloor);
        }

        private void HandleTap()
        {
            if (CatchFlow.IsRunning || !ARInput.TryGetTap(out var screenPos))
            {
                return;
            }

            // 1. Tapped an artist -> catch challenge.
            var ray = _camera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 50f))
            {
                var view = hit.collider.GetComponentInParent<ArtistView>();
                if (view != null)
                {
                    StartCatch(view);
                    return;
                }
            }

            // 2. Manual mode: tap anywhere -> place (or move) the artist on the target ring.
            if (!_manualMode || !_reticleOnFloor)
            {
                return;
            }

            var spot = NextMissingSpot() ?? LastManualSpot();
            if (spot == null)
            {
                return;
            }

            RemoveArtist(spot.spotId);
            var anchor = CreateAnchor(_reticleHit);
            if (anchor != null)
            {
                SpawnArtist(spot, anchor.transform, true);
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

        private void SpawnArtist(SpawnPoint spot, Transform anchor, bool manual)
        {
            if (_spawned.ContainsKey(spot.spotId))
            {
                return;
            }

            var artist = ArtistCatalog.Get(spot.artistId, spot.artistName);
            _spawned[spot.spotId] = ArtistView.Spawn(artist, spot.spotId, anchor, _camera.transform.position);
            if (manual)
            {
                _manuallyPlaced.Add(spot.spotId);
            }

            if (_discovered.Add(spot.spotId))
            {
                GameEvents.RaiseSpotDiscovered(spot.spotId);
            }

            var shown = artist.isSecret && !PlayerProgress.IsCaught(artist.id) ? "un artist secret" : artist.displayName;
            Shelly.Say($"Uite-l pe {shown} pe {spot.displayName}! Atinge-l ca să-l prinzi.", ShellyMood.Surprised);
        }

        private void RemoveArtist(string spotId)
        {
            if (!_spawned.TryGetValue(spotId, out var view))
            {
                return;
            }

            _spawned.Remove(spotId);
            _manuallyPlaced.Remove(spotId);
            if (view != null)
            {
                // The anchor is the artist's parent: removing it removes both.
                Destroy(view.transform.parent != null ? view.transform.parent.gameObject : view.gameObject);
            }
        }

        /// <summary>Debug: puts the next missing artist ~2.5 m in front of the camera.</summary>
        private void SpawnInFront()
        {
            var spot = NextMissingSpot() ?? LastManualSpot();
            if (spot == null)
            {
                return;
            }

            RemoveArtist(spot.spotId);
            var forward = _camera.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude < 0.001f ? Vector3.forward : forward.normalized;
            var position = _camera.transform.position + forward * 2.5f;
            position.y = _camera.transform.position.y - 1.4f; // roughly floor level for a phone held at chest height

            var go = new GameObject($"Anchor {spot.spotId}");
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            go.AddComponent<ARAnchor>();
            SpawnArtist(spot, go.transform, true);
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

        private void EnableManualMode()
        {
            if (_manualMode)
            {
                return;
            }

            _manualMode = true;
            if (HasMissingArtists())
            {
                Shelly.Say("Îndreaptă ținta spre scenă și atinge ecranul ca să-l chemi pe artist!", ShellyMood.Pointing);
            }
        }

        private bool HasMissingArtists() => NextMissingSpot() != null;

        private SpawnPoint NextMissingSpot()
        {
            foreach (var spot in SpawnPointStore.Spots)
            {
                if (!_spawned.ContainsKey(spot.spotId))
                {
                    return spot;
                }
            }

            return null;
        }

        private SpawnPoint LastManualSpot()
        {
            foreach (var spot in SpawnPointStore.Spots)
            {
                if (_manuallyPlaced.Contains(spot.spotId))
                {
                    return spot;
                }
            }

            return null;
        }

        private static GameObject CreateReticle()
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Placement Target";
            Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().material.color = new Color(1f, 0.45f, 0.1f);
            ring.SetActive(false);
            return ring;
        }

        private void BuildUI()
        {
            var ui = new RuntimeUI("Hunt UI");
            _status = ui.AddText(new Vector2(0f, 0.86f), new Vector2(1f, 1f), 34);

            _manualButton = ui.AddButton(new Vector2(0f, 0f), new Vector2(0.34f, 0.08f), "Plasează manual", EnableManualMode);
            ui.AddButton(new Vector2(0.34f, 0f), new Vector2(0.67f, 0.08f), "În fața mea", SpawnInFront);
            ui.AddButton(new Vector2(0.67f, 0f), new Vector2(1f, 0.08f), "Meniu", () => SceneManager.LoadScene(SceneNames.MainMenu));
        }

        private void UpdateStatus()
        {
            var tracking = ARSession.state >= ARSessionState.SessionTracking ? "AR activ" : $"AR: {ARSession.state}";
            string mode;
            if (!_manualMode)
            {
                mode = "caut scena…";
            }
            else if (_reticleOnFloor)
            {
                mode = _manuallyPlaced.Count > 0 && !HasMissingArtists()
                    ? "atinge ecranul ca să-l muți pe ținta portocalie"
                    : "atinge ecranul ca să-l pui pe ținta portocalie";
            }
            else if (HasMissingArtists() || _manuallyPlaced.Count > 0)
            {
                mode = "îndreaptă camera spre podeaua scenei…";
            }
            else
            {
                mode = "artistul e pe scenă";
            }

            var text = $"{tracking} · {mode}\n<b>Shelly:</b> {Shelly.LastLine}";
            if (!string.IsNullOrEmpty(_lastError))
            {
                text += $"\n<color=#FF8080>{_lastError}</color>";
            }

            _status.text = text;
            _manualButton.interactable = !_manualMode;
        }
    }
}
