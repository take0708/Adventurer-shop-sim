using System;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>シーンの BGM。始まったら MusicPlayer に渡す。</summary>
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] AudioClip _clip;
        [Tooltip("曲の 1 周の秒数。メニュー Shop/Add Scene Music が決める")]
        [SerializeField] float _loopSeconds;
        [SerializeField, Range(0f, 1f)] float _volume = 0.3f;

        void Start() => MusicPlayer.Play(_clip, _loopSeconds, _volume);
    }

    /// <summary>
    /// BGM をくり返し流す。シーンをまたいで残るので、前のシーンと同じ曲なら途切れずに続く（タイトル → オープニング）。
    /// 違う曲なら、前の曲を小さくしてから切り替える。
    /// 曲のファイルは 1 周の前後に Margin 秒ずつ余分があり（tools/make_audio.py）、真ん中の 1 周を切り出してループする。
    /// ファイルをそのままループすると、WebGL では圧縮で前後に付く短い無音のために、継ぎ目で途切れる。
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        /// <summary>1 周の前後に付けた余分の秒数。tools/make_audio.py の MARGIN と同じにする。</summary>
        public const double Margin = 0.1;

        const float FadeSeconds = 0.5f;
        /// <summary>読み込みの直後は 1 フレームが長いので、1 回で進む量を抑える。</summary>
        const float MaxStep = 0.05f;

        static MusicPlayer _player;

        AudioSource _source;
        AudioClip _clip, _next;
        float _nextLoopSeconds, _volume;

        public static void Play(AudioClip clip, float loopSeconds, float volume)
        {
            if (clip == null) return;
            if (_player == null)
            {
                var go = new GameObject("MusicPlayer");
                DontDestroyOnLoad(go);
                _player = go.AddComponent<MusicPlayer>();
                _player._source = go.AddComponent<AudioSource>();
                _player._source.playOnAwake = false;
                _player._source.loop = true;
                _player._source.spatialBlend = 0f;
                _player._source.volume = 0f;
            }
            _player._next = clip;
            _player._nextLoopSeconds = loopSeconds;
            _player._volume = volume;
        }

        /// <summary>取り込んだ曲の 1 周の秒数。WebGL の実行中は clip.length に圧縮の余白が入るので、エディタで決めておく。</summary>
        public static float LoopSecondsOf(AudioClip clip) =>
            (float)Math.Round((double)clip.samples / clip.frequency - Margin * 2, 3);

        /// <summary>前後の余分を除いた 1 周だけの曲を作る。clip は読み込み済みで、展開してあること。</summary>
        public static AudioClip CutLoop(AudioClip clip, float loopSeconds)
        {
            int samples = (int)Math.Round((double)loopSeconds * clip.frequency);
            var data = new float[samples * clip.channels];
            clip.GetData(data, (int)Math.Round(Margin * clip.frequency));
            var loop = AudioClip.Create(clip.name + "_loop", samples, clip.channels, clip.frequency, false);
            loop.SetData(data, 0);
            return loop;
        }

        void Switch()
        {
            var old = _source.clip;
            _source.Stop();
            _source.clip = CutLoop(_next, _nextLoopSeconds);
            if (old != null) Destroy(old);
            _clip = _next;
            _source.volume = _volume;
            _source.Play();
        }

        void Update()
        {
            bool same = _clip == _next;
            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep) / FadeSeconds;
            _source.volume = Mathf.MoveTowards(_source.volume, same ? _volume : 0f, step);
            if (same || _source.volume > 0f) return;
            // WebGL では曲の展開に数秒かかることがあるので、終わるまで待つ
            if (_next.loadState == AudioDataLoadState.Unloaded) _next.LoadAudioData();
            if (_next.loadState == AudioDataLoadState.Loaded) Switch();
        }
    }
}
