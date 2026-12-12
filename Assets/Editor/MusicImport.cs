using UnityEditor;
using UnityEngine;

// Background music in Resources/Music: streamed from disk (long tracks, only one plays at a time),
// compressed, never preloaded.
public class MusicImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;
        var importer = (AudioImporter)assetImporter;
        var s = importer.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.7f;
        s.preloadAudioData = false;
        importer.defaultSampleSettings = s;
        importer.loadInBackground = true;
    }
}
