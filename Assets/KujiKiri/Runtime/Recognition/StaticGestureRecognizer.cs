namespace KujiKiri
{
    internal class StaticGestureRecognizer
    {
        private readonly MlpModel _model;
        private readonly float _confidenceThreshold;
        private readonly float _smoothingFactor;
        private float[] _smoothedProbabilities;
        private GestureLabel _lastLabel;

        public GestureLabel CurrentLabel => _lastLabel;

        public StaticGestureRecognizer(MlpModel model, float confidenceThreshold = 0.7f, float smoothingFactor = 0.3f)
        {
            _model = model;
            _confidenceThreshold = confidenceThreshold;
            _smoothingFactor = smoothingFactor;
        }

        public GestureRecognitionResult? Update(HandSnapshot snapshot, bool isLeftHand)
        {
            if (_model == null || _model.ClassCount == 0)
                return null;

            float[] features = snapshot.ToFeatureVector();
            float[] probs = _model.Predict(features);

            // Exponential moving average smoothing
            if (_smoothedProbabilities == null || _smoothedProbabilities.Length != probs.Length)
            {
                _smoothedProbabilities = (float[])probs.Clone();
            }
            else
            {
                for (int i = 0; i < probs.Length; i++)
                {
                    _smoothedProbabilities[i] = _smoothingFactor * probs[i] +
                                                 (1f - _smoothingFactor) * _smoothedProbabilities[i];
                }
            }

            // Find best class
            int bestIdx = 0;
            float bestProb = _smoothedProbabilities[0];
            for (int i = 1; i < _smoothedProbabilities.Length; i++)
            {
                if (_smoothedProbabilities[i] > bestProb)
                {
                    bestProb = _smoothedProbabilities[i];
                    bestIdx = i;
                }
            }

            if (bestProb < _confidenceThreshold)
                return null;

            _lastLabel = _model.Labels[bestIdx];
            return new GestureRecognitionResult(_lastLabel, bestProb, isLeftHand);
        }

        public void Reset()
        {
            _smoothedProbabilities = null;
            _lastLabel = default;
        }
    }
}
