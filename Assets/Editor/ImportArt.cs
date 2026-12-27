using UnityEditor;
using UnityEngine;

namespace Tideway.Editor
{
    public static class ImportArt
    {
        [MenuItem("Tideway/Prepare Artwork")]
        public static void Prepare()
        {
            foreach (string name in new[] { "Compass", "Nightliner", "Harbor", "Offshore" })
            {
                var tex = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Art/" + name + ".png");
                tex.npotScale = TextureImporterNPOTScale.None;
                tex.maxTextureSize = 4096;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.textureCompression = TextureImporterCompression.CompressedHQ;
                tex.mipmapEnabled = false;
                tex.SaveAndReimport();
            }

            foreach (string name in new[] { "Chip", "Roll", "Salon" })
            {
                var clip = (AudioImporter)AssetImporter.GetAtPath("Assets/Resources/Audio/" + name + ".wav");
                var settings = clip.defaultSampleSettings;
                settings.loadType = name == "Salon" ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = name == "Salon" ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                settings.quality = .78f;
                settings.preloadAudioData = true;
                clip.defaultSampleSettings = settings;
                clip.SaveAndReimport();
            }
            Debug.Log("TIDEWAY_ART_READY");
        }
    }
}
