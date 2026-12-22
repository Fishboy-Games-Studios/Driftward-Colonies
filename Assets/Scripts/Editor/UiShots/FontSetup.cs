/*
╔═ FontSetup.cs ════════════════════════════════════════════════════════════════════════
║  editor tools · fonts
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      -executeMethod Driftward.EditorTools.FontSetup.Run  →  after changing a TTF
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Driftward.EditorTools
{
    /*
    ┏━ FontSetup ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  makes the Fredoka and Nunito TMP fonts; Nunito becomes default
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Characters   const string   glyphs baked into each font
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run()   →  void
    */
    public static class FontSetup
    {
        private const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "·…–—×•°’‘“”é";

        private const int SamplingPointSize = 90;
        private const int AtlasPadding = 9;
        private const int AtlasWidth = 1024;
        private const int AtlasHeight = 1024;
        private const float BoldThickness = 0.55f;

        [MenuItem("Driftward/Rebuild UI fonts")]
        public static void Run()
        {
            TMP_FontAsset nunito = Make("Assets/Art/Fonts/Nunito/Nunito.ttf", "Assets/Resources/Fonts/Nunito SDF.asset");
            TMP_FontAsset fredoka = Make("Assets/Art/Fonts/Fredoka/Fredoka.ttf", "Assets/Resources/Fonts/Fredoka SDF.asset");

            // Fredoka falls back to Nunito for any letter it lacks, so text never shows boxes.
            fredoka.fallbackFontAssetTable = new List<TMP_FontAsset> { nunito };
            EditorUtility.SetDirty(fredoka);

            // Any text made without a font gets Nunito instead of Liberation Sans.
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if (settings != null)
            {
                SerializedObject so = new SerializedObject(settings);
                so.FindProperty("m_defaultFontAsset").objectReferenceValue = nunito;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[FontSetup] made Fredoka SDF and Nunito SDF");
        }

        private static TMP_FontAsset Make(string ttfPath, string assetPath)
        {
            AssetDatabase.ImportAsset(ttfPath);
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                throw new FileNotFoundException(ttfPath);
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasWidth, AtlasHeight,
                AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);

            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            bool all = asset.TryAddCharacters(Characters, out string missing);
            Debug.Log($"[FontSetup] {asset.name}: {asset.characterTable.Count} characters, atlas {asset.atlasTextures[0].width}x{asset.atlasTextures[0].height}, all={all} missing='{missing}'");
            // Every letter the game uses is baked in, so playing never rewrites this file.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            // Bold text thickens the rounded letters a little rather than a lot.
            asset.boldStyle = BoldThickness;
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
