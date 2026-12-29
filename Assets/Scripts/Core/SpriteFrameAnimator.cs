using UnityEngine;

namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Lightweight reusable frame-array sprite animator for 2D characters.
    /// </summary>
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private float defaultFps = 12f;

        private Sprite[] _activeFrames;
        private float _fps;
        private float _timer;
        private int _frameIndex;
        private bool _loop = true;
        private float _pauseTimer;

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void PauseFor(float seconds) => _pauseTimer = Mathf.Max(_pauseTimer, seconds);

        public void PlaySingleFrame(Sprite sprite)
        {
            if (sprite == null || targetRenderer == null)
                return;

            _activeFrames = null;
            targetRenderer.sprite = sprite;
        }

        public void Play(Sprite[] frames, float fps = -1f, bool loop = true)
        {
            if (frames == null || frames.Length == 0 || targetRenderer == null)
                return;

            float targetFps = fps > 0f ? fps : defaultFps;
            if (ReferenceEquals(_activeFrames, frames) && Mathf.Approximately(_fps, targetFps) && _loop == loop)
                return;

            _activeFrames = frames;
            _fps = targetFps;
            _loop = loop;
            _frameIndex = 0;
            _timer = 0f;
            targetRenderer.sprite = _activeFrames[0];
        }

        private void Update()
        {
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.deltaTime;
                return;
            }

            if (_activeFrames == null || _activeFrames.Length <= 1 || _fps <= 0f)
                return;

            _timer += Time.deltaTime;
            float frameDuration = 1f / _fps;
            while (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                if (_frameIndex + 1 < _activeFrames.Length)
                    _frameIndex++;
                else if (_loop)
                    _frameIndex = 0;

                targetRenderer.sprite = _activeFrames[_frameIndex];
            }
        }
    }
}
