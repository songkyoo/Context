#nullable enable

using System;
using System.Collections.Generic;

namespace Macaron.Context
{
    public interface IContextProvider<T>
        where T : notnull
    {
        IEqualityComparer<T> Comparer { get; }

        T Value { get; }

        event Action<T> ValueChanged;
    }
}
