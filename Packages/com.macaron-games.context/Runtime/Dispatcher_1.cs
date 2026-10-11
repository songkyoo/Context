#nullable enable

using System;

using static Macaron.Context.Utility;

namespace Macaron.Context
{
    sealed class Dispatcher<T>
        where T : notnull
    {
        #region Fields
        IContextConsumer<T>?[] _consumers = null!;
        int _count;
        int _freeCount;
        bool _isDispatching;
        #endregion

        #region Methods
        public int Add(IContextConsumer<T> consumer)
        {
            if (!_isDispatching && _freeCount > 0)
            {
                for (var i = 0; i < _count; i++)
                {
                    if (_consumers[i] is not null)
                    {
                        continue;
                    }

                    _consumers[i] = consumer;
                    _freeCount -= 1;

                    return i;
                }
            }

            if ((IContextConsumer<T>?[]?)_consumers is null)
            {
                _consumers = new IContextConsumer<T>?[4];
            }

            if (_count == _consumers.Length)
            {
                var capacity = _consumers.Length;
                var half = capacity / 2;

                Array.Resize(ref _consumers, newSize: capacity + half);
            }

            var index = _count;

            _consumers[index] = consumer;
            _count += 1;

            return index;
        }

        public void Remove(IContextConsumer<T> consumer)
        {
            for (var i = 0; i < _count; i++)
            {
                if (!ReferenceEquals(_consumers[i], consumer))
                {
                    continue;
                }

                RemoveAt(i);

                return;
            }
        }

        public void Remove(IContextConsumer<T> consumer, int key)
        {
            if ((uint)key >= (uint)_count)
            {
                return;
            }

            if (!ReferenceEquals(_consumers[key], consumer))
            {
                return;
            }

            RemoveAt(key);
        }

        public void Dispatch(Action<IContextConsumer<T>, T> handler, T value)
        {
            if (!TrySet(ref _isDispatching, true))
            {
                throw new InvalidOperationException("Cannot dispatch while dispatching.");
            }

            try
            {
                var count = _count;

                for (var i = 0; i < count; i++)
                {
                    if (_consumers[i] is { } consumer)
                    {
                        handler(consumer, value);
                    }
                }
            }
            finally
            {
                _isDispatching = false;

                Trim();
            }
        }

        public void Clear()
        {
            if (_isDispatching)
            {
                throw new InvalidOperationException("Cannot clear while dispatching.");
            }

            _consumers = null!;
            _count = 0;
            _freeCount = 0;
        }

        void RemoveAt(int index)
        {
            _consumers[index] = null;
            _freeCount += 1;

            if (!_isDispatching)
            {
                Trim();
            }
        }

        void Trim()
        {
            while (_count > 0 && _consumers[_count - 1] is null)
            {
                _count -= 1;
                _freeCount -= 1;
            }
        }
        #endregion
    }
}
