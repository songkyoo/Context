#nullable enable

using UnityEngine;

namespace Macaron.Context
{
    public static class ContextStructExtensions
    {
        public static T? GetValueOrNull<T>(this GameObject gameObject)
            where T : struct
        {
            return gameObject.TryGetValue<T>(out var value) ? value : null;
        }
    }
}
