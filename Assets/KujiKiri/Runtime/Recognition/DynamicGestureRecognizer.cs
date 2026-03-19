using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    internal class DynamicGestureRecognizer
    {
        private readonly List<DtwTemplate> _templates;
        private readonly SlidingWindowBuffer _buffer;
        private readonly float _distanceThreshold;
        private readonly int _checkInterval;
        private readonly int _bandWidth;
        private int _frameCounter;

        public DynamicGestureRecognizer(
            List<DtwTemplate> templates,
            int bufferCapacity = 90,
            float distanceThreshold = 50f,
            int checkInterval = 5,
            int bandWidth = -1)
        {
            _templates = templates;
            _buffer = new SlidingWindowBuffer(bufferCapacity);
            _distanceThreshold = distanceThreshold;
            _checkInterval = checkInterval;
            _bandWidth = bandWidth;
            _frameCounter = 0;
        }

        public GestureRecognitionResult? Update(HandSnapshot snapshot, bool isLeftHand)
        {
            float[] features = snapshot.ToFeatureVector();
            _buffer.Push(features);
            _frameCounter++;

            if (_frameCounter % _checkInterval != 0)
                return null;

            if (!_buffer.IsFull)
                return null;

            float[][] query = _buffer.GetFeatureMatrix();

            float bestDistance = float.MaxValue;
            DtwTemplate bestTemplate = null;

            foreach (var template in _templates)
            {
                int bw = _bandWidth >= 0 ? _bandWidth :
                    Mathf.Max(1, (int)(0.1f * Mathf.Max(query.Length, template.FrameCount)));

                // LB_Keogh early abandoning
                var (upper, lower) = template.GetEnvelopes(bw);
                float lowerBound = DtwAlgorithm.LBKeogh(query, upper, lower);

                if (lowerBound >= bestDistance || lowerBound >= _distanceThreshold)
                    continue;

                // Full DTW
                float distance = DtwAlgorithm.ComputeDistance(query, template.GetFeatureMatrix(), bw);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTemplate = template;
                }
            }

            if (bestTemplate == null || bestDistance >= _distanceThreshold)
                return null;

            // Convert distance to a confidence-like score (lower distance = higher confidence)
            float confidence = Mathf.Clamp01(1f - bestDistance / _distanceThreshold);

            return new GestureRecognitionResult(bestTemplate.Label, confidence, isLeftHand);
        }

        public void Reset()
        {
            _buffer.Clear();
            _frameCounter = 0;
        }
    }
}
