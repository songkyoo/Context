#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace Macaron.Context
{
    public static class ContextExtensions
    {
        public static bool TryGetValue<T>(this GameObject gameObject, [MaybeNullWhen(false)] out T value)
            where T : notnull
        {
            var provider = ContextBinder.Resolve<T>(gameObject).Provider;

            if (provider is null)
            {
                value = default;

                return false;
            }

            value = provider.Value;

            return true;
        }

        public static T? GetValueOrNull<T>(this GameObject gameObject)
            where T : class
        {
            return gameObject.TryGetValue<T>(out var value) ? value : null;
        }

        public static T GetValueOrThrow<T>(this GameObject gameObject)
            where T : notnull
        {
            if (gameObject.TryGetValue<T>(out var value))
            {
                return value;
            }

            throw new InvalidOperationException(
                $"No context provider for '{typeof(T)}' was found for GameObject '{gameObject.name}'."
            );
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
