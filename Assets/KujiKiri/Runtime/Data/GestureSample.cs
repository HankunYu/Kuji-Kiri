using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class GestureSample
    {
        [SerializeField] private GestureLabel _label;
        [SerializeField] private HandSnapshot _snapshot;

        public GestureLabel Label => _label;
        public HandSnapshot Snapshot => _snapshot;

        public GestureSample(GestureLabel label, HandSnapshot snapshot)
        {
            _label = label;
            _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        }

        // For serialization
        public GestureSample() { }
    }
}
