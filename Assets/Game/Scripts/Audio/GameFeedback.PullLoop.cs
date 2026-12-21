using DG.Tweening;
using ThreadPuzzle.Gameplay;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// The developer's 'Pulling Wool' loop (2026-12-18): it runs while any spool pulls wool, stops a moment after the
    /// last pull ends (so the short gap between two cubes of one strand never cuts it) and stops while the game is
    /// paused (settings, popups, Pick), coming back when play goes on. 'Pulling wool at last one' plays when a spool's
    /// last cube arrives.
    /// </summary>
    public sealed partial class GameFeedback
    {
        private const string PullLoopId = "PullLoop";
        private const float Paused = 0f;

        [Header("Pulling loop")]
        [Tooltip("Seconds (game time) the pulling loop keeps going after the last pull ends, so the gap between two cubes never cuts it.")]
        [SerializeField, Min(0f)] private float _pullLoopStopDelay = 0.15f;

        private Tween _pullStop;
        private TweenCallback _stopPullLoop;
        private bool _pullWanted;
        private bool _pullLoopOn;
        private bool _pullPausedByGame;
        private float _lastFull = NoTime;

        private bool HasPullLoop => _library != null && _library.PullLoop != null && _library.PullLoop.HasClip;

        private void HandlePullingChanged(bool pulling)
        {
            _pullWanted = pulling;
            _pullStop?.Kill();
            if (pulling)
            {
                StartPullLoop();
                return;
            }

            _stopPullLoop ??= StopPullLoop;
            _pullStop = DOVirtual.DelayedCall(_pullLoopStopDelay, _stopPullLoop);
        }

        private void HandleSpoolFilled(Spool spool) => Play(_library.SpoolFull, ref _lastFull);

        private void StartPullLoop()
        {
            if (_pullLoopOn || !HasPullLoop || Time.timeScale <= Paused)
            {
                return;
            }

            _pullLoopOn = true;
            AudioLibrarySO.SoundDef sound = _library.PullLoop;
            SoundManager.InvokeSFX(sound.PickClip(), sound.volume, sound.RandomPitch(), oneShot: false, loop: true, id: PullLoopId);
        }

        private void StopPullLoop()
        {
            if (!_pullLoopOn)
            {
                return;
            }

            _pullLoopOn = false;
            SoundManager.InvokeStopSFX(PullLoopId);
        }

        /// <summary>Only does work while the loop plays or waits for play to go on again (one float compare otherwise).</summary>
        private void Update()
        {
            if (!_pullLoopOn && !_pullPausedByGame)
            {
                return;
            }

            bool paused = Time.timeScale <= Paused;
            if (paused && _pullLoopOn)
            {
                StopPullLoop();
                _pullPausedByGame = true;
            }
            else if (!paused && _pullPausedByGame)
            {
                _pullPausedByGame = false;
                if (_pullWanted)
                {
                    StartPullLoop();
                }
            }
        }

        private void OnDestroy()
        {
            _pullStop?.Kill();
            StopPullLoop();
        }
    }
}
