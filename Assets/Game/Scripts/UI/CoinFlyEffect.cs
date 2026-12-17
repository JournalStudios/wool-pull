using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// Coins won fly into the coin bar (same feel as Sand Truck): they pop out around the reward line in a little burst,
    /// then fly one after the other on a curve into the bar's coin, each spinning (sprite frames of our coin), and the
    /// counter counts up as they land; the last one lands on the exact new balance. The wallet is already paid - this
    /// only animates the view. Pooled coins, real time (also while paused), no allocation per coin.
    /// Lives on Canvas_Currency (above every popup).
    /// </summary>
    public sealed class CoinFlyEffect : MonoBehaviour
    {
        private const float Half = 0.5f;

        [Header("Wiring")]
        [Tooltip("Inactive coin image used as the template of the pool (child of this canvas).")]
        [SerializeField] private RectTransform _coinTemplate;

        [Tooltip("The counter the coins fly into.")]
        [SerializeField] private CoinCounterView _counter;

        [Header("Amount")]
        [Tooltip("Pooled coin images (most coins that can fly at once).")]
        [SerializeField, Min(1)] private int _poolSize = 12;

        [Tooltip("Fewest coins shown flying, even for small rewards.")]
        [SerializeField, Min(1)] private int _minCoins = 6;

        [Tooltip("Most coins shown flying, even for big rewards.")]
        [SerializeField, Min(1)] private int _maxCoins = 10;

        [Tooltip("Coin value of one flying coin before the min / max limits (40 coins / 5 = 8 coins fly).")]
        [SerializeField, Min(1)] private int _valuePerCoin = 5;

        [Header("Motion (seconds, real time)")]
        [Tooltip("Radius in canvas pixels of the burst around the reward before the coins fly.")]
        [SerializeField, Min(0f)] private float _burstRadius = 130f;

        [Tooltip("Seconds of that burst.")]
        [SerializeField, Min(0.01f)] private float _burstDuration = 0.25f;

        [Tooltip("Seconds a coin hangs in the air after the burst before it flies (a short beat reads better than a straight rush).")]
        [SerializeField, Min(0f)] private float _hold = 0.08f;

        [Tooltip("Seconds of one coin's flight into the bar.")]
        [SerializeField, Min(0.01f)] private float _flyDuration = 0.55f;

        [Tooltip("Seconds between two coins, so they land one after another.")]
        [SerializeField, Min(0f)] private float _stagger = 0.07f;

        [Tooltip("Sideways bend of the flight in canvas pixels (random left / right). 0 = straight line.")]
        [SerializeField, Min(0f)] private float _curve = 220f;

        [Tooltip("Size of a coin when it lands in the bar (1 = the template's size): they shrink into the bar's small coin.")]
        [SerializeField, Range(0.2f, 1f)] private float _landScale = 0.7f;

        [Header("Spin")]
        [Tooltip("Frames of the coin turning round, in order. Each flying coin loops through them, starting on its own frame.")]
        [SerializeField] private Sprite[] _spinFrames = Array.Empty<Sprite>();

        [Tooltip("Spin frames per second (12 frames at 16 = 1.3 turns a second; faster looks like flicker).")]
        [SerializeField, Min(1f)] private float _spinFps = 16f;

        private RectTransform[] _coins = Array.Empty<RectTransform>();
        private Image[] _images = Array.Empty<Image>();
        private Sequence[] _sequences = Array.Empty<Sequence>();
        private TweenCallback[] _arrivals = Array.Empty<TweenCallback>();
        private float[] _frameOffsets = Array.Empty<float>();
        private int[] _shownFrames = Array.Empty<int>();
        private Vector3[][] _paths = Array.Empty<Vector3[]>(); // one per coin: a tween may keep its waypoints
        private Action _onDone;
        private int _from;
        private int _to;
        private int _count;
        private int _landed;

        /// <summary>One coin landed in the bar (sound / haptic hook). True = the first coin of this flight.</summary>
        public event Action<bool> CoinArrived;

        public bool IsPlaying => _count > 0;

        private void Awake()
        {
            if (_coinTemplate == null)
            {
                return;
            }

            _coinTemplate.gameObject.SetActive(false);
            _coins = new RectTransform[_poolSize];
            _images = new Image[_poolSize];
            _sequences = new Sequence[_poolSize];
            _arrivals = new TweenCallback[_poolSize];
            _frameOffsets = new float[_poolSize];
            _shownFrames = new int[_poolSize];
            _paths = new Vector3[_poolSize][];
            for (int i = 0; i < _poolSize; i++)
            {
                int index = i;
                _coins[i] = Instantiate(_coinTemplate, _coinTemplate.parent);
                _coins[i].name = "FlyingCoin";
                _coins[i].TryGetComponent(out _images[i]);
                _arrivals[i] = () => Arrive(index);
                _paths[i] = new Vector3[2];
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _sequences.Length; i++)
            {
                _sequences[i]?.Kill();
            }
        }

        /// <summary>Coins fly from 'source' into the bar, which counts from 'from' to 'to'; then onDone.</summary>
        public void PlayGain(RectTransform source, int from, int to, Action onDone)
        {
            Finish();
            RectTransform target = _counter != null ? _counter.CoinIcon : null;
            if (_coins.Length == 0 || source == null || target == null || !isActiveAndEnabled)
            {
                onDone?.Invoke();
                return;
            }

            _from = from;
            _to = to;
            _onDone = onDone;
            _landed = 0;
            _count = Mathf.Clamp(Mathf.Abs(to - from) / _valuePerCoin, _minCoins, Mathf.Min(_maxCoins, _coins.Length));
            _counter.LockDisplay(from);
            float pixel = _coinTemplate.lossyScale.y;
            for (int i = 0; i < _count; i++)
            {
                Launch(i, source.position, target.position, pixel);
            }
        }

        private void Launch(int index, Vector3 start, Vector3 end, float pixel)
        {
            RectTransform coin = _coins[index];
            coin.gameObject.SetActive(true);
            coin.position = start;
            coin.localScale = Vector3.zero;
            _frameOffsets[index] = UnityEngine.Random.Range(0f, Mathf.Max(1, _spinFrames.Length));
            _shownFrames[index] = -1;
            ShowFrame(index, Time.unscaledTime * _spinFps);

            Vector3 burst = start + (Vector3)(UnityEngine.Random.insideUnitCircle * (_burstRadius * pixel));
            Vector3 side = Vector3.Cross((end - burst).normalized, Vector3.forward);
            Vector3[] path = _paths[index];
            path[0] = ((burst + end) * Half) + (side * (UnityEngine.Random.Range(-_curve, _curve) * pixel));
            path[1] = end;

            _sequences[index]?.Kill();
            _sequences[index] = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(index * _stagger)
                .Append(coin.DOScale(Vector3.one, _burstDuration).SetEase(Ease.OutBack))
                .Join(coin.DOMove(burst, _burstDuration).SetEase(Ease.OutQuad))
                .AppendInterval(_hold)
                .Append(coin.DOPath(path, _flyDuration, PathType.CatmullRom).SetEase(Ease.InQuad))
                .Join(coin.DOScale(Vector3.one * _landScale, _flyDuration).SetEase(Ease.InQuad))
                .OnComplete(_arrivals[index]);
        }

        /// <summary>Turns every flying coin (one loop for all; a sprite is set only when its frame changes).</summary>
        private void Update()
        {
            if (_count == 0 || _spinFrames.Length == 0)
            {
                return;
            }

            float time = Time.unscaledTime * _spinFps;
            for (int i = 0; i < _count; i++)
            {
                if (_coins[i].gameObject.activeSelf)
                {
                    ShowFrame(i, time);
                }
            }
        }

        private void ShowFrame(int index, float time)
        {
            Image image = _images[index];
            if (image == null || _spinFrames.Length == 0)
            {
                return;
            }

            int frame = (int)(time + _frameOffsets[index]) % _spinFrames.Length;
            if (frame != _shownFrames[index])
            {
                _shownFrames[index] = frame;
                image.sprite = _spinFrames[frame];
            }
        }

        private void Arrive(int index)
        {
            _coins[index].gameObject.SetActive(false);
            _landed++;
            _counter.SetDisplay(_from + Mathf.RoundToInt((_to - _from) * _landed / (float)_count), true);
            CoinArrived?.Invoke(_landed == 1);
            if (_landed >= _count)
            {
                Complete();
            }
        }

        private void Complete()
        {
            _count = 0;
            _counter.UnlockDisplay();
            Action done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        /// <summary>Stops a running flight at once and finishes it (exact number, callback fired).</summary>
        private void Finish()
        {
            if (_count == 0)
            {
                return;
            }

            for (int i = 0; i < _coins.Length; i++)
            {
                _sequences[i]?.Kill();
                _coins[i].gameObject.SetActive(false);
            }

            Complete();
        }
    }
}
