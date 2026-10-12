#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Macaron.Context.Tests
{
    public sealed class IntContextProviderComponent : MonoBehaviour, IContextProvider<int>, IContextProviderScope
    {
        readonly ContextProvider<int> _provider = new(0);

        public IEqualityComparer<int> Comparer => _provider.Comparer;

        public bool RetainConnectionWithinHierarchy { get; set; }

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
