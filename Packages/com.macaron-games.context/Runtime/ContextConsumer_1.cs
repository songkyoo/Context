#nullable enable

using System;

using static Macaron.Context.Utilities;

namespace Macaron.Context
{
    sealed class ContextConsumer<T> : IContextConsumer<T>
        where T : notnull
    {
        #region Fields
        readonly Action<T> _onNext;
        readonly Action<T>? _onConnected;
        readonly Action<T>? _onDisconnected;
        bool _isConnected;
        #endregion

        #region Constructors
        public ContextConsumer(
            Action<T> onNext,
            Action<T>? onConnected = null,
            Action<T>? onDisconnected = null
        )
        {
            _onNext = onNext;
            _onConnected = onConnected;
            _onDisconnected = onDisconnected;
        }
        #endregion

        #region IContextConsumer<T> Interface
        public void OnNext(T value)
        {
            if (!_isConnected)
            {
                return;
            }

            _onNext.Invoke(value);
        }

        public void OnConnected(T value)
        {
            if (!TrySet(ref _isConnected, true))
            {
                throw new InvalidOperationException("OnConnected called on already connected consumer.");
            }

            if (_onConnected is not null)
            {
                _onConnected.Invoke(value);
            }
            else
            {
                _onNext.Invoke(value);
            }
        }

        public void OnDisconnected(T value)
        {
            if (!TrySet(ref _isConnected, false))
            {
                throw new InvalidOperationException("OnDisconnected called on already disconnected consumer.");
            }

            _onDisconnected?.Invoke(value);
        }
        #endregion
    }
}
