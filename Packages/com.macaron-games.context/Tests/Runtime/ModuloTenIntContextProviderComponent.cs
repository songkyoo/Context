#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Macaron.Context.Tests
{
    public sealed class ModuloTenIntContextProviderComponent : MonoBehaviour, IContextProvider<int>
    {
        sealed class ModuloTenComparer : IEqualityComparer<int>
        {
            public bool Equals(int x, int y) => x % 10 == y % 10;

            public int GetHashCode(int value) => value % 10;
        }

        static readonly ModuloTenComparer s_comparer = new();

        readonly ContextProvider<int> _provider = new(-1, s_comparer);

        public IEqualityComparer<int> Comparer => _provider.Comparer;

        public int Value
        {
            get => _provider.Value;
            set => _provider.Value = value;
        }

        public event Action<int> ValueChanged
        {
            add => _provider.ValueChanged += value;
            remove => _provider.ValueChanged -= value;
        }
    }
}
