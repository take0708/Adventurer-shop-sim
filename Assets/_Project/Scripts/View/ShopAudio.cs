using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    public enum ShopSound { None, Purchase, NothingFound }

    /// <summary>
    /// 本編の効果音。客が買ったときと、何も買えずに帰るときに鳴らす。BGM は SceneMusic が流す。
    /// 音の ON/OFF はタイトルで選び、AudioListener.volume で全体にかかる。音は tools/make_audio.py で作る。
    /// </summary>
    public sealed class ShopAudio : MonoBehaviour, IGameEventHandler
    {
        [SerializeField] AudioClip _purchase;
        [SerializeField] AudioClip _nothingFound;
        [SerializeField, Range(0f, 1f)] float _seVolume = 0.6f;
        [Tooltip("同じ効果音を続けて鳴らすときに空ける秒数。客が重なったときや月末まで飛ばしたときに、音が大きくなりすぎないようにする")]
        [SerializeField] float _minInterval = 0.25f;

        AudioSource _seSource;
        float _lastPurchase = float.NegativeInfinity, _lastNothingFound = float.NegativeInfinity;

        void Awake()
        {
            _seSource = gameObject.AddComponent<AudioSource>();
            _seSource.playOnAwake = false;
            _seSource.spatialBlend = 0f;
            _seSource.volume = _seVolume;
        }

        public void Handle(GameEvent e)
        {
            switch (SoundFor(e))
            {
                case ShopSound.Purchase: Play(_purchase, ref _lastPurchase); break;
                case ShopSound.NothingFound: Play(_nothingFound, ref _lastNothingFound); break;
            }
        }

        /// <summary>イベントに合う効果音。会計の列に並びきれず帰った客（QueueLeft）は、欲しい品はあったので鳴らさない。</summary>
        public static ShopSound SoundFor(GameEvent e)
        {
            switch (e)
            {
                case CheckoutDoneEvent c when c.Amount > 0: return ShopSound.Purchase;
                case CustomerLeftEvent l when l.Result == CustomerResult.None: return ShopSound.NothingFound;
                default: return ShopSound.None;
            }
        }

        void Play(AudioClip clip, ref float last)
        {
            if (clip == null || Time.unscaledTime - last < _minInterval) return;
            last = Time.unscaledTime;
            _seSource.PlayOneShot(clip);
        }
    }
}
