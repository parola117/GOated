using BeachPleaseGo.Core;
using UnityEditor;
using UnityEngine;

namespace BeachPleaseGo.EditorTools
{
    /// <summary>
    /// Ensures all Figma PNG assets in Assets/_Project/Resources/UI/ import cleanly as crisp UI Sprites
    /// (no mipmaps, no NPOT blur, max size 4096 for the retina urban map) and links Travis Scott's portrait
    /// into TravisScott.asset automatically.
    /// </summary>
    public class BpgUiAssetImporter : AssetPostprocessor
    {
        private const string UiFolder = "Assets/_Project/Resources/UI/";
        private const string TravisPortraitPath = UiFolder + "Artist_TravisScott.png";
        private const string TravisAssetPath = "Assets/_Project/Artists/TravisScott/Resources/Artists/TravisScott.asset";

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(UiFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = assetPath.Contains("Map_") ? 4096 : 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        [MenuItem("BeachPleaseGO/4. Configurează asset-urile UI (Figma)", false, 4)]
        public static void ConfigureUiAssets()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources/UI" });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var travis = AssetDatabase.LoadAssetAtPath<ArtistData>(TravisAssetPath);
            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>(TravisPortraitPath);
            if (travis != null && portrait != null)
            {
                travis.portrait = portrait;
                EditorUtility.SetDirty(travis);
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[BeachPleaseGO] Reimported {guids.Length} Figma UI assets and updated TravisScott portrait.");
        }
    }
}
