#nullable enable

using System;
using UnityEngine;

using static Macaron.Context.Utilities;

namespace Macaron.Context
{
    sealed class ContextBinding<T> : IContextBinding
        where T : notnull
    {
        #region Types
        sealed class Subscription : IDisposable
        {
            #region Fields
            readonly Dispatcher<T> _dispatcher;
            readonly IContextConsumer<T> _consumer;
            readonly int _key;
            bool _isDisposed;
            #endregion

            #region Constructors
            public Subscription(
                Dispatcher<T> dispatcher,
                IContextConsumer<T> consumer,
                int key
            )
            {
                _dispatcher = dispatcher;
                _consumer = consumer;
                _key = key;
            }
            #endregion

            #region IDisposable Interface
            public void Dispose()
            {
                if (!TrySet(ref _isDisposed, true))
                {
                    return;
                }

                _dispatcher.Remove(_consumer, _key);
            }
            #endregion
        }
        #endregion

        #region Fields
        readonly Dispatcher<T> _dispatcher = new();
        IContextProvider<T>? _provider;
        bool _isConnected;
        bool _isDisposed;
        #endregion

        #region Properties
        public IContextProvider<T>? Provider => _provider;

        public bool IsConnected => _isConnected;
        #endregion

        #region IContextBinding Interface
        public void RefreshConnection(ContextBinder binder)
        {
            ThrowIfDisposed();

            if (_provider is IContextProviderScope { RetainConnectionWithinHierarchy: true } and Component component
                && component != null
                && binder.transform.IsChildOf(component.transform)
            )
            {
                return;
            }

            RefreshConnectionCore(binder);
        }

        public void Connect()
        {
            ThrowIfDisposed();
            ConnectToProvider();
        }

        public void Disconnect()
        {
            ThrowIfDisposed();
            DisconnectCore();
        }

        public void Dispose()
        {
            if (!TrySet(ref _isDisposed, true))
            {
                return;
            }

            DisconnectCore();

            _provider = null;
            _dispatcher.Clear();
        }
        #endregion

        #region Methods
        void RefreshConnectionCore(ContextBinder binder)
        {
            var provider = binder.GetComponentInParent<IContextProvider<T>>(includeInactive: true);

            if (!ReferenceEquals(provider, _provider))
            {
                if (binder.isActiveAndEnabled &&
                    _isConnected &&
                    _provider is not null &&
                    provider is not null &&
                    ReferenceEquals(_provider.Comparer, provider.Comparer)
                )
                {
                    SwitchProviderPreservingConnection(_provider, provider);

                    return;
                }

                DisconnectCore();

                _provider = provider;
            }

            if (binder.isActiveAndEnabled)
            {
                ConnectToProvider();
            }
            else
            {
                DisconnectCore();
            }
        }

        void ConnectToProvider()
        {
            if (_provider is null || !TrySet(ref _isConnected, true))
            {
                return;
            }

            _provider.ValueChanged += OnValueChanged;
            _dispatcher.Dispatch(static (consumer, value) => consumer.OnConnected(value), value: _provider.Value);
        }

        public IDisposable Subscribe(IContextConsumer<T> consumer)
        {
            ThrowIfDisposed();

            var key = _dispatcher.Add(consumer);

            return new Subscription(dispatcher: _dispatcher, consumer, key: key);
        }

        void SwitchProviderPreservingConnection(IContextProvider<T> previousProvider, IContextProvider<T> provider)
        {
            var previousValue = previousProvider.Value;
            var value = provider.Value;
            var valuesAreEqual = provider.Comparer.Equals(previousValue, value);

            previousProvider.ValueChanged -= OnValueChanged;
            _provider = provider;
            provider.ValueChanged += OnValueChanged;

            if (!valuesAreEqual)
            {
                _dispatcher.Dispatch(static (consumer, value) => consumer.OnNext(value), value);
            }
        }

        void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(IContextProvider<T>));
            }
        }

        void DisconnectCore()
        {
            if (_provider is null || !TrySet(ref _isConnected, false))
            {
                return;
            }

            _provider.ValueChanged -= OnValueChanged;
            _dispatcher.Dispatch(static (consumer, value) => consumer.OnDisconnected(value), value: _provider.Value);
        }

        void OnValueChanged(T value)
        {
            _dispatcher.Dispatch(static (consumer, value) => consumer.OnNext(value), value);
        }
        #endregion
    }
}
