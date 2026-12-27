using UnityEditor;

namespace Pharaoh.EditorTools
{
    /// <summary>Import settings for everything the Blender scripts write.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private bool IsOurs => assetPath.StartsWith(AssetKit.Root + "Art/");

        // Raise this when a rule below changes, so Unity imports everything again.
        public override uint GetVersion() => 3;

        private void OnPreprocessModel()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            importer.bakeAxisConversion = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.importCameras = importer.importLights = false;
        }

        private void OnPreprocessTexture()
        {
            if (!IsOurs) return;
            var importer = (TextureImporter)assetImporter;
            importer.anisoLevel = 8;
            // Smaller downloads for the browser. Colours keep their size, bumps do not need it.
            TextureImporterPlatformSettings web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = assetPath.EndsWith("_albedo.png") ? 2048 : 1024;
            web.format = TextureImporterFormat.Automatic;
            web.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(web);
            if (assetPath.EndsWith("_normal.png")) importer.textureType = TextureImporterType.NormalMap;
            else if (!assetPath.EndsWith("_albedo.png")) importer.sRGBTexture = false;
        }

        private void OnPreprocessAudio()
        {
            if (!IsOurs) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
            settings.quality = .7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
