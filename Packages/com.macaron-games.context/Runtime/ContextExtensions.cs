#nullable enable

using System;
using UnityEngine;

namespace Macaron.Context
{
    public static class ContextExtensions
    {
        public static T? Get<T>(this GameObject gameObject)
            where T : class
        {
            var binding = ContextBinder.Resolve<T>(gameObject);

            return binding.Provider?.Value;
        }

        public static IDisposable Use<T>(
            this GameObject gameObject,
            Action<T> onNext,
            Action<T>? onConnected = null,
            Action<T>? onDisconnected = null
        ) where T : notnull
        {
            var binding = ContextBinder.Resolve<T>(gameObject);
            var consumer = new ContextConsumer<T>(
                onNext,
                onConnected,
                onDisconnected
            );
            var subscription = binding.Subscribe(consumer);

            if (gameObject.activeInHierarchy && binding is { IsConnected: true, Provider: { Value: var value } })
            {
                try
                {
                    consumer.OnConnected(value);
                }
                catch
                {
                    subscription.Dispose();

                    throw;
                }
            }

            return subscription;
        }
    }
}
