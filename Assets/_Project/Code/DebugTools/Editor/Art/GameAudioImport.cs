using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Importación de los sonidos grabados: los cortos listos para sonar al instante, los largos comprimidos.</summary>
    internal sealed class GameAudioImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            bool large = assetPath.Contains("/ambiente_") || assetPath.Contains("/lejos_");
            var s = importer.defaultSampleSettings;
            s.loadType = large ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            // La captura va sin comprimir: el códec añadiría picos por encima del límite.
            s.compressionFormat = assetPath.Contains("_captura_") ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
            s.quality = large ? 0.6f : 0.9f;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
        }
    }
}
