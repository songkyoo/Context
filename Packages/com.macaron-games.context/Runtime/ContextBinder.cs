#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Macaron.Context
{
    sealed class ContextBinder : MonoBehaviour
    {
        #region Static
        static readonly Dictionary<GameObject, ContextBinder> s_binders = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaticState()
        {
            // Domain Reload를 비활성화해도 이전 플레이 세션의 캐시가 남지 않게 한다.
            s_binders.Clear();
        }

        public static ContextBinding<T> Resolve<T>(GameObject gameObject)
            where T : notnull
        {
            var binders = s_binders;

            if (!binders.TryGetValue(gameObject, out var binder))
            {
                binder = gameObject.GetComponent<ContextBinder>();

                if (binder == null)
                {
                    binder = gameObject.AddComponent<ContextBinder>();
                }

                binders[gameObject] = binder;
            }

            return binder.GetOrCreateBinding<T>();
        }
        #endregion

        #region Fields
        readonly Dictionary<Type, IContextBinding> _bindings = new();
        readonly List<IContextBinding> _bindingList = new();
        bool _isDestroying;
        #endregion

        #region Unity Events
        void OnTransformParentChanged()
        {
            var count = _bindingList.Count;

            for (var i = 0; i < count; i++)
            {
                _bindingList[i].RefreshConnection(this);
            }
        }

        void OnEnable()
        {
            var count = _bindingList.Count;

            for (var i = 0; i < count; i++)
            {
                _bindingList[i].Connect();
            }
        }

        void OnDisable()
        {
            var count = _bindingList.Count;

            for (var i = 0; i < count; i++)
            {
                _bindingList[i].Disconnect();
            }
        }

        void OnDestroy()
        {
            _isDestroying = true;

            try
            {
                var count = _bindingList.Count;

                for (var i = 0; i < count; i++)
                {
                    _bindingList[i].Dispose();
                }
            }
            finally
            {
                s_binders.Remove(gameObject);
            }
        }
        #endregion

        #region Methods
        ContextBinding<T> GetOrCreateBinding<T>() where T : notnull
        {
            if (_isDestroying)
            {
                throw new ObjectDisposedException(nameof(ContextBinder));
            }

            if (_bindings.TryGetValue(typeof(T), out var cachedBinding))
            {
                return (ContextBinding<T>)cachedBinding;
            }

            var binding = new ContextBinding<T>();

            binding.RefreshConnection(this);

            _bindings[typeof(T)] = binding;
            _bindingList.Add(binding);

            return binding;
        }
        #endregion
    }
}
