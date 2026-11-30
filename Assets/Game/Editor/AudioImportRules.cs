using UnityEditor;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// How the game's sounds go into the build (anything under Assets/Game/Audio, including clips added later; the
    /// WAV files themselves are not touched):
    /// - mono (the game has no stereo content, and mono halves the size); Normalize off, so the loudness stays as made;
    /// - kept at the rate they were made at (22 kHz), never raised;
    /// - squeezed with Vorbis: the music a little more gently than the short sounds, which are all chiptune;
    /// - music played straight from the file as it goes (Streaming): a 40-second loop is never unpacked whole into
    ///   memory; short sounds unpacked once when loaded, so playing one costs nothing.
    /// Changing these rules: raise GetVersion, and every sound is imported again.
    /// </summary>
    public class AudioImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Game/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            imp.forceToMono = true;
            var so = new SerializedObject(imp);
            var norm = so.FindProperty("m_Normalize");
            if (norm != null && norm.boolValue) { norm.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            bool music = assetPath.StartsWith("Assets/Game/Audio/Music/");
            imp.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
                // (the ocarina's held note loops by itself: ADPCM keeps the join seamless where Vorbis can click)
                compressionFormat = assetPath.EndsWith("/ocarina_note.wav") ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis,
                quality = music ? 0.6f : 0.5f,
                sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate,
                preloadAudioData = !music,
            };
            imp.loadInBackground = music;
        }
    }
}
