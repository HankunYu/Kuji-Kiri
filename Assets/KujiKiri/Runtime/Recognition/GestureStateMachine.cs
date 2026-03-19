using System;

namespace KujiKiri
{
    internal class GestureStateMachine
    {
        public GestureState CurrentState { get; private set; }
        public string CurrentLabel { get; private set; }
        public float HoldDuration { get; private set; }

        public event Action<HandGestureEventData> OnStarted;
        public event Action<HandGestureEventData> OnHolding;
        public event Action<HandGestureEventData> OnEnded;

        private readonly int _detectFrames;
        private readonly int _releaseFrames;
        private readonly int _cooldownFrames;

        private int _frameCounter;
        private string _cooldownLabel;
        private bool _isLeftHand;
        private float _lastConfidence;

        public GestureStateMachine(int detectFrames, int releaseFrames, int cooldownFrames)
        {
            _detectFrames = detectFrames;
            _releaseFrames = releaseFrames;
            _cooldownFrames = cooldownFrames;
            CurrentState = GestureState.None;
        }

        public void Update(string label, float confidence, float deltaTime = 0f)
        {
            _lastConfidence = confidence;

            switch (CurrentState)
            {
                case GestureState.None:
                    HandleNone(label);
                    break;
                case GestureState.Detecting:
                    HandleDetecting(label);
                    break;
                case GestureState.Holding:
                    HandleHolding(label, deltaTime);
                    break;
                case GestureState.Cooldown:
                    HandleCooldown(label);
                    break;
            }
        }

        public void Reset()
        {
            CurrentState = GestureState.None;
            CurrentLabel = null;
            HoldDuration = 0f;
            _frameCounter = 0;
            _cooldownLabel = null;
        }

        public void SetIsLeftHand(bool isLeftHand)
        {
            _isLeftHand = isLeftHand;
        }

        private void HandleNone(string label)
        {
            if (label != null)
            {
                CurrentState = GestureState.Detecting;
                CurrentLabel = label;
                _frameCounter = 1;
            }
        }

        private void HandleDetecting(string label)
        {
            if (label == null)
            {
                CurrentState = GestureState.None;
                CurrentLabel = null;
                _frameCounter = 0;
                return;
            }

            if (label != CurrentLabel)
            {
                CurrentLabel = label;
                _frameCounter = 1;
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _detectFrames)
            {
                CurrentState = GestureState.Holding;
                HoldDuration = 0f;
                _frameCounter = 0;
                OnStarted?.Invoke(CreateEventData());
            }
        }

        private void HandleHolding(string label, float deltaTime)
        {
            if (label == CurrentLabel)
            {
                HoldDuration += deltaTime;
                _frameCounter = 0;
                OnHolding?.Invoke(CreateEventData());
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _releaseFrames)
            {
                var endData = CreateEventData();
                CurrentState = GestureState.Cooldown;
                _cooldownLabel = CurrentLabel;
                _frameCounter = 0;
                OnEnded?.Invoke(endData);
                return;
            }

            HoldDuration += deltaTime;
        }

        private void HandleCooldown(string label)
        {
            if (label != null && label != _cooldownLabel)
            {
                CurrentState = GestureState.Detecting;
                CurrentLabel = label;
                _frameCounter = 1;
                _cooldownLabel = null;
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _cooldownFrames)
            {
                CurrentState = GestureState.None;
                CurrentLabel = null;
                _cooldownLabel = null;
                _frameCounter = 0;
            }
        }

        private HandGestureEventData CreateEventData()
        {
            return new HandGestureEventData(CurrentLabel, _lastConfidence, _isLeftHand, HoldDuration);
        }
    }
}
