using UnityEditor;
using UnityEngine;

namespace Shop.Editor
{
    /// <summary>
    /// tools/make_audio.py が書き出した音の取り込み設定。どれも読み込むときに展開する。
    /// BGM は、展開しておかないと MusicPlayer が 1 周分を切り出せない（AudioClip.GetData）。
    /// </summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        const string Root = "Assets/_Project/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            bool bgm = assetPath.StartsWith(Root + "bgm_");
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = bgm ? 0.5f : 0.7f;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
        }

        public override uint GetVersion() => 3;
    }
}
