using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public struct GestureLabel : IEquatable<GestureLabel>
    {
        [SerializeField] private string _name;

        public string Name => _name;

        public bool IsValid => !string.IsNullOrEmpty(_name);

        public GestureLabel(string name)
        {
            _name = name ?? throw new ArgumentNullException(nameof(name));
        }

        public bool Equals(GestureLabel other)
        {
            return _name == other._name;
        }

        public override bool Equals(object obj)
        {
            return obj is GestureLabel other && Equals(other);
        }

        public override int GetHashCode()
        {
            return _name?.GetHashCode() ?? 0;
        }

        public override string ToString()
        {
            return _name ?? string.Empty;
        }

        public static bool operator ==(GestureLabel a, GestureLabel b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(GestureLabel a, GestureLabel b)
        {
            return !a.Equals(b);
        }
    }
}
