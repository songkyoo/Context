#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Macaron.Context.Tests
{
    public sealed class StringContextProviderComponent : MonoBehaviour, IContextProvider<string>
    {
        readonly ContextProvider<string> _provider = new("ready");

        public IEqualityComparer<string> Comparer => _provider.Comparer;

        public string Value => _provider.Value;

        public event Action<string> ValueChanged
        {
            add => _provider.ValueChanged += value;
            remove => _provider.ValueChanged -= value;
        }
    }
}
