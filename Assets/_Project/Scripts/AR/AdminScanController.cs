using System.Collections.Generic;
using BeachPleaseGo.Hunt;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.AR
{
    /// <summary>
    /// Organizer mode: "scan the hall".
    /// 1. Stand where the audience will stand and move the phone slowly in an arc in front of the stage.
    /// 2. Tap the stage floor: the artist preview appears there.
    /// 3. When the map quality is at least "Suficient", press Host: the place is saved in Google's cloud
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

        private TextMeshProUGUI _status;
        private TextMeshProUGUI _idText;
        private Button _spotButton;
        private Button _hostButton;

        private SpawnPoint CurrentSpot => SpawnPointStore.Spots[_spotIndex];

        private void Start()
        {
            _cloud = GetComponent<CloudAnchorService>();
            _raycastManager = FindFirstObjectByType<ARRaycastManager>();
            _anchorManager = FindFirstObjectByType<ARAnchorManager>();
            _camera = Camera.main;

            BuildUI();
            _message = "Stai unde va sta publicul și mișcă telefonul încet, în arc, în fața scenei.";
        }

        private void Update()
        {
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

        private void TryPlace(Vector2 screenPos)
        {
            if (_raycastManager == null ||
                !_raycastManager.Raycast(screenPos, Hits, TrackableType.PlaneWithinPolygon))
            {
                _message = "Nu văd încă podeaua scenei acolo. Mișcă telefonul până apar suprafețele detectate.";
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
            ArtistView.Spawn(artist, CurrentSpot.spotId, _anchor.transform, _camera.transform.position);

            _step = Step.Placed;
            _message = "Plasat! Mai mișcă telefonul în jurul lui până calitatea e „Bună”, apoi apasă Host.";
        }

        private void Host()
        {
            if (_step != Step.Placed || _anchor == null)
            {
                _message = "Întâi atinge podeaua scenei ca să plasezi artistul.";
                return;
            }

            // Insufficient quality: the first press warns, a second press within 5 s hosts anyway.
            if (_quality == FeatureMapQuality.Insufficient && Time.time - _lastInsufficientWarning > 5f)
            {
                _lastInsufficientWarning = Time.time;
                _message = "Calitate insuficientă: mergi în arc în jurul capsulei, la 1–3 m. " +
                           "Apasă HOST încă o dată în 5 secunde ca să încerci oricum.";
                return;
            }

            _step = Step.Hosting;
            _message = "Se salvează în cloud… ține telefonul spre scenă.";
            StartCoroutine(_cloud.Host(_anchor, hostTimeoutSeconds, (success, id, state) =>
            {
                if (success)
                {
                    _hostedId = id;
                    SpawnPointStore.SetAnchor(CurrentSpot.spotId, id);
                    GUIUtility.systemCopyBuffer = id;
                    _step = Step.Hosted;
                    _message = "Salvat! ID-ul e copiat în clipboard. Trimite-l lui Vlad ca să-l pună în Resources/spawnpoints.json.";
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
            _message = "Resetat. Atinge din nou podeaua scenei.";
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
            var ui = new RuntimeUI("AdminScan UI");
            _status = ui.AddText(new Vector2(0f, 0.80f), new Vector2(1f, 1f), 32);
            _idText = ui.AddText(new Vector2(0f, 0.17f), new Vector2(1f, 0.25f), 28);

            _spotButton = ui.AddButton(new Vector2(0f, 0.08f), new Vector2(0.5f, 0.16f), "Spot", NextSpot);
            ui.AddButton(new Vector2(0.5f, 0.08f), new Vector2(1f, 0.16f), "Resetează", ResetPlacement);
            _hostButton = ui.AddButton(new Vector2(0f, 0f), new Vector2(0.34f, 0.08f), "HOST", Host);
            ui.AddButton(new Vector2(0.34f, 0f), new Vector2(0.67f, 0.08f), "Testează", () => SceneManager.LoadScene(SceneNames.Hunt));
            ui.AddButton(new Vector2(0.67f, 0f), new Vector2(1f, 0.08f), "Meniu", () => SceneManager.LoadScene(SceneNames.MainMenu));
        }

        private void UpdateUI()
        {
            string qualityText;
            switch (_quality)
            {
                case FeatureMapQuality.Good:
                    qualityText = "<color=#60FF60>BUNĂ</color>";
                    break;
                case FeatureMapQuality.Sufficient:
                    qualityText = "<color=#FFE060>SUFICIENTĂ</color>";
                    break;
                default:
                    qualityText = "<color=#FF6060>INSUFICIENTĂ</color>";
                    break;
            }

            var tracking = ARSession.state >= ARSessionState.SessionTracking ? "AR activ" : $"AR: {ARSession.state}";
            _status.text = $"<b>ADMIN · Scanare</b> · {tracking}\nCalitate hartă: {qualityText}\n{_message}";

            var saved = string.IsNullOrEmpty(_hostedId) ? CurrentSpot.cloudAnchorId : _hostedId;
            _idText.text = string.IsNullOrEmpty(saved)
                ? "Niciun anchor salvat pentru acest spot."
                : $"Anchor ID: <b>{saved}</b>";

            RuntimeUI.SetLabel(_spotButton, $"Spot: {CurrentSpot.displayName}");
            RuntimeUI.SetLabel(_hostButton, _step == Step.Hosting ? "Se salvează…" : "HOST");
            _hostButton.interactable = _step == Step.Placed;
        }
    }
}
