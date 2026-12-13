using System.Collections.Generic;
using System.IO;
using BeachPleaseGo.AR;
using BeachPleaseGo.Hunt;
using Google.XR.ARCoreExtensions;
using Google.XR.ARCoreExtensions.Internal;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace BeachPleaseGo.EditorTools
{
    /// <summary>
    /// One-click project setup, from the "BeachPleaseGO" menu in the Unity menu bar.
    /// 1. Configures ARCore Extensions (Keyless auth + Cloud Anchors).
    /// 2. Creates the MainMenu, Hunt and AdminScan scenes and puts them in the build list.
    /// </summary>
    public static class BeachPleaseGoSetup
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string ConfigPath = SettingsFolder + "/BPG_ARCoreExtensionsConfig.asset";
        private const string PlanePrefabPath = "Assets/Prefabs/AR Default Plane.prefab";

        private static string ScenePath(string sceneName) => $"{ScenesFolder}/{sceneName}.unity";

        [MenuItem("BeachPleaseGO/1. Configurează ARCore (Keyless + Cloud Anchors)", false, 1)]
        public static void ConfigureARCore()
        {
            var settings = ARCoreExtensionsProjectSettings.Instance;
            settings.AndroidAuthenticationStrategySetting = AndroidAuthenticationStrategy.Keyless;
            settings.CloudAnchorEnabled = true;
            settings.Save();

            GetOrCreateConfig();
            AssetDatabase.SaveAssets();

            Debug.Log("[BeachPleaseGO] ARCore configurat: Keyless + Cloud Anchors activ. " +
                      "Verifică în Edit > Project Settings > XR Plug-in Management > ARCore Extensions.");
            EditorUtility.DisplayDialog("BeachPleaseGO",
                "ARCore e configurat:\n• Android Authentication: Keyless\n• Cloud Anchors: activ", "OK");
        }

        [MenuItem("BeachPleaseGO/2. Creează scenele (MainMenu, Hunt, AdminScan)", false, 2)]
        public static void CreateScenes()
        {
            var exists = File.Exists(ScenePath(SceneNames.Hunt)) || File.Exists(ScenePath(SceneNames.AdminScan)) ||
                         File.Exists(ScenePath(SceneNames.MainMenu));
            if (exists && !EditorUtility.DisplayDialog("BeachPleaseGO",
                    "Scenele există deja. Le recreez de la zero? (modificările făcute de mână în ele se pierd)",
                    "Da, recreează", "Anulează"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Directory.CreateDirectory(ScenesFolder);
            var config = GetOrCreateConfig();

            CreateMenuScene();
            CreateARScene(SceneNames.Hunt, typeof(HuntController), config, false);
            CreateARScene(SceneNames.AdminScan, typeof(AdminScanController), config, true);
            UpdateBuildScenes();

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath(SceneNames.MainMenu));
            EditorUtility.DisplayDialog("BeachPleaseGO",
                "Scenele MainMenu, Hunt și AdminScan au fost create în Assets/_Project/Scenes " +
                "și puse primele în Build Profiles > Scene List.", "OK");
        }

        private const string TravisModelPath = "Assets/_Project/Artists/TravisScott/Model/travis_scott.glb";
        private const string TravisDataFolder = "Assets/_Project/Artists/TravisScott/Resources/Artists";
        private const string TravisDataPath = TravisDataFolder + "/TravisScott.asset";

        [MenuItem("BeachPleaseGO/3. Creează fișa lui Travis Scott (model 3D + animație)", false, 3)]
        public static void CreateTravisArtistData()
        {
            if (!File.Exists(TravisModelPath))
            {
                EditorUtility.DisplayDialog("BeachPleaseGO", $"Nu găsesc modelul la:\n{TravisModelPath}", "OK");
                return;
            }

            // 1. Make sure the .glb is imported by glTFast, with Legacy animation.
            AssetDatabase.ImportAsset(TravisModelPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(TravisModelPath);
            if (importer == null || importer.GetType().Name != "GltfImporter")
            {
                EditorUtility.DisplayDialog("BeachPleaseGO",
                    "Fișierul .glb nu e importat de glTFast.\n\nVerifică în Window > Package Manager că pachetul " +
                    "„Unity glTFast” (com.unity.cloud.gltfast) e instalat, apoi rulează din nou opțiunea.", "OK");
                return;
            }

            var serialized = new SerializedObject(importer);
            var animationMethod = serialized.FindProperty("importSettings.animationMethod");
            if (animationMethod != null && animationMethod.intValue != 1) // GLTFast.AnimationMethod.Legacy
            {
                animationMethod.intValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(TravisModelPath);
            if (model == null)
            {
                EditorUtility.DisplayDialog("BeachPleaseGO",
                    "glTFast nu a reușit să importe modelul. Uită-te în Console după erori roșii.", "OK");
                return;
            }

            // 2. Create (or update) the ArtistData asset in a Resources/Artists folder (ArtistCatalog loads it from there).
            Directory.CreateDirectory(TravisDataFolder);
            AssetDatabase.Refresh();
            var data = AssetDatabase.LoadAssetAtPath<BeachPleaseGo.Core.ArtistData>(TravisDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BeachPleaseGo.Core.ArtistData>();
                AssetDatabase.CreateAsset(data, TravisDataPath);
            }

            data.id = "travis_scott";
            data.displayName = "Travis Scott";
            data.isSecret = false;
            data.modelPrefab = model;
            data.modelHeight = 1.8f;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            Selection.activeObject = data;
            EditorGUIUtility.PingObject(data);
            EditorUtility.DisplayDialog("BeachPleaseGO",
                "Fișa lui Travis Scott a fost creată:\n" + TravisDataPath +
                "\n\nModel: travis_scott.glb (animație Legacy, pornește automat în buclă).", "OK");
        }

        private static ARCoreExtensionsConfig GetOrCreateConfig()
        {
            Directory.CreateDirectory(SettingsFolder);
            var config = AssetDatabase.LoadAssetAtPath<ARCoreExtensionsConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<ARCoreExtensionsConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            config.CloudAnchorMode = CloudAnchorMode.Enabled;
            EditorUtility.SetDirty(config);
            return config;
        }

        private static void CreateMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.043f, 0.055f, 0.102f);

            new GameObject("Main Menu", typeof(MainMenuController));
            EditorSceneManager.SaveScene(scene, ScenePath(SceneNames.MainMenu));
        }

        private static void CreateARScene(string sceneName, System.Type controllerType, ARCoreExtensionsConfig config, bool showPlanes)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // AR Session
            var sessionGo = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));

            // XR Origin (Mobile AR) + Camera Offset + AR Camera
            var originGo = new GameObject("XR Origin", typeof(XROrigin), typeof(ARPlaneManager),
                typeof(ARRaycastManager), typeof(ARAnchorManager));
            var offsetGo = new GameObject("Camera Offset");
            offsetGo.transform.SetParent(originGo.transform, false);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(ARCameraManager), typeof(ARCameraBackground), typeof(TrackedPoseDriver));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offsetGo.transform, false);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Color;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;

            var poseDriver = camGo.GetComponent<TrackedPoseDriver>();
            var position = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            poseDriver.positionInput = new InputActionProperty(position);
            poseDriver.rotationInput = new InputActionProperty(rotation);

            var origin = originGo.GetComponent<XROrigin>();
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offsetGo;

            var planeManager = originGo.GetComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            var planePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlanePrefabPath);
            if (!showPlanes)
            {
                // Player mode: planes are detected (for placing) but never drawn.
            }
            else if (planePrefab != null)
            {
                planeManager.planePrefab = planePrefab;
            }
            else
            {
                Debug.LogWarning($"[BeachPleaseGO] Nu găsesc {PlanePrefabPath}; suprafețele detectate nu vor fi desenate.");
            }

            // ARCore Extensions (Cloud Anchors)
            var extensionsGo = new GameObject("ARCore Extensions", typeof(ARCoreExtensions));
            var extensions = extensionsGo.GetComponent<ARCoreExtensions>();
            extensions.Session = sessionGo.GetComponent<ARSession>();
            extensions.Origin = origin;
            extensions.CameraManager = camGo.GetComponent<ARCameraManager>();
            extensions.ARCoreExtensionsConfig = config;

            // Scene logic
            new GameObject(sceneName, typeof(CloudAnchorService), controllerType);

            EditorSceneManager.SaveScene(scene, ScenePath(sceneName));
        }

        private static void UpdateBuildScenes()
        {
            var ours = new[] { SceneNames.MainMenu, SceneNames.Hunt, SceneNames.AdminScan };
            var list = new List<EditorBuildSettingsScene>();
            foreach (var name in ours)
            {
                list.Add(new EditorBuildSettingsScene(ScenePath(name), true));
            }

            // Keep the old lab scenes in the list, but disabled.
            foreach (var old in EditorBuildSettings.scenes)
            {
                if (list.Exists(s => s.path == old.path))
                {
                    continue;
                }

                list.Add(new EditorBuildSettingsScene(old.path, false));
            }

            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
