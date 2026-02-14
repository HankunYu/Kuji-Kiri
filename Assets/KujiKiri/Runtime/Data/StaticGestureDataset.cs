using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    [CreateAssetMenu(fileName = "StaticGestureDataset", menuName = "KujiKiri/Static Gesture Dataset")]
    public class StaticGestureDataset : ScriptableObject
    {
        [SerializeField] private List<GestureSample> _samples = new List<GestureSample>();

        public List<GestureSample> Samples => _samples;
        public int SampleCount => _samples.Count;

        public void AddSample(GestureSample sample)
        {
            _samples.Add(sample);
        }

        public void RemoveSamplesWithLabel(GestureLabel label)
        {
            _samples.RemoveAll(s => s.Label == label);
        }

        public List<GestureLabel> GetDistinctLabels()
        {
            var labels = new HashSet<GestureLabel>();
            foreach (var sample in _samples)
            {
                labels.Add(sample.Label);
            }
            return new List<GestureLabel>(labels);
        }

        public int GetSampleCountForLabel(GestureLabel label)
        {
            int count = 0;
            foreach (var sample in _samples)
            {
                if (sample.Label == label) count++;
            }
            return count;
        }

        public void Clear()
        {
            _samples.Clear();
        }
    }
}
