using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class DtwTemplate
    {
        [SerializeField] private GestureLabel _label;
        [SerializeField] private float[] _flatFeatures; // T * FeatureDim
        [SerializeField] private int _frameCount;

        // Precomputed envelopes (not serialized, rebuilt on demand)
        private float[][] _upperEnvelope;
        private float[][] _lowerEnvelope;
        private float[][] _cachedMatrix;

        public GestureLabel Label => _label;
        public int FrameCount => _frameCount;

        public DtwTemplate(GestureLabel label, float[][] featureMatrix)
        {
            _label = label;
            _frameCount = featureMatrix.Length;
            int dim = featureMatrix[0].Length;
            _flatFeatures = new float[_frameCount * dim];

            for (int t = 0; t < _frameCount; t++)
            {
                Array.Copy(featureMatrix[t], 0, _flatFeatures, t * dim, dim);
            }
        }

        // For serialization
        public DtwTemplate() { }

        public float[][] GetFeatureMatrix()
        {
            if (_cachedMatrix != null)
                return _cachedMatrix;

            int dim = HandSnapshot.FeatureDim;
            _cachedMatrix = new float[_frameCount][];

            for (int t = 0; t < _frameCount; t++)
            {
                _cachedMatrix[t] = new float[dim];
                Array.Copy(_flatFeatures, t * dim, _cachedMatrix[t], 0, dim);
            }

            return _cachedMatrix;
        }

        public (float[][] upper, float[][] lower) GetEnvelopes(int bandWidth)
        {
            if (_upperEnvelope != null)
                return (_upperEnvelope, _lowerEnvelope);

            var matrix = GetFeatureMatrix();
            (_upperEnvelope, _lowerEnvelope) = DtwAlgorithm.ComputeEnvelopes(matrix, bandWidth);
            return (_upperEnvelope, _lowerEnvelope);
        }

        public void InvalidateCache()
        {
            _cachedMatrix = null;
            _upperEnvelope = null;
            _lowerEnvelope = null;
        }

        public static DtwTemplate FromGestureSequence(GestureSequence sequence)
        {
            return new DtwTemplate(sequence.Label, sequence.ToFeatureMatrix());
        }
    }
}
