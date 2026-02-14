using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    [CreateAssetMenu(fileName = "DynamicGestureDataset", menuName = "KujiKiri/Dynamic Gesture Dataset")]
    public class DynamicGestureDataset : ScriptableObject
    {
        [SerializeField] private List<GestureSequence> _sequences = new List<GestureSequence>();

        public List<GestureSequence> Sequences => _sequences;
        public int SequenceCount => _sequences.Count;

        public void AddSequence(GestureSequence sequence)
        {
            _sequences.Add(sequence);
        }

        public void RemoveSequencesWithLabel(GestureLabel label)
        {
            _sequences.RemoveAll(s => s.Label == label);
        }

        public List<GestureLabel> GetDistinctLabels()
        {
            var labels = new HashSet<GestureLabel>();
            foreach (var seq in _sequences)
            {
                labels.Add(seq.Label);
            }
            return new List<GestureLabel>(labels);
        }

        public int GetSequenceCountForLabel(GestureLabel label)
        {
            int count = 0;
            foreach (var seq in _sequences)
            {
                if (seq.Label == label) count++;
            }
            return count;
        }

        public void Clear()
        {
            _sequences.Clear();
        }
    }
}
