using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Musicas (Audio/Resources/Music) tocam em streaming: nao descompactam tudo na memoria ao carregar.
    // Arquivo novo na pasta ja entra assim; para as que ja estavam: PulseFactor/Reimport Music.
    public class MusicImportSettings : AssetPostprocessor
    {
        const string Folder = "Assets/_Project/Audio/Resources/Music";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
        }

        [MenuItem("PulseFactor/Reimport Music")]
        public static void Reimport()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("[PulseFactor] Musicas reimportadas em streaming.");
        }
    }
}
