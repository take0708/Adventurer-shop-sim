using UnityEngine;

namespace Shop.Game
{
    /// <summary>シーンの BGM。始まったら MusicPlayer に渡す。</summary>
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] AudioClip _clip;
        [SerializeField, Range(0f, 1f)] float _volume = 0.3f;

        void Start() => MusicPlayer.Play(_clip, _volume);
    }

    /// <summary>
    /// BGM をくり返し流す。シーンをまたいで残るので、前のシーンと同じ曲なら途切れずに続く（タイトル → オープニング）。
    /// 違う曲なら、前の曲を小さくしてから切り替える。
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const float FadeSeconds = 0.5f;
        /// <summary>読み込みの直後は 1 フレームが長いので、1 回で進む量を抑える。</summary>
        const float MaxStep = 0.05f;

        static MusicPlayer _player;

        AudioSource _source;
        AudioClip _next;
        float _volume;

        public static void Play(AudioClip clip, float volume)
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
            }
            _player._next = clip;
            _player._volume = volume;
            if (_player._source.clip == null) _player.Switch();
        }

        void Switch()
        {
            _source.clip = _next;
            _source.volume = _volume;
            _source.Play();
        }

        void Update()
        {
            bool same = _source.clip == _next;
            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep) / FadeSeconds;
            _source.volume = Mathf.MoveTowards(_source.volume, same ? _volume : 0f, step);
            if (!same && _source.volume <= 0f) Switch();
        }
    }
}
