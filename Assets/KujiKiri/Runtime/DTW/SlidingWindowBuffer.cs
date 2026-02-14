using UnityEngine;

namespace KujiKiri
{
    public class SlidingWindowBuffer
    {
        private readonly float[][] _buffer;
        private readonly int _capacity;
        private int _head;
        private int _count;

        public int Count => _count;
        public int Capacity => _capacity;
        public bool IsFull => _count >= _capacity;

        public SlidingWindowBuffer(int capacity)
        {
            _capacity = capacity;
            _buffer = new float[capacity][];
            _head = 0;
            _count = 0;
        }

        public void Push(float[] features)
        {
            _buffer[_head] = features;
            _head = (_head + 1) % _capacity;
            if (_count < _capacity) _count++;
        }

        // Returns the buffer contents in chronological order
        public float[][] GetFeatureMatrix()
        {
            var result = new float[_count][];
            int start = _count < _capacity ? 0 : _head;

            for (int i = 0; i < _count; i++)
            {
                int idx = (start + i) % _capacity;
                result[i] = _buffer[idx];
            }

            return result;
        }

        public void Clear()
        {
            _head = 0;
            _count = 0;
        }
    }
}
