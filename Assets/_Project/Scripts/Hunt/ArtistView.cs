using System.Collections;
using System.Collections.Generic;
using BeachPleaseGo.Core;
using BeachPleaseGo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Third-party model credits (CC BY 4.0, attribution required):
// - "Travis Scott" 3D model by Vuryos, Sketchfab, licensed under Creative Commons Attribution 4.0
//   (https://creativecommons.org/licenses/by/4.0/). File: Assets/_Project/Artists/TravisScott/Model/travis_scott.glb

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// An artist standing in AR:
    /// - Before being caught in Hunt mode: pure black unlit silhouette, frozen pose, labeled "???".
    /// - After answering all quiz questions correctly: restores original full-color textures, resumes idle animation,
    ///   and shows the artist's real name.
    /// </summary>
    public class ArtistView : MonoBehaviour
    {
        private const float Height = 1.8f;

        public ArtistData Artist { get; private set; }
        public string SpotId { get; private set; }

        private static Material _sharedSilhouetteMaterial;

        private bool _previewFullColor;
        private Transform _visual;
        private Renderer _placeholderRenderer;
        private TextMeshPro _label;
        private Vector3 _visualBasePosition;

        private readonly List<(Renderer renderer, Material[] originals)> _modelRenderers =
            new List<(Renderer, Material[])>();

        private Animation _legacyAnimation;
        private Animator _animator;

        // Mecanim playback without an Animator Controller (used when the clip is set in ArtistData.idleAnimation).
        private PlayableGraph _graph;
        private AnimationClipPlayable _clipPlayable;
        private float _clipLength;

        public static ArtistView Spawn(
            ArtistData artist,
            string spotId,
            Transform anchor,
            Vector3 faceTowards,
            bool previewFullColor = false)
        {
            var go = new GameObject($"Artist {artist.displayName}");
            go.transform.SetParent(anchor, false);
            go.transform.localPosition = Vector3.zero;

            // Turn to face the player (yaw only).
            var look = faceTowards - go.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
            {
                go.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            }

            var view = go.AddComponent<ArtistView>();
            view.Artist = artist;
            view.SpotId = spotId;
            view._previewFullColor = previewFullColor;
            view.Build();
            view.Refresh();
            return view;
        }

        private void OnEnable()
        {
            GameEvents.ArtistCaught += OnArtistCaught;
            PlayerProgress.Changed += OnProgressChanged;
        }

        private void OnDisable()
        {
            GameEvents.ArtistCaught -= OnArtistCaught;
            PlayerProgress.Changed -= OnProgressChanged;
        }

        private void OnArtistCaught(ArtistData caught)
        {
            if (Artist != null && caught != null && caught.id == Artist.id)
            {
                Refresh();
            }
        }

        private void OnProgressChanged()
        {
            if (Artist != null && _label != null)
            {
                Refresh();
            }
        }

        /// <summary>Updates silhouette vs. full-color reveal state, animation, and floating name.</summary>
        public void Refresh()
        {
            if (Artist == null)
            {
                return;
            }

            var locked = !_previewFullColor && !PlayerProgress.IsCaught(Artist.id);
            if (_label != null)
            {
                _label.text = locked ? "???" : Artist.displayName;
            }

            if (_modelRenderers.Count > 0)
            {
                var silhouetteMat = locked ? GetSilhouetteMaterial() : null;
                foreach (var entry in _modelRenderers)
                {
                    if (entry.renderer == null)
                    {
                        continue;
                    }

                    if (locked)
                    {
                        var count = Mathf.Max(1, entry.originals.Length);
                        var blackMats = new Material[count];
                        for (var i = 0; i < count; i++)
                        {
                            blackMats[i] = silhouetteMat ?? CreateFallbackBlackMaterial(entry.originals[Mathf.Min(i, entry.originals.Length - 1)]);
                        }

                        entry.renderer.sharedMaterials = blackMats;
                    }
                    else
                    {
                        entry.renderer.sharedMaterials = entry.originals;
                    }
                }
            }

            if (_placeholderRenderer != null)
            {
                _placeholderRenderer.material.color = locked ? new Color(0.02f, 0.02f, 0.025f) : Artist.placeholderColor;
            }

            SetAnimationPaused(locked);
        }

        public void Celebrate() => StartCoroutine(Punch());

        private void Build()
        {
            var height = Height;
            if (Artist.modelPrefab != null)
            {
                height = Artist.modelHeight > 0.1f ? Artist.modelHeight : Height;
                _visual = Instantiate(Artist.modelPrefab, transform).transform;
                _visual.localPosition = Vector3.zero;
                _visual.localRotation = Quaternion.Euler(0f, Artist.modelYawOffset, 0f);
                FitModel(_visual, height);
                CacheModelRenderers(_visual);
                PlayIdleAnimation(_visual);

                // One collider on the root so the whole body is tappable.
                var col = gameObject.AddComponent<CapsuleCollider>();
                col.height = height;
                col.radius = Mathf.Max(0.3f, height * 0.25f);
                col.center = new Vector3(0f, height / 2f, 0f);
            }
            else
            {
                var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                capsule.name = "Placeholder";
                _visual = capsule.transform;
                _visual.SetParent(transform, false);
                // Unity capsule is 2 m tall and 1 m wide -> 1.8 m x 0.6 m.
                _visual.localScale = new Vector3(0.6f, Height / 2f, 0.6f);
                _visual.localPosition = new Vector3(0f, Height / 2f, 0f);
                _placeholderRenderer = capsule.GetComponent<Renderer>();
            }

            _visualBasePosition = _visual.localPosition;

            var labelGo = new GameObject("Name");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, height + 0.35f, 0f);
            _label = labelGo.AddComponent<TextMeshPro>();
            _label.fontSize = 4f;
            _label.fontStyle = FontStyles.Bold;
            _label.alignment = TextAlignmentOptions.Center;
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            _label.color = Color.white;
            _label.outlineColor = Color.black;
            _label.outlineWidth = 0.2f;
            _label.rectTransform.sizeDelta = new Vector2(4f, 1f);
        }

        private void CacheModelRenderers(Transform model)
        {
            _modelRenderers.Clear();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null)
                {
                    continue;
                }

                var mats = r.sharedMaterials;
                var copy = new Material[mats.Length];
                for (var i = 0; i < mats.Length; i++)
                {
                    copy[i] = mats[i];
                }

                _modelRenderers.Add((r, copy));
            }
        }

        private static Material GetSilhouetteMaterial()
        {
            if (_sharedSilhouetteMaterial != null)
            {
                return _sharedSilhouetteMaterial;
            }

            // Prefer shipped Resources material so URP/Unlit is never stripped in Android builds.
            var shipped = Resources.Load<Material>("Materials/BPG_SilhouetteBlack");
            if (shipped != null)
            {
                _sharedSilhouetteMaterial = shipped;
                return _sharedSilhouetteMaterial;
            }

            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Unlit/Color")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "BPG_SilhouetteBlack_Runtime" };
                var black = new Color(0.015f, 0.015f, 0.02f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", black);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", black);
                mat.color = black;
                _sharedSilhouetteMaterial = mat;
            }

            return _sharedSilhouetteMaterial;
        }

        private static Material CreateFallbackBlackMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }

            var mat = new Material(source) { name = "BPG_SilhouetteFallback" };
            var black = new Color(0.015f, 0.015f, 0.02f, 1f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", black);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", black);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private void SetAnimationPaused(bool paused)
        {
            if (_legacyAnimation != null)
            {
                foreach (AnimationState state in _legacyAnimation)
                {
                    state.speed = paused ? 0f : 1f;
                }

                if (!paused && !_legacyAnimation.isPlaying)
                {
                    _legacyAnimation.Play();
                }
            }

            if (_animator != null)
            {
                _animator.speed = paused ? 0f : 1f;
            }

            if (_graph.IsValid() && _clipPlayable.IsValid())
            {
                _clipPlayable.SetSpeed(paused ? 0.0 : 1.0);
            }
        }

        /// <summary>
        /// Models come in any size and pivot (Sketchfab, Mixamo, AI generators...).
        /// Scale the model to <paramref name="height"/> metres and put it centred, with its feet on the anchor.
        /// </summary>
        private void FitModel(Transform model, float height)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = WorldBounds(renderers);
            if (bounds.size.y > 0.0001f)
            {
                model.localScale *= height / bounds.size.y;
            }

            bounds = WorldBounds(renderers);
            var root = transform.position;
            // Shift so the bottom of the model touches the floor and its centre is above the anchor.
            model.position += new Vector3(root.x - bounds.center.x, root.y - bounds.min.y, root.z - bounds.center.z);
        }

        /// <summary>
        /// Loops the model's animation.
        /// - Legacy import (glTFast "Animation Method: Legacy"): plays the Animation component's clip.
        /// - Mecanim import: plays ArtistData.idleAnimation on the Animator through a PlayableGraph,
        ///   so no Animator Controller asset is needed.
        /// </summary>
        private void PlayIdleAnimation(Transform model)
        {
            var legacy = model.GetComponentInChildren<Animation>();
            if (legacy != null)
            {
                _legacyAnimation = legacy;
                AnimationClip clip = null;
                if (Artist.idleAnimation != null && Artist.idleAnimation.legacy)
                {
                    clip = Artist.idleAnimation;
                    if (legacy.GetClip(clip.name) == null)
                    {
                        legacy.AddClip(clip, clip.name);
                    }
                }
                else if (legacy.clip != null)
                {
                    clip = legacy.clip;
                }
                else
                {
                    foreach (AnimationState state in legacy)
                    {
                        clip = state.clip;
                        break;
                    }
                }

                if (clip != null)
                {
                    legacy.cullingType = AnimationCullingType.AlwaysAnimate;
                    legacy.wrapMode = WrapMode.Loop;
                    foreach (AnimationState state in legacy)
                    {
                        state.wrapMode = WrapMode.Loop;
                    }

                    legacy.Play(clip.name);
                }

                return;
            }

            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                _animator = animator;
            }

            if (Artist.idleAnimation == null || Artist.idleAnimation.legacy)
            {
                return;
            }

            if (animator == null)
            {
                animator = model.gameObject.AddComponent<Animator>();
                _animator = animator;
            }

            if (animator.runtimeAnimatorController != null)
            {
                return; // A controller is set up on the prefab: let it drive the animation.
            }

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _clipPlayable = AnimationPlayableUtilities.PlayClip(animator, Artist.idleAnimation, out _graph);
            _clipLength = Artist.idleAnimation.length;
        }

        private void Update()
        {
            // Manual loop for the Mecanim path (clips imported without "Loop Time" would stop at the end).
            if (_graph.IsValid() && _clipLength > 0f && _clipPlayable.GetTime() >= _clipLength)
            {
                _clipPlayable.SetTime(0);
            }
        }

        private void OnDestroy()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }

        private static Bounds WorldBounds(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null && _label != null)
            {
                // Billboard: the name always faces the camera.
                _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - cam.transform.position);
            }

            if (_placeholderRenderer != null && (_previewFullColor || PlayerProgress.IsCaught(Artist.id)))
            {
                // Small idle "bounce" so the placeholder looks alive once revealed.
                _visual.localPosition = _visualBasePosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.04f);
            }
        }

        private IEnumerator Punch()
        {
            var start = transform.localScale;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                var s = 1f + Mathf.Sin(t / 0.6f * Mathf.PI) * 0.3f;
                transform.localScale = start * s;
                yield return null;
            }

            transform.localScale = start;
        }
    }
}
