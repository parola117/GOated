using System.Collections;
using BeachPleaseGo.Core;
using BeachPleaseGo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.Gameplay
{
    /// <summary>
    /// Selly, the "omniscient" guide: a 3D model standing somewhere in the room, in the Hunt scene.
    /// - appears automatically when the Hunt scene starts (no changes to Vlad's scene needed);
    /// - stands on the floor, about 2 m from the player, to the side of the stage, and always turns towards the player;
    /// - says EVERYTHING that goes through Core.Shelly (Vlad's lines + the quiz lines) in a bubble above his head;
    /// - if he isn't in the frame, the line shows up at the bottom of the screen, with an arrow towards him.
    /// Model: Resources/Shelly/selly.glb (needs the com.unity.meshopt.decompress package, see the README).
    /// </summary>
    public class SellyPresence : MonoBehaviour
    {
        const string ModelResource = "Shelly/selly";
        const string HuntSceneName = "Hunt";

        [SerializeField] float height = 1.75f;
        [SerializeField] float distance = 2.2f;
        [Tooltip("How many degrees to the side of the direction the player is looking at spawn (negative = left).")]
        [SerializeField] float sideAngle = -40f;
        [SerializeField] float turnSpeed = 4f;

        static readonly Color Accent = UIFactory.Hex("#FF8A00");

        Camera cam;
        Transform visual;
        Vector3 visualBase;
        TextMeshPro bubble;
        float bubbleHideAt;
        float talkUntil;
        string currentText = "";

        // 2D caption, for when Selly isn't in the frame.
        GameObject captionRoot;
        TextMeshProUGUI captionText;

        // ───────────────────────────── Automatic startup in Hunt ─────────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded += (scene, _) => TrySpawn(scene);
            TrySpawn(SceneManager.GetActiveScene());
        }

        static void TrySpawn(Scene scene)
        {
            if (scene.name != HuntSceneName) return;
            if (FindAnyObjectByType<SellyPresence>() != null) return;
            var go = new GameObject("Selly");
            SceneManager.MoveGameObjectToScene(go, scene);   // disappears together with the Hunt scene
            go.AddComponent<SellyPresence>();
        }

        // ───────────────────────────── Lifecycle ─────────────────────────────

        void OnEnable()
        {
            Shelly.TextRequested += OnText;
            Shelly.LineRequested += OnLine;
        }

        void OnDisable()
        {
            Shelly.TextRequested -= OnText;
            Shelly.LineRequested -= OnLine;
        }

        IEnumerator Start()
        {
            BuildCaption();

            // Wait for AR tracking (maximum 6 s, so it works in the editor too, without AR).
            float timeout = Time.time + 6f;
            while (ARSession.state < ARSessionState.SessionTracking && Time.time < timeout) yield return null;
            yield return new WaitForSeconds(0.5f);

            cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[Selly] There's no Camera.main in the scene.");
                yield break;
            }

            PlaceInRoom();
            BuildVisual();
            BuildBubble();

            if (!string.IsNullOrEmpty(Shelly.LastLine)) Show(Shelly.LastLine);
            else if (ShellyLines.TryGetText("scan_room", out var text, out _)) Show(text);
        }

        void Update()
        {
            if (cam == null || visual == null) return;

            // Always turns towards the player (yaw only).
            Vector3 toPlayer = cam.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                var target = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
            }

            // "Alive": breathes lightly and bounces while talking.
            float t = Time.time;
            float bob = Mathf.Sin(t * 2f) * 0.01f;
            if (t < talkUntil) bob += Mathf.Abs(Mathf.Sin(t * 12f)) * 0.04f;
            visual.localPosition = visualBase + new Vector3(0f, bob, 0f);

            // The bubble always faces the camera.
            if (bubble != null)
            {
                bubble.transform.rotation = Quaternion.LookRotation(bubble.transform.position - cam.transform.position, Vector3.up);
                if (bubble.gameObject.activeSelf && t > bubbleHideAt) bubble.gameObject.SetActive(false);
            }

            UpdateCaption();
        }

        // ───────────────────────────── Placement ─────────────────────────────

        void PlaceInRoom()
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward = Quaternion.Euler(0f, sideAngle, 0f) * forward.normalized;

            Vector3 pos = cam.transform.position + forward * distance;
            pos.y = FindFloorHeight(cam.transform.position.y - 1.4f);
            transform.position = pos;
        }

        /// <summary>The height of the floor: the lowest horizontal plane detected by ARCore, otherwise an estimate.</summary>
        static float FindFloorHeight(float fallback)
        {
            var planes = FindAnyObjectByType<ARPlaneManager>();
            if (planes == null) return fallback;

            float best = float.MaxValue;
            foreach (var plane in planes.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp && plane.transform.position.y < best)
                    best = plane.transform.position.y;
            }
            return best < float.MaxValue ? best : fallback;
        }

        // ───────────────────────────── Model ─────────────────────────────

        void BuildVisual()
        {
            var prefab = Resources.Load<GameObject>(ModelResource);
            if (prefab != null)
            {
                visual = Instantiate(prefab, transform).transform;
                visual.localPosition = Vector3.zero;
                visual.localRotation = Quaternion.identity;
                FitModel(visual, height);
            }
            else
            {
                Debug.LogWarning("[Selly] Resources/Shelly/selly.glb didn't import (is com.unity.meshopt.decompress missing?). Using a capsule.");
                var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(capsule.GetComponent<Collider>());   // don't intercept taps meant for the artist
                capsule.name = "Selly (placeholder)";
                visual = capsule.transform;
                visual.SetParent(transform, false);
                visual.localScale = new Vector3(0.5f, height / 2f, 0.5f);
                visual.localPosition = new Vector3(0f, height / 2f, 0f);
            }
            visualBase = visual.localPosition;
        }

        /// <summary>Scales the model to <paramref name="targetHeight"/> metres and puts its feet on the floor, centred.</summary>
        void FitModel(Transform model, float targetHeight)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds b = WorldBounds(renderers);
            if (b.size.y > 0.0001f) model.localScale *= targetHeight / b.size.y;

            b = WorldBounds(renderers);
            Vector3 root = transform.position;
            model.position += new Vector3(root.x - b.center.x, root.y - b.min.y, root.z - b.center.z);
        }

        static Bounds WorldBounds(Renderer[] renderers)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ───────────────────────────── Talking ─────────────────────────────

        void OnText(string text, ShellyMood mood) => Show(text);

        void OnLine(string lineId)
        {
            Show(ShellyLines.TryGetText(lineId, out var text, out _) ? text : lineId);
        }

        void Show(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            float duration = Mathf.Clamp(2.5f + text.Length * 0.05f, 3f, 8f);
            bubbleHideAt = Time.time + duration;
            talkUntil = Time.time + Mathf.Min(1.5f, duration);

            if (bubble != null)
            {
                bubble.text = text;
                bubble.gameObject.SetActive(true);
            }
            currentText = text;
        }

        void BuildBubble()
        {
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, height + 0.35f, 0f);
            bubble = go.AddComponent<TextMeshPro>();
            bubble.fontSize = 2.2f;
            bubble.alignment = TextAlignmentOptions.Center;
            bubble.color = Color.white;
            bubble.outlineColor = Color.black;
            bubble.outlineWidth = 0.25f;
            bubble.rectTransform.sizeDelta = new Vector2(2.2f, 1f);
            go.SetActive(false);
        }

        // ───────────────────────────── 2D caption (when Selly isn't in the frame) ─────────────────────────────

        void BuildCaption()
        {
            var canvas = UIFactory.CreateCanvas("Selly_Caption", 50, transform);
            var panel = UIFactory.CreateImage("Panel", canvas.transform, new Color(0.04f, 0.05f, 0.14f, 0.85f));
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0.04f, 0.17f);
            rt.anchorMax = new Vector2(0.96f, 0.26f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            panel.raycastTarget = false;

            captionText = UIFactory.CreateText("Text", panel.transform, "", 34, Color.white, TextAlignmentOptions.Left);
            UIFactory.Stretch(captionText.rectTransform, 30, 30, 10, 10);
            captionRoot = panel.gameObject;
            captionRoot.SetActive(false);
        }

        void UpdateCaption()
        {
            if (captionRoot == null) return;
            bool talking = Time.time < bubbleHideAt;
            bool visible = IsInView();
            bool show = talking && !visible && !CatchFlow.IsRunning;
            if (captionRoot.activeSelf != show) captionRoot.SetActive(show);
            if (!show) return;

            // An arrow towards Selly, so the player knows where to look.
            Vector3 local = cam.transform.InverseTransformPoint(transform.position + Vector3.up * height * 0.5f);
            string left = local.x < 0 ? "◀ " : "";
            string right = local.x >= 0 ? " ▶" : "";
            captionText.text = $"{left}<color=#FF8A00><b>Selly:</b></color> {currentText}{right}";
        }

        bool IsInView()
        {
            Vector3 vp = cam.WorldToViewportPoint(transform.position + Vector3.up * height * 0.6f);
            return vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
        }
    }
}
