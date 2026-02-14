using System;
using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class GestureSequence
    {
        [SerializeField] private GestureLabel _label;
        [SerializeField] private List<HandSnapshot> _frames;

        public GestureLabel Label => _label;
        public List<HandSnapshot> Frames => _frames;
        public int FrameCount => _frames?.Count ?? 0;

        public GestureSequence(GestureLabel label, List<HandSnapshot> frames)
        {
            _label = label;
            _frames = frames ?? throw new ArgumentNullException(nameof(frames));
        }

        // For serialization
        public GestureSequence()
        {
            _frames = new List<HandSnapshot>();
        }

        public float[][] ToFeatureMatrix()
        {
            var matrix = new float[_frames.Count][];
            for (int i = 0; i < _frames.Count; i++)
            {
                matrix[i] = _frames[i].ToFeatureVector();
            }
            return matrix;
        }
    }
}
