#nullable enable

using System;
using System.Collections.Generic;

namespace Macaron.Context
{
    public sealed class ContextProvider<T> : IContextProvider<T>, IContextProviderScope
        where T : notnull
    {
        #region Fields
        readonly IEqualityComparer<T> _equalityComparer;
        readonly bool _retainConnectionWithinHierarchy;
        T _value;
        bool _isNotifyingValueChanged;
        #endregion

        #region Constructors
        public ContextProvider(
            T value,
            IEqualityComparer<T>? equalityComparer = null,
            bool retainConnectionWithinHierarchy = true
        )
        {
            _equalityComparer = equalityComparer ?? EqualityComparer<T>.Default;
            _retainConnectionWithinHierarchy = retainConnectionWithinHierarchy;
            _value = value;
        }
        #endregion

        #region IContextProvider<T> Interface
        public IEqualityComparer<T> Comparer => _equalityComparer;

        public T Value
        {
            get => _value;
            set
            {
                if (_isNotifyingValueChanged)
                {
                    throw new InvalidOperationException("Cannot set context value while notifying.");
                }

                if (_equalityComparer.Equals(_value, value))
                {
                    return;
                }

                _value = value;
                _isNotifyingValueChanged = true;

                try
                {
                    ValueChanged?.Invoke(_value);
                }
                finally
                {
                    _isNotifyingValueChanged = false;
                }
            }
        }

        public event Action<T>? ValueChanged;
        #endregion

        #region IContextProviderScope Interface
        public bool RetainConnectionWithinHierarchy => _retainConnectionWithinHierarchy;
        #endregion
    }
}
